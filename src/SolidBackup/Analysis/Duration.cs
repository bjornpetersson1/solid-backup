namespace SolidBackup.Analysis;

internal static class Duration
{
    /// <summary>The number of samples that last at least <paramref name="milliseconds"/>.</summary>
    public static long Samples(double milliseconds, int sampleRate)
    {
        return (long)Math.Ceiling(milliseconds * sampleRate / 1000);
    }

    /// <summary>The samples in the duration, rounded up to whole buffers: a burst of seven and a half comes as seven or eight.</summary>
    public static long WholeBuffers(double ms, int sampleRate, int bufferSize)
    {
        return (Samples(ms, sampleRate) + bufferSize - 1) / bufferSize * bufferSize;
    }
}
