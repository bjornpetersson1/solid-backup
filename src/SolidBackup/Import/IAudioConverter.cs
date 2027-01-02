namespace SolidBackup.Import;

/// <summary>Turns an audio file that is not a WAV at the app's rate into a mono WAV file (E8-4).</summary>
public interface IAudioConverter
{
    /// <summary>The kinds of files it can convert besides WAV, as lower-case extensions with the dot.</summary>
    IReadOnlyList<string> Extensions { get; }

    /// <summary>Converts <paramref name="source"/> to a mono WAV file at <paramref name="destination"/>.</summary>
    /// <exception cref="ImportFailedException">The conversion failed, with a Swedish message.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellation"/> stopped it.</exception>
    void ConvertToWav(string source, string destination, int sampleRate, CancellationToken cancellation);
}
