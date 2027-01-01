namespace SolidBackup.Audio;

/// <summary>An opened input and output; disposing closes both and releases the audio system.</summary>
public interface IAudioDevices : IDisposable
{
    IAudioInput Input { get; }

    IAudioOutput Output { get; }

    /// <summary>The output device's name, for the speaker check.</summary>
    string OutputDeviceName { get; }

    /// <summary>
    /// How much sound, in milliseconds, the callbacks bring at once, when that is more than a few buffers, so what
    /// passes from the input to the output must wait for it; zero where they come evenly. Before the streams have
    /// started it is the most it can be.
    /// </summary>
    double BurstMs { get; }

    /// <summary>
    /// The devices that other programs had to be let in on, so their latency is higher than it could be (Windows only);
    /// known once the streams have started.
    /// </summary>
    IReadOnlyList<string> SharedDeviceNames { get; }

    AudioCounters Counters { get; }

    /// <summary>The streams' reported latencies; known once both have started, zero before.</summary>
    ReportedLatency Latency { get; }
}
