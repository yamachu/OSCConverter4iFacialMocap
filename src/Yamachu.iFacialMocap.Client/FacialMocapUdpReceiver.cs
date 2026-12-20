using System;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Yamachu.iFacialMocap.Client;

/// <summary>
/// iFacialMocapからのUDPペイロード受信、マジックワードの送受信、再送ロジックを担当する。
/// 1インスタンスにつき <see cref="RunAsync"/> / <see cref="RunRawAsync"/> は1回だけ実行できる
/// (キャンセル時にソケットを閉じるため)。再実行する場合は新しいインスタンスを生成すること。
/// </summary>
public sealed class FacialMocapUdpReceiver : IFacialMocapReceiver
{
    public const int Port = MagicWordSender.InitPort;
    private const string MagicWord = "iFacialMocap_sahuasouryya9218sauhuiayeta91555dy3719";
    private const string LogPrefix = "[IFacialMocapUdpReceiver]";
    private static readonly TimeSpan ResendInterval = TimeSpan.FromSeconds(3);

    private readonly UdpClient _client;
    private readonly IPAddress? _iphoneAddress;
    private readonly IFacialMocapLogger _logger;
    private readonly string _magicWord;
    private int _started;

    /// <param name="iphoneIp">
    /// iPhoneのIPv4アドレス。指定した場合はそのアドレスにのみマジックワードを送り、そのアドレス以外からのパケットは無視する。
    /// null の場合はLAN内にブロードキャストする。
    /// </param>
    /// <exception cref="ArgumentException"><paramref name="iphoneIp"/> がIPv4アドレスとして解釈できない場合。</exception>
    public FacialMocapUdpReceiver(string? iphoneIp, IFacialMocapLogger? logger = null, FacialMocapDataVersion dataVersion = FacialMocapDataVersion.V1)
    {
        _iphoneAddress = MagicWordSender.ParseIPhoneAddress(iphoneIp, nameof(iphoneIp));
        _logger = logger ?? NullFacialMocapLogger.Instance;
        _magicWord = MagicWordSender.ApplyDataVersion(MagicWord, dataVersion);

        _client = new UdpClient();
        try
        {
            _client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            _client.EnableBroadcast = true;
            DisableUdpConnectionReset(_client.Client);
            _client.Client.Bind(new IPEndPoint(IPAddress.Any, Port));
        }
        catch
        {
            _client.Dispose();
            throw;
        }
    }

    /// <inheritdoc />
    public Task RunAsync(Action<FacialMocapFrame> onFrame, CancellationToken cancellationToken)
    {
        return RunRawAsync(payload => onFrame(FacialMocapParser.Parse(payload)), cancellationToken);
    }

    /// <summary>
    /// 受信ループを開始する。個々のパケット処理・受信での例外はログ出力のみでクラッシュしない。
    /// </summary>
    /// <exception cref="InvalidOperationException">既に実行済み、または実行中の場合。</exception>
    public async Task RunRawAsync(Action<string> onPayload, CancellationToken cancellationToken)
    {
        if (Interlocked.Exchange(ref _started, 1) != 0)
        {
            throw new InvalidOperationException("IFacialMocapUdpReceiver は1インスタンスにつき1回だけ実行できます。");
        }

        SendMagicWord();

        // netstandard2.1 には UdpClient.ReceiveAsync(CancellationToken) (.NET 5+) が無いため、
        // キャンセル時にソケットを閉じることでReceiveAsyncを中断させる。
        using var ctRegistration = cancellationToken.Register(() => _client.Close());

        Task<UdpReceiveResult>? pendingReceive = null;
        IPAddress? lastRemoteAddress = null;

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                pendingReceive ??= _client.ReceiveAsync();

                var (received, result) = await ResendWaiter.WaitAsync(
                    pendingReceive,
                    () =>
                    {
                        _logger.Error($"{LogPrefix} データを受信できていません。マジックワードを再送します。");
                        SendMagicWord();
                    },
                    ResendInterval,
                    cancellationToken).ConfigureAwait(false);

                if (!received)
                {
                    break;
                }

                pendingReceive = null;

                var remoteAddress = result.RemoteEndPoint.Address;
                if (_iphoneAddress is not null && !_iphoneAddress.Equals(remoteAddress))
                {
                    continue;
                }

                var payload = Encoding.UTF8.GetString(result.Buffer);

                // 自分(または同一LAN上の他PC)がブロードキャストしたマジックワードもこのポートに届くため除外する。
                if (payload.StartsWith(MagicWordSender.CommandPrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                // 60FPSで届くため毎パケットはログに出さず、送信元が変わったときだけ出す。
                if (!remoteAddress.Equals(lastRemoteAddress))
                {
                    _logger.Info($"{LogPrefix} {remoteAddress} からデータの受信を開始しました。");
                    lastRemoteAddress = remoteAddress;
                }

                try
                {
                    onPayload(payload);
                }
                catch (Exception ex)
                {
                    _logger.Error($"{LogPrefix} ペイロード処理中にエラーが発生しました: {ex.Message}");
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (SocketException) when (cancellationToken.IsCancellationRequested)
            {
                // キャンセルによる _client.Close() 経由の中断
                break;
            }
            catch (Exception ex)
            {
                pendingReceive = null;
                _logger.Error($"{LogPrefix} UDP受信中にエラーが発生しました: {ex.Message}");

                try
                {
                    await Task.Delay(500, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    private void SendMagicWord()
    {
        MagicWordSender.Send(_client, _magicWord, _iphoneAddress, LogPrefix, _logger);
    }

    /// <summary>
    /// Windowsでは送信先ポートが閉じていた際のICMP Port Unreachableにより、
    /// 以降の受信が SocketException(10054: WSAECONNRESET) で失敗し続けることがあるため無効化する。
    /// </summary>
    private void DisableUdpConnectionReset(Socket socket)
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return;
        }

        const int SIO_UDP_CONNRESET = unchecked((int)0x9800000C);
        try
        {
            socket.IOControl(SIO_UDP_CONNRESET, new byte[] { 0, 0, 0, 0 }, null);
        }
        catch (Exception ex)
        {
            _logger.Error($"{LogPrefix} SIO_UDP_CONNRESET の設定に失敗しました: {ex.Message}");
        }
    }

    public void Dispose()
    {
        _client.Dispose();
    }
}
