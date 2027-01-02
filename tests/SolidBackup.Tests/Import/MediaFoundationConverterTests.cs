using System.Runtime.InteropServices;

using SolidBackup.Audio;
using SolidBackup.Import;
using SolidBackup.Tests.Audio;

namespace SolidBackup.Tests.Import;

/// <summary>E10-2: Windows's own decoder, with real files; only on Windows, where CI has a job for it.</summary>
public sealed class MediaFoundationConverterTests : IDisposable
{
    private const double ToneHz = 440;

    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"solid-backup-media-foundation-{Guid.NewGuid():N}");
    private readonly MediaFoundationConverter _converter = new();

    public MediaFoundationConverterTests()
    {
        Directory.CreateDirectory(_folder);
    }

    public void Dispose()
    {
        Directory.Delete(_folder, recursive: true);
    }

    [MediaFoundationTheory]
    [InlineData("ton.m4a", 48_000)]
    [InlineData("ton.m4a", 44_100)]
    [InlineData("ton.aac", 48_000)]
    [InlineData("ton.aac", 44_100)]
    [InlineData("ton.mp3", 48_000)]
    [InlineData("ton.mp3", 44_100)]
    public void AToneOfOneSecond_KeepsItsPitchAndLength(string clip, int sampleRate)
    {
        WavAudio converted = Convert(TestClips.Path(clip), sampleRate);

        AssertTone(converted, sampleRate, seconds: 1);
    }

    [MediaFoundationTheory]
    [InlineData(22_050)]
    [InlineData(96_000)]
    public void AStereoWavAtAnotherRate_IsConverted_WithItsChannelsAveraged(int ownRate)
    {
        string path = Path.Combine(_folder, "vänster.wav");
        float[] leftOnly = [.. Tone(ownRate, seconds: 1).SelectMany(sample => new[] { sample, 0f })];
        File.WriteAllBytes(path, TestWav.Pcm16(ownRate, 2, leftOnly));

        WavAudio converted = Convert(path, 48_000);

        AssertTone(converted, 48_000, seconds: 1);
        Assert.Equal(0.25, converted.Samples.Max(), 0.02);
    }

    [MediaFoundationTheory]
    [InlineData("100% säker #1 %20.mp3")]
    [InlineData("å & ä; 'ö'.mp3")]
    public void AnyFileName_IsReadAsItIs(string name)
    {
        string path = Path.Combine(_folder, name);
        File.Copy(TestClips.Path("ton.mp3"), path);

        AssertTone(Convert(path, 48_000), 48_000, seconds: 1);
    }

    [MediaFoundationFact]
    public void APathLongerThanWindowsUsualLimit_IsRead()
    {
        string folder = Path.Combine(_folder, new string('a', 120), new string('b', 120));
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "ton.mp3");
        File.Copy(TestClips.Path("ton.mp3"), path);

        AssertTone(Convert(path, 48_000), 48_000, seconds: 1);
    }

    [Fact]
    public void AMissingMediaFoundation_IsToldFromABrokenFile()
    {
        Assert.True(MediaFoundationConverter.IsMissing(new DllNotFoundException()));
        Assert.True(MediaFoundationConverter.IsMissing(new COMException(null, unchecked((int)0x80004001))));
        Assert.False(MediaFoundationConverter.IsMissing(new COMException(null, unchecked((int)0xC00D36C4))));
    }

    [MediaFoundationTheory]
    [InlineData("brus.mp3", 4000)]
    [InlineData("brus.m4a", 4000)]
    [InlineData("brus.aac", 4000)]
    [InlineData("tom.mp3", 0)]
    [InlineData("tom.m4a", 0)]
    public void ABrokenOrEmptyFile_IsASwedishError(string name, int bytes)
    {
        byte[] noise = new byte[bytes];
        new Random(1).NextBytes(noise);

        AssertFails(name, noise, "kunde inte konverteras");
    }

    [MediaFoundationFact]
    public void AFileWithoutAudio_IsASwedishError()
    {
        // An MP4 file with a header and nothing in it, and a WAV with no samples.
        AssertFails("utan.m4a", [0, 0, 0, 16, .. "ftypM4A "u8, 0, 0, 0, 0, 0, 0, 0, 8, .. "moov"u8], "kunde inte konverteras");
        AssertFails("utan.wav", TestWav.Pcm16(22_050, 1), "inget ljud");
    }

    [MediaFoundationFact]
    public void AFileThatChangesRate_IsASwedishError_RatherThanOutOfTune()
    {
        byte[] at44100 = File.ReadAllBytes(TestClips.Path("ton.aac"));

        AssertFails("hopslagen.aac", [.. at44100, .. MarkedAs48000(at44100)], "byter samplingsfrekvens");
    }

    // The same frames with 48 kHz in each one's header (ADTS: 13 bits of length, and the rate's index before it).
    private static byte[] MarkedAs48000(byte[] adts)
    {
        const int Index48000 = 3;
        byte[] marked = [.. adts];
        for (int frame = 0; frame + 7 <= marked.Length;)
        {
            marked[frame + 2] = (byte)((marked[frame + 2] & 0b1100_0011) | (Index48000 << 2));
            frame += ((marked[frame + 3] & 0b11) << 11) | (marked[frame + 4] << 3) | (marked[frame + 5] >> 5);
        }

        return marked;
    }

    [MediaFoundationFact]
    public void ACancelledConversion_StopsAtOnce_AndLeavesNoFile()
    {
        string source = LongWav();
        using CancellationTokenSource cancel = new();
        WatchedConverter watched = new(_converter);
        Task load = Task.Run(() => ClipImporter.Load(source, 48_000, watched, cancel.Token));
        SpinWait.SpinUntil(() => load.IsCompleted || (watched.Destination is { } started && File.Exists(started)), TimeSpan.FromSeconds(30));

        Assert.False(load.IsCompleted);
        cancel.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() => load.GetAwaiter().GetResult());
        Assert.False(File.Exists(watched.Destination));
    }

    [MediaFoundationFact]
    public void AConversionOverTheLimit_IsASwedishError()
    {
        MediaFoundationConverter impatient = new(TimeSpan.Zero);

        ImportFailedException exception = Assert.Throws<ImportFailedException>(() => ClipImporter.Load(LongWav(), 48_000, impatient));

        Assert.Equal(ConversionLimit.Message, exception.Message);
    }

    [NoMediaFoundationFact]
    public void WithoutMediaFoundation_TheErrorSaysSo()
    {
        ImportFailedException exception = Assert.Throws<ImportFailedException>(() => Convert(TestClips.Path("ton.mp3"), 48_000));

        Assert.Equal(MediaFoundationConverter.MissingMessage, exception.Message);
    }

    private static float[] Tone(int sampleRate, double seconds)
    {
        return [.. Enumerable.Range(0, (int)(seconds * sampleRate)).Select(i => 0.5f * (float)Math.Sin(2 * Math.PI * ToneHz * i / sampleRate))];
    }

    private static void AssertTone(WavAudio audio, int sampleRate, double seconds)
    {
        Assert.Equal(sampleRate, audio.SampleRate);
        Assert.Equal(seconds, audio.Samples.Length / (double)sampleRate, 0.1);

        // The upward zero crossings of the middle half second, away from what the encoders add at the ends.
        float[] middle = audio.Samples[(sampleRate / 4)..(3 * sampleRate / 4)];
        int periods = middle.Zip(middle.Skip(1)).Count(pair => pair.First < 0 && pair.Second >= 0);
        Assert.Equal(ToneHz / 2, periods, 1.0);
    }

    // Fifteen minutes of silence, at a rate that needs converting.
    private string LongWav()
    {
        string path = Path.Combine(_folder, "lång.wav");
        WavWriter.WritePcm16(path, 22_050, new float[15 * 60 * 22_050]);
        return path;
    }

    private WavAudio Convert(string path, int sampleRate)
    {
        string destination = Path.Combine(_folder, "resultat.wav");
        _converter.ConvertToWav(path, destination, sampleRate, CancellationToken.None);
        Assert.Equal(1, WavReader.ReadInfo(destination).Channels);
        return WavReader.Read(destination);
    }

    private void AssertFails(string name, byte[] contents, string says)
    {
        string path = Path.Combine(_folder, name);
        File.WriteAllBytes(path, contents);

        ImportFailedException exception = Assert.Throws<ImportFailedException>(() => ClipImporter.Load(path, 48_000, _converter));

        Assert.Contains(says, exception.Message);
    }

    private sealed class WatchedConverter(IAudioConverter inner) : IAudioConverter
    {
        private volatile string? _destination;

        public string? Destination => _destination;

        public IReadOnlyList<string> Extensions => inner.Extensions;

        public void ConvertToWav(string source, string destination, int sampleRate, CancellationToken cancellation)
        {
            _destination = destination;
            inner.ConvertToWav(source, destination, sampleRate, cancellation);
        }
    }
}

/// <summary>The clips committed with the tests: one second of a 440 Hz tone each, made with Media Foundation's encoders.</summary>
internal static class TestClips
{
    public static string Path(string name)
    {
        return System.IO.Path.Combine(AppContext.BaseDirectory, "Import", "Clips", name);
    }
}

/// <summary>Runs only on Windows, as only it has Media Foundation.</summary>
public sealed class MediaFoundationFactAttribute : FactAttribute
{
    public const string Reason = "Media Foundation finns bara på Windows.";

    public MediaFoundationFactAttribute()
    {
        Skip = OperatingSystem.IsWindows() ? null : Reason;
    }
}

/// <inheritdoc cref="MediaFoundationFactAttribute"/>
public sealed class MediaFoundationTheoryAttribute : TheoryAttribute
{
    public MediaFoundationTheoryAttribute()
    {
        Skip = OperatingSystem.IsWindows() ? null : MediaFoundationFactAttribute.Reason;
    }
}

/// <summary>Runs where Media Foundation is missing, which stands in for the N editions of Windows.</summary>
public sealed class NoMediaFoundationFactAttribute : FactAttribute
{
    public NoMediaFoundationFactAttribute()
    {
        Skip = OperatingSystem.IsWindows() ? "Windows har Media Foundation." : null;
    }
}
