using SolidBackup.Audio.Devices;

namespace SolidBackup.Audio.PortAudio;

/// <summary>An audio system in PortAudio: its <c>PaHostApiTypeId</c>, and the indexes of its default devices (negative for none).</summary>
public readonly record struct HostApi(int TypeId, int DefaultInput, int DefaultOutput);

/// <summary>A device, and the index of the audio system it belongs to.</summary>
public readonly record struct HostedDevice(int HostApi, AudioDeviceInfo Device);

/// <summary>Chooses the devices of the audio system the app uses, so each device is listed once.</summary>
public static class HostDevices
{
    public const int WasapiTypeId = 13;
    public const string NoWasapiMessage = "Ljudsystemet WASAPI, som appen använder i Windows, hittades inte.";

    public static IReadOnlyList<AudioDeviceInfo> Choose(AudioHost host, IReadOnlyList<HostApi> hostApis, IReadOnlyList<HostedDevice> devices)
    {
        if (host != AudioHost.Wasapi)
        {
            return [.. devices.Select(hosted => hosted.Device)];
        }

        int wasapi = Enumerable.Range(0, hostApis.Count).FirstOrDefault(index => hostApis[index].TypeId == WasapiTypeId, -1);
        if (wasapi < 0)
        {
            throw new AudioDeviceException(NoWasapiMessage);
        }

        // PortAudio's own defaults belong to another of Windows's audio systems, so WASAPI's are marked instead.
        HostApi defaults = hostApis[wasapi];
        return [.. devices
            .Where(hosted => hosted.HostApi == wasapi)
            .Select(hosted => hosted.Device with
            {
                IsDefaultInput = hosted.Device.Index == defaults.DefaultInput,
                IsDefaultOutput = hosted.Device.Index == defaults.DefaultOutput,
            })];
    }
}
