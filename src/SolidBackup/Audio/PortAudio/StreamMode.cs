namespace SolidBackup.Audio.PortAudio;

/// <summary>How a stream is opened on its device.</summary>
public enum StreamMode
{
    /// <summary>As the audio system does it; the only way on macOS.</summary>
    Default,

    /// <summary>WASAPI with the device to itself: low latency, and other programs are silent on it.</summary>
    WasapiExclusive,

    /// <summary>WASAPI through Windows's mixer, which also converts the sample rate.</summary>
    WasapiShared,
}

/// <summary>Chooses the mode a stream is opened in.</summary>
public static class StreamModes
{
    // The period of Windows's mixer, which hands over that much at once in shared mode.
    private const double MixerPeriodMs = 10;

    /// <summary>
    /// The most sound the callbacks bring at once (<see cref="IAudioDevices.BurstMs"/>). On WASAPI it is a period,
    /// which in exclusive mode is the device's own: a stream's latency is at least that. With
    /// <paramref name="latency"/> zero, as before the streams have started, it is the mixer's.
    /// </summary>
    public static double BurstMs(AudioHost host, ReportedLatency latency)
    {
        if (host != AudioHost.Wasapi)
        {
            return 0;
        }

        double longest = Math.Max(latency.InputMs, latency.OutputMs);
        return longest > 0 ? Math.Min(longest, MixerPeriodMs) : MixerPeriodMs;
    }

    /// <summary>
    /// Opens with <paramref name="open"/>. On WASAPI a stream that needs low latency gets the device to itself, or is
    /// shared when that fails; <c>FellBack</c> then says so.
    /// </summary>
    /// <exception cref="AudioDeviceException">No mode could be opened.</exception>
    public static (T Stream, bool FellBack) Open<T>(AudioHost host, bool lowLatency, Func<StreamMode, T> open)
    {
        if (host != AudioHost.Wasapi)
        {
            return (open(StreamMode.Default), false);
        }

        if (!lowLatency)
        {
            return (open(StreamMode.WasapiShared), false);
        }

        try
        {
            return (open(StreamMode.WasapiExclusive), false);
        }
        catch (AudioDeviceException)
        {
            // Another program has the device, Windows does not allow it, or the device lacks the sample rate.
            return (open(StreamMode.WasapiShared), true);
        }
    }
}
