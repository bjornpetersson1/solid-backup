using SolidBackup.Audio;
using SolidBackup.Audio.PortAudio;

namespace SolidBackup.Tests.Audio.PortAudio;

/// <summary>E10-1: WASAPI streams that need low latency are exclusive, or shared when that cannot be opened.</summary>
public class StreamModesTests
{
    [Theory]
    [InlineData(AudioHost.CoreAudio, 20, 20, 0)]
    [InlineData(AudioHost.Wasapi, 0, 0, 10)]
    [InlineData(AudioHost.Wasapi, 3.3, 4.3, 4.3)]
    [InlineData(AudioHost.Wasapi, 6, 4.3, 6)]
    [InlineData(AudioHost.Wasapi, 22, 4.3, 10)]
    public void TheBursts_AreTheLongestPeriodOfTheOpenedStreams(AudioHost host, double inputMs, double outputMs, double burstMs)
    {
        Assert.Equal(burstMs, StreamModes.BurstMs(host, new ReportedLatency(inputMs, outputMs)));
    }

    private readonly List<StreamMode> _tried = [];

    [Fact]
    public void LowLatency_IsExclusive()
    {
        Assert.Equal((StreamMode.WasapiExclusive, false), StreamModes.Open(AudioHost.Wasapi, lowLatency: true, Open()));
        Assert.Equal([StreamMode.WasapiExclusive], _tried);
    }

    [Fact]
    public void WhenExclusiveCannotBeOpened_ItIsShared_AndSaysSo()
    {
        Assert.Equal((StreamMode.WasapiShared, true), StreamModes.Open(AudioHost.Wasapi, lowLatency: true, Open(StreamMode.WasapiExclusive)));
        Assert.Equal([StreamMode.WasapiExclusive, StreamMode.WasapiShared], _tried);
    }

    [Fact]
    public void WhenNeitherCanBeOpened_TheErrorIsPassedOn()
    {
        Assert.Throws<AudioDeviceException>(
            () => StreamModes.Open(AudioHost.Wasapi, lowLatency: true, Open(StreamMode.WasapiExclusive, StreamMode.WasapiShared)));
    }

    [Fact]
    public void Playback_IsSharedFromTheStart()
    {
        Assert.Equal((StreamMode.WasapiShared, false), StreamModes.Open(AudioHost.Wasapi, lowLatency: false, Open()));
        Assert.Equal([StreamMode.WasapiShared], _tried);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MacOS_HasOneMode(bool lowLatency)
    {
        Assert.Equal((StreamMode.Default, false), StreamModes.Open(AudioHost.CoreAudio, lowLatency, Open()));
        Assert.Throws<AudioDeviceException>(() => StreamModes.Open(AudioHost.CoreAudio, lowLatency, Open(StreamMode.Default)));
        Assert.Equal([StreamMode.Default, StreamMode.Default], _tried);
    }

    private Func<StreamMode, StreamMode> Open(params StreamMode[] failing)
    {
        return mode =>
        {
            _tried.Add(mode);
            return failing.Contains(mode) ? throw new AudioDeviceException("Ljudutgången kunde inte öppnas.") : mode;
        };
    }
}
