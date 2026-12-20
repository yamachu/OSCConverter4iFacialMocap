using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace Yamachu.iFacialMocap.Client;

/// <summary>
/// iFacialMocapへの初期化コマンド(マジックワード)をUDPで送信する共通処理。
/// UDPモード・TCPモードの両方の受信クラスから利用する内部実装の詳細。
/// </summary>
internal static class MagicWordSender
{
    public const int InitPort = 49983;

    /// <summary>
    /// 初期化コマンドに "|sendDataVersion=v2" 等のオプションを付与する。
    /// (参考: https://www.ifacialmocap.com/for-developer/japanese/ )
    /// </summary>
    public static string ApplyDataVersion(string magicWord, FacialMocapDataVersion dataVersion)
    {
        return dataVersion switch
        {
            FacialMocapDataVersion.V2 => magicWord + "|sendDataVersion=v2",
            _ => magicWord,
        };
    }

    /// <summary>
    /// iFacialMocapのコマンド/データであることを示すプレフィックス。自分や他PCが送ったマジックワードの判別に使う。
    /// </summary>
    public const string CommandPrefix = "iFacialMocap_";

    /// <summary>
    /// 利用者から渡されたiPhoneのIPアドレス文字列を検証する。
    /// 不正な値を受信ループ内で初めて検出して落ちることがないよう、コンストラクタ等の入口で呼び出す。
    /// </summary>
    public static IPAddress? ParseIPhoneAddress(string? iphoneIp, string paramName)
    {
        if (iphoneIp is null)
        {
            return null;
        }

        if (!IPAddress.TryParse(iphoneIp, out var address) || address.AddressFamily != AddressFamily.InterNetwork)
        {
            throw new ArgumentException($"iPhoneのIPv4アドレスとして解釈できません: '{iphoneIp}'", paramName);
        }

        return address;
    }

    public static bool Send(UdpClient client, string magicWord, IPAddress? iphoneAddress, string logPrefix, IFacialMocapLogger logger)
    {
        var data = Encoding.UTF8.GetBytes(magicWord);
        var sent = false;

        var targets = iphoneAddress is not null
            ? new[] { iphoneAddress }
            : GetBroadcastAddresses(logger).Append(IPAddress.Broadcast).Distinct().ToArray();

        foreach (var target in targets)
        {
            try
            {
                logger.Info($"{logPrefix} マジックワードを送信します: {target}:{InitPort}");
                client.Send(data, data.Length, new IPEndPoint(target, InitPort));
                sent = true;
            }
            catch (Exception ex)
            {
                logger.Error($"{logPrefix} マジックワードの送信に失敗しました ({target}): {ex.Message}");
            }
        }

        return sent;
    }

    /// <summary>
    /// 255.255.255.255宛のブロードキャストを破棄するルーター/APがあるため、
    /// 各ネットワークインターフェースのサブネット指定ブロードキャストアドレスも併用する。
    /// </summary>
    public static IEnumerable<IPAddress> GetBroadcastAddresses(IFacialMocapLogger logger)
    {
        var results = new List<IPAddress>();

        try
        {
            foreach (var networkInterface in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (networkInterface.OperationalStatus != OperationalStatus.Up ||
                    networkInterface.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                {
                    continue;
                }

                foreach (var unicast in networkInterface.GetIPProperties().UnicastAddresses)
                {
                    if (unicast.Address.AddressFamily != AddressFamily.InterNetwork || unicast.IPv4Mask is null)
                    {
                        continue;
                    }

                    var addressBytes = unicast.Address.GetAddressBytes();
                    var maskBytes = unicast.IPv4Mask.GetAddressBytes();
                    var broadcastBytes = new byte[4];
                    for (var i = 0; i < 4; i++)
                    {
                        broadcastBytes[i] = (byte)(addressBytes[i] | ~maskBytes[i]);
                    }

                    results.Add(new IPAddress(broadcastBytes));
                }
            }
        }
        catch (Exception ex)
        {
            logger.Error($"[MagicWordSender] ブロードキャストアドレスの取得に失敗しました: {ex.Message}");
        }

        return results;
    }
}
