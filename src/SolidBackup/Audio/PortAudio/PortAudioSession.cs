using System.Runtime.InteropServices;

using PortAudioSharp;

using SolidBackup.Audio.Devices;

using Pa = PortAudioSharp.PortAudio;

namespace SolidBackup.Audio.PortAudio;

/// <summary>
/// One initialised PortAudio: <see cref="Open"/> initialises it and reads the devices, and
/// <see cref="Dispose"/> terminates it, exactly once.
/// </summary>
public sealed class PortAudioSession : IAudioDeviceCatalog
{
    private const string Library = "portaudio";

    private int _disposed;

    private PortAudioSession(IReadOnlyList<AudioDeviceInfo> devices)
    {
        Devices = devices;
    }

    public IReadOnlyList<AudioDeviceInfo> Devices { get; }

    /// <summary>Initialises PortAudio and reads the devices of the operating system's audio system.</summary>
    public static PortAudioSession Open(AudioHost host)
    {
        try
        {
            Pa.Initialize();
        }
        catch (Exception exception) when (exception is PortAudioException or DllNotFoundException
            or EntryPointNotFoundException or TypeInitializationException)
        {
            throw new AudioDeviceException($"Ljudsystemet PortAudio kunde inte startas ({exception.Message}).", exception);
        }

        try
        {
            return new PortAudioSession(HostDevices.Choose(host, ReadHostApis(), ReadDevices()));
        }
        catch (Exception exception)
        {
            Pa.Terminate();
            throw exception is PortAudioException portAudioError
                ? new AudioDeviceException($"Ljudenheterna kunde inte läsas ({Pa.GetErrorText(portAudioError.ErrorCode)}).", exception)
                : exception;
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            Pa.Terminate();
        }
    }

    private static HostedDevice[] ReadDevices()
    {
        int defaultInput = Pa.DefaultInputDevice;
        int defaultOutput = Pa.DefaultOutputDevice;
        return Enumerable.Range(0, Pa.DeviceCount)
            .Select(index =>
            {
                DeviceInfo info = Pa.GetDeviceInfo(index);
                AudioDeviceInfo device = new(
                    index,
                    info.name,
                    info.maxInputChannels,
                    info.maxOutputChannels,
                    info.defaultLowInputLatency,
                    info.defaultLowOutputLatency,
                    index == defaultInput,
                    index == defaultOutput);
                return new HostedDevice(info.hostApi, device);
            })
            .ToArray();
    }

    private static HostApi[] ReadHostApis()
    {
        return Enumerable.Range(0, Math.Max(0, Pa_GetHostApiCount()))
            .Select(index =>
            {
                HostApiInfo info = Marshal.PtrToStructure<HostApiInfo>(Pa_GetHostApiInfo(index));
                return new HostApi(info.Type, info.DefaultInputDevice, info.DefaultOutputDevice);
            })
            .ToArray();
    }

    // PortAudioSharp2 does not wrap the host APIs.
    [DllImport(Library)]
    private static extern int Pa_GetHostApiCount();

    [DllImport(Library)]
    private static extern IntPtr Pa_GetHostApiInfo(int hostApi);

    [StructLayout(LayoutKind.Sequential)]
    private struct HostApiInfo
    {
        public int StructVersion;
        public int Type;
        public IntPtr Name;
        public int DeviceCount;
        public int DefaultInputDevice;
        public int DefaultOutputDevice;
    }
}
