using PortAudioSharp;

using SolidBackup.Audio.Devices;

using PaStream = PortAudioSharp.Stream;

namespace SolidBackup.Audio.PortAudio;

/// <summary>
/// An output-only stream on one device, stereo (or mono on a one-channel device). Buffers
/// written from the input's thread pass through a <see cref="HandOverBuffer"/> to this
/// stream's callback, or a renderer fills each buffer in the callback; the mono signal is
/// played on every channel.
/// </summary>
public sealed class PortAudioOutput(AudioDeviceInfo device, AudioHost host, int sampleRate, int bufferSize) : IAudioOutput
{
    public const string DeviceName = "Ljudutgången";

    private readonly int _channels = PortAudioStreams.OutputChannels(device);

    private readonly HandOverBuffer _handOver = new(sampleRate, bufferSize, StreamModes.BurstMs(host, default));
    private readonly float[] _mono = new float[bufferSize];
    private readonly StallCounter? _stalls = PortAudioStreams.Stalls(host, sampleRate);
    private PaStream? _stream;
    private IAudioRenderer? _renderer;
    private long _underflows;

    public int SampleRate => sampleRate;

    public int BufferSize => bufferSize;

    public long OutputUnderflows => Interlocked.Read(ref _underflows) + (_stalls?.Stalls ?? 0);

    public long HandOverUnderruns => _handOver.Underruns;

    public long HandOverOverruns => _handOver.Overruns;

    public long DriftCorrections => _handOver.DriftCorrections;

    /// <summary>The output latency PortAudio reports for the open stream, in milliseconds; zero before it starts.</summary>
    public double LatencyMs { get; private set; }

    /// <summary>Whether the device had to be shared with other programs, so its latency is higher; known once it has started.</summary>
    public bool FellBackToShared { get; private set; }

    /// <param name="renderer">Fills each buffer; without one, the buffers written through the hand-over are played.</param>
    public void Start(IAudioRenderer? renderer = null)
    {
        if (_stream is not null)
        {
            throw new InvalidOperationException("The output is already started.");
        }

        _renderer = renderer ?? _handOver;
        _handOver.Reset();
        (_stream, FellBackToShared) = StreamModes.Open(
            host,
            lowLatency: true,
            mode => PortAudioStreams.Open(device, AudioDirection.Output, _channels, mode, sampleRate, bufferSize, OnAudio, DeviceName));
        LatencyMs = PortAudioStreamInfo.Latency(_stream).OutputMs;
        _stalls?.DeviceHolds(LatencyMs / 1000);
    }

    public void Write(ReadOnlySpan<float> samples)
    {
        _handOver.Write(samples);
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
        if ((statusFlags & StreamCallbackFlags.OutputUnderflow) != 0)
        {
            Interlocked.Increment(ref _underflows);
        }

        _stalls?.OnBuffer((int)frameCount);

        // PortAudio asks for bufferSize frames, as the stream was opened with; anything beyond that is silence.
        Span<float> interleaved = new((void*)output, (int)frameCount * _channels);
        Span<float> mono = _mono.AsSpan(0, Math.Min((int)frameCount, _mono.Length));
        _renderer?.Render(mono);
        PortAudioStreams.FanOut(mono, interleaved, _channels);

        return StreamCallbackResult.Continue;
    }
}
