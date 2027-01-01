using SolidBackup.Audio.Devices;
using SolidBackup.Audio.Windows;
using SolidBackup.Tests.Audio.Devices;

namespace SolidBackup.Tests.Audio.Windows;

/// <summary>E10-1: which outputs in Windows are the built-in speakers, and which are safe for monitoring.</summary>
public class WindowsEndpointTests
{
    [Theory]
    [InlineData(EndpointForm.Speakers, "HDAUDIO")]
    [InlineData(EndpointForm.Speakers, "INTELAUDIO")]
    [InlineData(EndpointForm.Speakers, "SOUNDWIRE")]
    [InlineData(EndpointForm.LineLevel, "HDAUDIO")]
    public void SpeakersOnTheComputersOwnAudio_WarnAndKeepMonitoringOff(EndpointForm form, string bus)
    {
        Assert.Equal(new OutputCheck(AudioPreflight.SpeakerWarning, SafeForMonitoring: false), Check(form, bus));
    }

    [Theory]
    [InlineData(EndpointForm.Headphones, "INTELAUDIO")]
    [InlineData(EndpointForm.Headset, "HDAUDIO")]
    [InlineData(EndpointForm.Speakers, "USB")]
    [InlineData(EndpointForm.Headphones, "USB")]
    [InlineData(EndpointForm.Speakers, "BTHENUM")]
    [InlineData(EndpointForm.Headset, "BTHHFENUM")]
    [InlineData(EndpointForm.DigitalAudioDisplay, "HDAUDIO")]
    public void HeadphonesAndExternalOutputs_AllowMonitoring(EndpointForm form, string bus)
    {
        Assert.Equal(new OutputCheck(null, SafeForMonitoring: true), Check(form, bus));
    }

    [Fact]
    public void AnOutputThatCannotBeRead_IsNotSafe_ButNotCalledSpeakers()
    {
        Assert.Equal(new OutputCheck(null, SafeForMonitoring: false), Check(EndpointForm.Unknown, "HDAUDIO"));
        Assert.Null(new WindowsRouteSource().Route("en enhet som inte finns"));
    }

    [Fact]
    public void OutputsWithTheSameName_AreAsUnsafeAsTheLeastSafeOfThem()
    {
        WindowsEndpoint speakers = new(EndpointForm.Speakers, "HDAUDIO");
        WindowsEndpoint usb = new(EndpointForm.Headphones, "USB");

        Assert.True(WindowsEndpoint.Route([usb, speakers])?.IsBuiltInSpeakers);
        Assert.True(WindowsEndpoint.Route([WindowsEndpoint.Unread, speakers])?.IsBuiltInSpeakers);
        Assert.Null(WindowsEndpoint.Route([usb, WindowsEndpoint.Unread]));
        Assert.Null(WindowsEndpoint.Route([]));
        Assert.False(WindowsEndpoint.Route([usb, usb])?.IsBuiltInSpeakers);
    }

    private static OutputCheck Check(EndpointForm form, string bus)
    {
        return TestPreflight.Create(routes: new FakeRoutes(new WindowsEndpoint(form, bus).Route())).CheckOutput("Utgång");
    }
}
