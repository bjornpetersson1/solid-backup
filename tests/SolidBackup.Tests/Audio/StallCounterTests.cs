using SolidBackup.Audio;

namespace SolidBackup.Tests.Audio;

/// <summary>E10-1: the dropouts PortAudio does not report on Windows are counted from the callbacks' times.</summary>
public class StallCounterTests
{
    private const int SampleRate = 48_000;
    private const int Frames = 64;

    // When the last buffer played came.
    private double _end;

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(8)]
    public void SteadyAudio_InBursts_OnADriftingClock_HasNoStalls(int buffersPerBurst)
    {
        StallCounter counter = new(SampleRate);

        Play(counter, seconds: 60, buffersPerBurst, drift: 0.001);

        Assert.Equal(0, counter.StallsAt(_end));
    }

    [Fact]
    public void ALateCallbackThatCatchesUp_IsNoStall()
    {
        StallCounter counter = new(SampleRate);

        // 20 ms late once, and then everything that waited at once.
        Play(counter, seconds: 5, buffersPerBurst: 2, late: time => time is > 2 and < 2.02 ? 2.02 : time);

        Assert.Equal(0, counter.StallsAt(_end));
    }

    [Theory]
    [InlineData(0.003)]
    [InlineData(0.15)]
    public void AudioLostForGood_IsOneStall_EachTime(double lostSeconds)
    {
        StallCounter counter = new(SampleRate);

        Play(counter, seconds: 5, buffersPerBurst: 2, late: time => time + (time > 2 ? lostSeconds : 0) + (time > 4 ? lostSeconds : 0));

        Assert.Equal(2, counter.StallsAt(_end));
    }

    [Theory]
    [InlineData(0.003, 0)]
    [InlineData(0.02, 1)]
    public void AnOutputThatCatchesUp_HasStalled_OnlyWhenItsDeviceRanDry(double lateSeconds, int stalls)
    {
        StallCounter counter = new(SampleRate);
        counter.DeviceHolds(0.0043);

        Play(counter, seconds: 5, buffersPerBurst: 2, late: time => time > 2 && time < 2 + lateSeconds ? 2 + lateSeconds : time);

        Assert.Equal(stalls, counter.StallsAt(_end));
    }

    [Fact]
    public void AnOutputThatLosesAudioForGood_IsCountedOnce()
    {
        StallCounter counter = new(SampleRate);
        counter.DeviceHolds(0.0043);

        Play(counter, seconds: 5, buffersPerBurst: 2, late: time => time > 2 ? time + 0.1 : time);

        Assert.Equal(1, counter.StallsAt(_end));
    }

    [Fact]
    public void AStreamThatGoesQuiet_IsInADropout_AndStaysCountedOnce()
    {
        StallCounter counter = new(SampleRate);
        Play(counter, seconds: 5, buffersPerBurst: 2);

        Assert.Equal(0, counter.StallsAt(5.1));
        Assert.Equal(1, counter.StallsAt(6));
        counter.EndAt(6);
        Assert.Equal(1, counter.StallsAt(60));
    }

    [Fact]
    public void AStreamClosedOnPurpose_IsNotInADropout()
    {
        StallCounter counter = new(SampleRate);
        Assert.Equal(0, counter.StallsAt(60));
        Play(counter, seconds: 5, buffersPerBurst: 2);

        counter.EndAt(5.1);

        Assert.Equal(0, counter.StallsAt(60));
    }

    [Fact]
    public void Counting_AllocatesNothing()
    {
        StallCounter counter = new(SampleRate);
        counter.OnBuffer(0, Frames);
        long before = GC.GetAllocatedBytesForCurrentThread();

        Play(counter, seconds: 1, buffersPerBurst: 1);

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    // The times at which buffers come when the audio runs at its rate (a little off with drift), moved by late.
    private void Play(StallCounter counter, double seconds, int buffersPerBurst, double drift = 0, Func<double, double>? late = null)
    {
        double burst = (double)buffersPerBurst * Frames / SampleRate * (1 + drift);
        for (double time = 0; time < seconds; time += burst)
        {
            for (int buffer = 0; buffer < buffersPerBurst; buffer++)
            {
                _end = late is null ? time : late(time);
                counter.OnBuffer(_end, Frames);
            }
        }
    }
}
