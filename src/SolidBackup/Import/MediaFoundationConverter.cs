using System.Runtime.InteropServices;

using SolidBackup.Audio;

namespace SolidBackup.Import;

/// <summary>
/// Converts with Windows's own Media Foundation (E10-2): local, no network and no other program. It writes 16-bit mono
/// WAV at the given rate, with the channels averaged.
/// </summary>
/// <param name="limit">The longest a conversion may take; <see cref="ConversionLimit.Time"/> when not given.</param>
public sealed class MediaFoundationConverter(TimeSpan? limit = null) : IAudioConverter
{
    public const string MissingMessage =
        "Den här versionen av Windows saknar Media Foundation, så bara WAV-filer i 44,1 eller 48 kHz kan importeras. "
        + "Installera Media Feature Pack under Valfria funktioner i Windows inställningar.";

    // E_NOTIMPL, which starting Media Foundation gives where its files are there but not its content.
    private const int NotImplemented = unchecked((int)0x80004001);

    private readonly TimeSpan _limit = limit ?? ConversionLimit.Time;

    /// <summary>Windows has no decoder for AIFF and CAF.</summary>
    public IReadOnlyList<string> Extensions { get; } = [".m4a", ".aac", ".mp3"];

    public void ConvertToWav(string source, string destination, int sampleRate, CancellationToken cancellation)
    {
        ConversionLimit.Run(stopped => Convert(source, destination, sampleRate, stopped), _limit, cancellation);
    }

    /// <summary>Whether an error from starting Media Foundation means that this Windows does not have it.</summary>
    public static bool IsMissing(Exception exception)
    {
        return exception is DllNotFoundException or COMException { HResult: NotImplemented };
    }

    private static void Convert(string source, string destination, int sampleRate, CancellationToken stopped)
    {
        try
        {
            Start();
            try
            {
                Decode(source, destination, sampleRate, stopped);
            }
            finally
            {
                MediaFoundation.Shutdown();
            }
        }
        catch (COMException exception)
        {
            throw new ImportFailedException(
                $"Filen kunde inte konverteras; den är trasig, saknar ljud eller har ett format som Windows inte kan läsa (0x{exception.HResult:X8}).", exception);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ImportFailedException($"Filen kunde inte konverteras ({exception.Message}).", exception);
        }
    }

    private static void Start()
    {
        try
        {
            MediaFoundation.Startup();
        }
        catch (Exception exception) when (IsMissing(exception))
        {
            throw new ImportFailedException(MissingMessage, exception);
        }
    }

    private static void Decode(string source, string destination, int sampleRate, CancellationToken stopped)
    {
        nint reader = MediaFoundation.OpenMonoPcm16(source, sampleRate);
        try
        {
            // The opening may have been left behind, and then nothing is written. The file may be deleted while it is
            // open, in case a read is left behind.
            stopped.ThrowIfCancellationRequested();
            using FileStream wav = new(destination, FileMode.Create, FileAccess.Write, FileShare.Read | FileShare.Delete);
            Span<byte> header = stackalloc byte[Pcm16Wav.HeaderSize];
            Pcm16Wav.WriteHeader(header, sampleRate, channels: 1, Pcm16Wav.UnknownSize);
            wav.Write(header);
            do
            {
                stopped.ThrowIfCancellationRequested();
            }
            while (MediaFoundation.ReadInto(reader, sampleRate, wav));
        }
        finally
        {
            MediaFoundation.Release(reader);
        }
    }
}
