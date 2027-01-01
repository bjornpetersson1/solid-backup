using SolidBackup.Audio.Devices;
using SolidBackup.Configuration;

namespace SolidBackup.Audio.PortAudio;

/// <summary>
/// The input and output chosen in the settings, on one <see cref="PortAudioSession"/>.
/// <see cref="Dispose"/> closes the streams and ends the session, exactly once.
/// </summary>
public sealed class PortAudioDevices : IAudioDevices
{
    // Windows hands over a period at once: its mixer's in shared mode, and the device's shortest in exclusive mode.
    private const double SharedBurstMs = 10;
    private const double ExclusiveBurstMs = 3;

    private readonly PortAudioSession _session;
    private readonly AudioHost _host;
    private readonly string _inputDeviceName;
    private readonly PortAudioInput _input;
    private readonly PortAudioOutput _output;

    private PortAudioDevices(PortAudioSession session, AudioDeviceInfo inputDevice, AudioDeviceInfo outputDevice, AudioHost host, AppSettings settings)
    {
        _session = session;
        _host = host;
        _inputDeviceName = inputDevice.Name;
        OutputDeviceName = outputDevice.Name;
        _input = new PortAudioInput(inputDevice, host, settings.SampleRate, settings.BufferSize);
        _output = new PortAudioOutput(outputDevice, host, settings.SampleRate, settings.BufferSize);
    }

    public IAudioInput Input => _input;

    public IAudioOutput Output => _output;

    public string OutputDeviceName { get; }

    public double BurstMs
    {
        get
        {
            if (_host != AudioHost.Wasapi)
            {
                return 0;
            }

            bool exclusive = _input.LatencyMs > 0 && _output.LatencyMs > 0 && SharedDeviceNames.Count == 0;
            return exclusive ? ExclusiveBurstMs : SharedBurstMs;
        }
    }

    public IReadOnlyList<string> SharedDeviceNames =>
        [.. new[] { (Shared: _input.FellBackToShared, Name: _inputDeviceName), (Shared: _output.FellBackToShared, Name: OutputDeviceName) }
            .Where(device => device.Shared)
            .Select(device => device.Name)];

    public AudioCounters Counters => new(
        _input.InputOverflows,
        _output.OutputUnderflows,
        _output.HandOverUnderruns,
        _output.HandOverOverruns,
        _output.DriftCorrections);

    public ReportedLatency Latency => new(_input.LatencyMs, _output.LatencyMs);

    /// <summary>Opens PortAudio and chooses the devices named in the settings (empty means the system default).</summary>
    public static PortAudioDevices Open(AppSettings settings, AudioHost host)
    {
        PortAudioSession session = PortAudioSession.Open(host);
        try
        {
            AudioDeviceInfo input = DeviceSelector.Select(session.Devices, settings.InputDevice, AudioDirection.Input);
            AudioDeviceInfo output = DeviceSelector.Select(session.Devices, settings.OutputDevice, AudioDirection.Output);
            return new PortAudioDevices(session, input, output, host, settings);
        }
        catch
        {
            session.Dispose();
            throw;
        }
    }

    // Each part ignores a second dispose, so this needs no guard of its own.
    public void Dispose()
    {
        try
        {
            _output.Dispose();
        }
        finally
        {
            try
            {
                _input.Dispose();
            }
            finally
            {
                _session.Dispose();
            }
        }
    }
}
