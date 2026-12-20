using System;
using System.Threading;
using System.Threading.Tasks;

namespace Yamachu.iFacialMocap.Client;

/// <summary>
/// iFacialMocapの受信方式(UDP/TCP)の共通インターフェース。
/// </summary>
public interface IFacialMocapReceiver : IDisposable
{
    /// <summary>
    /// パース済みフレームを受け取る主API。内部で <see cref="FacialMocapParser.Parse"/> を呼び出す。
    /// <paramref name="onFrame"/> は受信ループのスレッド上で呼び出される点に注意。
    /// Unity 等でメインスレッドへのマーシャリングが必要な場合は呼び出し側で行うこと。
    /// </summary>
    Task RunAsync(Action<FacialMocapFrame> onFrame, CancellationToken cancellationToken);

    /// <summary>
    /// パースを行わず、生ペイロード文字列をそのまま受け取る低レベルAPI。
    /// </summary>
    Task RunRawAsync(Action<string> onPayload, CancellationToken cancellationToken);
}
