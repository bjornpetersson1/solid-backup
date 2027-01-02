using SolidBackup.Import;

namespace SolidBackup.Tests.Import;

/// <summary>E10-2: a conversion stuck in a call that cannot be stopped is left behind.</summary>
public sealed class ConversionLimitTests : IDisposable
{
    private static readonly TimeSpan Plenty = TimeSpan.FromMinutes(1);

    private readonly ManualResetEventSlim _answer = new();
    private readonly ManualResetEventSlim _stuck = new();

    public void Dispose()
    {
        _answer.Set();
    }

    [Fact]
    public void StuckWork_IsLeftBehind_WhenCancelled()
    {
        using CancellationTokenSource cancel = new();
        Task run = Task.Run(() => ConversionLimit.Run(Stuck, Plenty, cancel.Token));
        _stuck.Wait();

        cancel.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() => run.GetAwaiter().GetResult());
        Assert.False(_answer.IsSet);
    }

    [Fact]
    public void StuckWork_IsLeftBehind_AfterTheLimit()
    {
        ImportFailedException exception = Assert.Throws<ImportFailedException>(
            () => ConversionLimit.Run(Stuck, TimeSpan.FromMilliseconds(50), CancellationToken.None));

        Assert.Equal(ConversionLimit.Message, exception.Message);
    }

    [Fact]
    public void WorkThatFails_GivesItsOwnError_AndCancelledWorkNeverStarts()
    {
        Assert.Throws<ImportFailedException>(() => ConversionLimit.Run(_ => throw new ImportFailedException("fel"), Plenty, CancellationToken.None));
        Assert.ThrowsAny<OperationCanceledException>(() => ConversionLimit.Run(Stuck, Plenty, new CancellationToken(canceled: true)));
        Assert.False(_stuck.IsSet);
    }

    private void Stuck(CancellationToken stopped)
    {
        _stuck.Set();
        _answer.Wait(CancellationToken.None);
    }
}
