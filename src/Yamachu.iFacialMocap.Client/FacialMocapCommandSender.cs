using System.Net.Sockets;

namespace Yamachu.iFacialMocap.Client;

/// <summary>
/// 受信ループとは独立して、iFacialMocapへ単発の外部コマンドを送信する。
/// (参考: https://www.ifacialmocap.com/for-developer/japanese/ )
/// </summary>
public static class FacialMocapCommandSender
{
    private const string LookForwardCommand = "iFacialMocap_lookForward";

    /// <summary>
    /// アプリの「Look forward」ボタンを外部から実行する。
    /// <paramref name="iphoneIp"/> を省略した場合はLAN内にブロードキャストする。
    /// </summary>
    /// <exception cref="System.ArgumentException"><paramref name="iphoneIp"/> がIPv4アドレスとして解釈できない場合。</exception>
    public static void SendLookForward(string? iphoneIp = null, IFacialMocapLogger? logger = null)
    {
        _ = TrySendLookForward(iphoneIp, logger);
    }

    /// <summary>
    /// Look forwardコマンドを送信し、少なくとも1つの送信先への送信がOSに受理されたかを返す。
    /// 戻り値はiFacialMocap側でコマンドが実行されたことを保証しない。
    /// </summary>
    /// <exception cref="System.ArgumentException"><paramref name="iphoneIp"/> がIPv4アドレスとして解釈できない場合。</exception>
    public static bool TrySendLookForward(string? iphoneIp = null, IFacialMocapLogger? logger = null)
    {
        var iphoneAddress = MagicWordSender.ParseIPhoneAddress(iphoneIp, nameof(iphoneIp));
        var effectiveLogger = logger ?? NullFacialMocapLogger.Instance;

        using var client = new UdpClient { EnableBroadcast = true };
        return MagicWordSender.Send(client, LookForwardCommand, iphoneAddress, "[IFacialMocapCommandSender]", effectiveLogger);
    }
}
