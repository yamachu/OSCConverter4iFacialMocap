using System.Threading;
using System.Threading.Tasks;
using Yamachu.iFacialMocap.Client;

namespace Yamachu.iFacialMocap.Client.Tests;

public class ResendWaiterTests
{
    [Fact]
    public async Task WaitAsync_CompletesBeforeResendInterval_DoesNotInvokeOnResend()
    {
        var resendCount = 0;
        using var cts = new CancellationTokenSource();

        var result = await ResendWaiter.WaitAsync(
            Task.FromResult(42),
            () => resendCount++,
            TimeSpan.FromSeconds(10),
            cts.Token);

        Assert.True(result.Completed);
        Assert.Equal(42, result.Value);
        Assert.Equal(0, resendCount);
    }

    [Fact]
    public async Task WaitAsync_SlowOperation_InvokesOnResendBeforeCompleting()
    {
        var resendCount = 0;
        using var cts = new CancellationTokenSource();

        var pending = Task.Delay(150).ContinueWith(_ => "done");

        var result = await ResendWaiter.WaitAsync(
            pending,
            () => resendCount++,
            TimeSpan.FromMilliseconds(30),
            cts.Token);

        Assert.True(result.Completed);
        Assert.Equal("done", result.Value);
        Assert.True(resendCount >= 1);
    }

    [Fact]
    public async Task WaitAsync_CancelledBeforeCompletion_ReturnsNotCompleted()
    {
        using var cts = new CancellationTokenSource();
        var neverCompletes = new TaskCompletionSource<int>();

        cts.CancelAfter(TimeSpan.FromMilliseconds(50));

        var result = await ResendWaiter.WaitAsync(
            neverCompletes.Task,
            () => { },
            TimeSpan.FromMilliseconds(20),
            cts.Token);

        Assert.False(result.Completed);
    }
}
