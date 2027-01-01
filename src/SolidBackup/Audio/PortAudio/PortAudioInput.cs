using PortAudioSharp;

using SolidBackup.Audio.Devices;

using PaStream = PortAudioSharp.Stream;

namespace SolidBackup.Audio.PortAudio;

/// <summary>A mono input-only stream on one device.</summary>
public sealed class PortAudioInput(AudioDeviceInfo device, AudioHost host, int sampleRate, int bufferSize) : IAudioInput
{
    private const string DeviceName = "Ljudingången";

    private readonly StallCounter? _stalls = PortAudioStreams.Stalls(host, sampleRate);
    private PaStream? _stream;
    private IAudioInputHandler? _handler;
    private long _overflows;

    public int SampleRate => sampleRate;

    public int BufferSize => bufferSize;

    public long InputOverflows => Interlocked.Read(ref _overflows) + (_stalls?.Stalls ?? 0);

    /// <summary>The input latency PortAudio reports for the open stream, in milliseconds; zero before it starts.</summary>
    public double LatencyMs { get; private set; }

    /// <summary>Whether the device had to be shared with other programs, so its latency is higher; known once it has started.</summary>
    public bool FellBackToShared { get; private set; }

    public void Start(IAudioInputHandler handler)
    {
        if (_stream is not null)
        {
            throw new InvalidOperationException("The input is already started.");
        }

        _handler = handler;
        (_stream, FellBackToShared) = StreamModes.Open(
            host,
            lowLatency: true,
            mode => PortAudioStreams.Open(device, AudioDirection.Input, 1, mode, sampleRate, bufferSize, OnAudio, DeviceName));
        LatencyMs = PortAudioStreamInfo.Latency(_stream).InputMs;
    }

    public void Stop()
    {
        _stalls?.End();
        PortAudioStreams.Close(ref _stream, DeviceName);
    }

    public void Dispose()
    {
        Stop();
    }

    private unsafe StreamCallbackResult OnAudio(
        IntPtr input, IntPtr output, uint frameCount, ref StreamCallbackTimeInfo timeInfo, StreamCallbackFlags statusFlags, IntPtr userData)
    {
        if ((statusFlags & StreamCallbackFlags.InputOverflow) != 0)
        {
            Interlocked.Increment(ref _overflows);
        }

        _stalls?.OnBuffer((int)frameCount);
        _handler?.OnBuffer(new ReadOnlySpan<float>((void*)input, (int)frameCount));
        return StreamCallbackResult.Continue;
    }
}
