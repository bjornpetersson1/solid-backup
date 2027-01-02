namespace SolidBackup.Import;

/// <summary>How long a conversion may take, the same for every converter.</summary>
public static class ConversionLimit
{
    public const string Message = "Konverteringen tog för lång tid och avbröts.";

    // Long enough for a 20-minute clip on a slow Mac.
    public static readonly TimeSpan Time = TimeSpan.FromMinutes(2);

    // How long stopped work gets to end by itself; it normally looks at its token many times a second.
    private static readonly TimeSpan Grace = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Runs work that can block in a call that cannot be stopped, e.g. on a network share that does not answer. When it
    /// is cancelled or takes too long its token is cancelled, and it is left behind if it does not end soon.
    /// </summary>
    /// <exception cref="ImportFailedException">The work took longer than <paramref name="limit"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellation"/> stopped it.</exception>
    public static void Run(Action<CancellationToken> work, TimeSpan limit, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        using CancellationTokenSource stop = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        CancellationToken stopped = stop.Token;
        Task task = Task.Factory.StartNew(() => work(stopped), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

        // This thread keeps the time itself: a timer's callback can come late when the computer is busy.
        WaitHandle.WaitAny([((IAsyncResult)task).AsyncWaitHandle, cancellation.WaitHandle], limit);
        if (!task.IsCompleted)
        {
            stop.Cancel();
            Task.WaitAny([task], Grace);
            cancellation.ThrowIfCancellationRequested();
            throw new ImportFailedException(Message);
        }

        task.GetAwaiter().GetResult();
    }
}
