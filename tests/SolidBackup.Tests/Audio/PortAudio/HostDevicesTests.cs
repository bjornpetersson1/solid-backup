using SolidBackup.Audio;
using SolidBackup.Audio.Devices;
using SolidBackup.Audio.PortAudio;

namespace SolidBackup.Tests.Audio.PortAudio;

/// <summary>E10-1: on Windows PortAudio lists each device once per audio system; only WASAPI's are used.</summary>
public class HostDevicesTests
{
    private const int MmeTypeId = 2;

    private static readonly HostApi[] WindowsApis = [new(MmeTypeId, 0, 1), new(HostDevices.WasapiTypeId, 4, 2)];

    private static readonly HostedDevice[] WindowsDevices =
    [
        new(0, Device(0, "Microphone Array (Intel® Smart ", inputs: 2, isDefaultInput: true)),
        new(0, Device(1, "Speakers (Senary Audio)", outputs: 2, isDefaultOutput: true)),
        new(1, Device(2, "Speakers (Senary Audio)", outputs: 2)),
        new(1, Device(3, "Headphones (USB Audio)", outputs: 2)),
        new(1, Device(4, "Microphone Array (Intel® Smart Sound Technology)", inputs: 2)),
    ];

    [Fact]
    public void Wasapi_ListsEachDeviceOnce_WithItsOwnDefaults()
    {
        IReadOnlyList<AudioDeviceInfo> devices = HostDevices.Choose(AudioHost.Wasapi, WindowsApis, WindowsDevices);

        Assert.Equal(
            ["Speakers (Senary Audio)", "Headphones (USB Audio)", "Microphone Array (Intel® Smart Sound Technology)"],
            devices.Select(device => device.Name));
        Assert.Equal(2, Assert.Single(devices, device => device.IsDefaultOutput).Index);
        Assert.Equal(4, Assert.Single(devices, device => device.IsDefaultInput).Index);
    }

    [Fact]
    public void WithoutWasapi_IsASwedishError()
    {
        AudioDeviceException exception = Assert.Throws<AudioDeviceException>(
            () => HostDevices.Choose(AudioHost.Wasapi, [new HostApi(MmeTypeId, 0, 1)], WindowsDevices[..2]));

        Assert.Equal(HostDevices.NoWasapiMessage, exception.Message);
    }

    [Fact]
    public void CoreAudio_KeepsEveryDeviceAsItIs()
    {
        Assert.Equal(WindowsDevices.Select(hosted => hosted.Device), HostDevices.Choose(AudioHost.CoreAudio, WindowsApis, WindowsDevices));
    }

    private static AudioDeviceInfo Device(
        int index, string name, int inputs = 0, int outputs = 0, bool isDefaultInput = false, bool isDefaultOutput = false)
    {
        return new AudioDeviceInfo(index, name, inputs, outputs, 0.003, 0.003, isDefaultInput, isDefaultOutput);
    }
}
