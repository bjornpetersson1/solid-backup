using System.Diagnostics;

namespace SolidBackup.Audio;

/// <summary>
/// Counts a stream's dropouts from the times of its callbacks, for WASAPI, where PortAudio never reports them. A
/// stream that loses or misses audio falls behind the clock and stays there, while one that is only late catches up.
/// So the least a stream was behind in each short window is compared with the window before. An output can also catch
/// up after it has run dry, so there a callback that comes later than the device had sound for counts too
/// (<see cref="DeviceHolds"/>). Dropouts close together count as one. The callbacks' side neither allocates nor locks.
/// </summary>
public sealed class StallCounter(int sampleRate)
{
    // Long enough for many of Windows's 10 ms periods, short enough that the clocks' drift is far below the tolerance.
    private const double WindowSeconds = 0.25;

    // Under one period (3 ms in exclusive mode), which is the least that is lost at once. The least a stream is behind
    // varies by up to 1.3 ms between short windows in shared mode, measured in E10-1.
    private const double ToleranceSeconds = 0.002;

    // While the stream starts, its buffers fill.
    private const int StartingWindows = 3;

    // Longer than any callback is late by itself: the stream has stopped, e.g. as its device was unplugged.
    private const double QuietSeconds = 0.5;

    private double _startedAt = double.NaN;
    private double _lastAt = double.PositiveInfinity;
    private bool _ended;
    private double _windowStartedAt;
    private long _frames;
    private double _leastBehind = double.MaxValue;
    private double _previousBehind;
    private int _windows;
    private long _stalls;

    // Windows left in which the stream settles after a dropout, which is counted once.
    private int _settling;
    private double _heldSeconds = double.PositiveInfinity;

    /// <summary>The dropouts so far; a stream whose callbacks have stopped coming is in one.</summary>
    public long Stalls => StallsAt(Now());

    public long StallsAt(double seconds)
    {
        bool quiet = !_ended && seconds - Volatile.Read(ref _lastAt) > QuietSeconds;
        return Interlocked.Read(ref _stalls) + (quiet ? 1 : 0);
    }

    /// <summary>Keeps the count as it is; called before the stream is closed on purpose.</summary>
    public void End()
    {
        EndAt(Now());
    }

    public void EndAt(double seconds)
    {
        Interlocked.Exchange(ref _stalls, StallsAt(seconds));
        _ended = true;
    }

    /// <summary>For an output: how much sound its device holds when full, known once the stream is open.</summary>
    public void DeviceHolds(double seconds)
    {
        Volatile.Write(ref _heldSeconds, seconds);
    }

    /// <summary>A callback that comes now.</summary>
    /// <param name="frames">The frames it took or gave.</param>
    public void OnBuffer(int frames)
    {
        OnBuffer(Now(), frames);
    }

    /// <param name="seconds">When the callback came, on a clock that only goes forward.</param>
    /// <param name="frames">The frames it took or gave.</param>
    public void OnBuffer(double seconds, int frames)
    {
        if (double.IsNaN(_startedAt))
        {
            _startedAt = seconds;
            _windowStartedAt = seconds;
        }

        Volatile.Write(ref _lastAt, seconds);
        _frames += frames;
        double behind = seconds - _startedAt - ((double)_frames / sampleRate);
        _leastBehind = Math.Min(_leastBehind, behind);
        if (behind - _previousBehind > Volatile.Read(ref _heldSeconds) + ToleranceSeconds)
        {
            Count();
        }

        if (seconds - _windowStartedAt < WindowSeconds)
        {
            return;
        }

        if (_leastBehind - _previousBehind > ToleranceSeconds)
        {
            Count();
        }

        _windows++;
        _settling = Math.Max(0, _settling - 1);
        _previousBehind = _leastBehind;
        _leastBehind = double.MaxValue;
        _windowStartedAt = seconds;
    }

    private static double Now()
    {
        return Stopwatch.GetElapsedTime(0).TotalSeconds;
    }

    private void Count()
    {
        if (_windows < StartingWindows || _settling > 0)
        {
            return;
        }

        Interlocked.Increment(ref _stalls);

        // The rest of this window and the next one.
        _settling = 2;
    }
}
