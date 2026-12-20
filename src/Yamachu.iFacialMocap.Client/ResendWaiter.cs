using System;
using System.Threading;
using System.Threading.Tasks;

namespace Yamachu.iFacialMocap.Client;

/// <summary>
/// 非同期操作の完了を待ちつつ、一定間隔ごとに完了していなければコールバックを呼び出す。
/// UDP/TCP受信クラスに共通する「応答が来るまで定期的にマジックワードを再送する」処理をまとめたもの。
/// </summary>
internal static class ResendWaiter
{
    /// <summary>
    /// <paramref name="pending"/> の完了を待つ。<paramref name="resendInterval"/> 経過しても
    /// 完了していなければ <paramref name="onResend"/> を呼び出し、待機を続ける。
    /// <paramref name="cancellationToken"/> がキャンセルされた場合は <c>Completed: false</c> を返す
    /// (T が値型の場合でも表現できるよう、nullable ではなくタプルで完了有無を返す)。
    /// <paramref name="pending"/> がキャンセル以外の例外で完了した場合はその例外がそのまま送出される。
    /// </summary>
    public static async Task<(bool Completed, T Value)> WaitAsync<T>(
        Task<T> pending,
        Action onResend,
        TimeSpan resendInterval,
        CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            // 受信のたびに呼ばれるため、pending が先に完了した場合はタイマーを即座に破棄する
            // (放置すると高頻度受信時に未完了の Task.Delay が大量に滞留する)。
            using var delayCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var timeoutTask = Task.Delay(resendInterval, delayCts.Token);
            var completed = await Task.WhenAny(pending, timeoutTask).ConfigureAwait(false);

            if (completed == pending)
            {
                delayCts.Cancel();
                return (true, await pending.ConfigureAwait(false));
            }

            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            onResend();
        }

        // 呼び出し側が pending を破棄(ソケットのClose等)すると例外で完了するため、
        // UnobservedTaskException にならないよう例外を観測しておく。
        _ = pending.ContinueWith(
            static t => _ = t.Exception,
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);

        return (false, default!);
    }
}
