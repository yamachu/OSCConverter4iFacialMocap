using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Yamachu.iFacialMocap.Client;

/// <summary>
/// iFacialMocapのTCP/IPモードでの受信を担当する。
/// 初期化コマンドはUDPで送信し、データ本体はPCがTCPサーバーとなりiOS側からの接続を待ち受ける。
/// UDPでの直接受信がファイアウォール等でブロックされる環境向けの代替経路。
/// 1インスタンスにつき <see cref="RunAsync"/> / <see cref="RunRawAsync"/> は1回だけ実行できる。
/// </summary>
public sealed class FacialMocapTcpReceiver : IFacialMocapReceiver
{
    public const int TcpPort = 49986;
    private const string InitMagicWord = "iFacialMocap_UDPTCP_sahuasouryya9218sauhuiayeta91555dy3719";
    private const string StopMagicWord = "iFacialMocap_UDPTCPSTOP_sahuasouryya9218sauhuiayeta91555dy3719";
    private const string LogPrefix = "[IFacialMocapTcpReceiver]";
    private static readonly TimeSpan ResendInterval = TimeSpan.FromSeconds(3);

    private readonly UdpClient _initClient;
    private readonly TcpListener _tcpListener;
    private readonly IPAddress? _iphoneAddress;
    private readonly IFacialMocapLogger _logger;
    private readonly string _initMagicWord;
    private int _started;
    private volatile bool _disposed;

    /// <param name="iphoneIp">
    /// iPhoneのIPv4アドレス。null の場合は初期化コマンドをLAN内にブロードキャストする。
    /// </param>
    /// <exception cref="ArgumentException"><paramref name="iphoneIp"/> がIPv4アドレスとして解釈できない場合。</exception>
    public FacialMocapTcpReceiver(string? iphoneIp, IFacialMocapLogger? logger = null, FacialMocapDataVersion dataVersion = FacialMocapDataVersion.V1)
    {
        _iphoneAddress = MagicWordSender.ParseIPhoneAddress(iphoneIp, nameof(iphoneIp));
        _logger = logger ?? NullFacialMocapLogger.Instance;
        _initMagicWord = MagicWordSender.ApplyDataVersion(InitMagicWord, dataVersion);

        _initClient = new UdpClient { EnableBroadcast = true };
        _tcpListener = new TcpListener(IPAddress.Any, TcpPort);
    }

    /// <inheritdoc />
    public Task RunAsync(Action<FacialMocapFrame> onFrame, CancellationToken cancellationToken)
    {
        return RunRawAsync(payload => onFrame(FacialMocapParser.Parse(payload)), cancellationToken);
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">既に実行済み、または実行中の場合。</exception>
    public async Task RunRawAsync(Action<string> onPayload, CancellationToken cancellationToken)
    {
        if (Interlocked.Exchange(ref _started, 1) != 0)
        {
            throw new InvalidOperationException("IFacialMocapTcpReceiver は1インスタンスにつき1回だけ実行できます。");
        }

        _tcpListener.Start();
        _logger.Info($"{LogPrefix} TCPポート{TcpPort}で接続を待ち受けます。");

        // netstandard2.1 には TcpListener.AcceptTcpClientAsync(CancellationToken) (.NET 6+) が無いため、
        // キャンセル時に Stop() することで待受を中断させる。
        using var ctRegistration = cancellationToken.Register(() => _tcpListener.Stop());

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                SendInitMagicWord();

                using var client = await AcceptWithResendAsync(cancellationToken).ConfigureAwait(false);
                if (client is null)
                {
                    // キャンセル、または Dispose() により待受が終了した
                    break;
                }

                var remoteEndPoint = client.Client.RemoteEndPoint;
                _logger.Info($"{LogPrefix} {remoteEndPoint} からTCP接続を受け付けました。");

                try
                {
                    await ReadFramesAsync(client, onPayload, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception) when (cancellationToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.Error($"{LogPrefix} TCP受信中にエラーが発生しました: {ex.Message}");
                }

                _logger.Info($"{LogPrefix} TCP接続が切断されました。再接続を待ち受けます。");
            }
        }
        finally
        {
            _tcpListener.Stop();
            SendStopMagicWord();
        }
    }

    private async Task<TcpClient?> AcceptWithResendAsync(CancellationToken cancellationToken)
    {
        try
        {
            var pendingAccept = _tcpListener.AcceptTcpClientAsync();

            var (accepted, client) = await ResendWaiter.WaitAsync(
                pendingAccept,
                () =>
                {
                    _logger.Error($"{LogPrefix} TCP接続がありません。マジックワードを再送します。");
                    SendInitMagicWord();
                },
                ResendInterval,
                cancellationToken).ConfigureAwait(false);

            if (accepted && cancellationToken.IsCancellationRequested)
            {
                client.Dispose();
                return null;
            }

            return accepted ? client : null;
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (ObjectDisposedException)
        {
            return null;
        }
        catch (SocketException) when (cancellationToken.IsCancellationRequested || _disposed)
        {
            // キャンセルまたは Dispose() による _tcpListener.Stop() 経由の中断
            return null;
        }
    }

    private async Task ReadFramesAsync(TcpClient client, Action<string> onPayload, CancellationToken cancellationToken)
    {
        // ランタイム(Unity/Mono等)によっては NetworkStream.ReadAsync がトークンを無視するため、
        // キャンセル時に接続自体を閉じて確実に読み取りを中断させる。
        using var ctRegistration = cancellationToken.Register(client.Close);

        var stream = client.GetStream();
        var buffer = new byte[8192];
        var decoder = new TcpFrameDecoder();

        while (!cancellationToken.IsCancellationRequested)
        {
            var read = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }

            var payloads = decoder.Append(buffer, 0, read, out var overflowed);
            if (overflowed)
            {
                _logger.Error($"{LogPrefix} フレーム終端が見つからないまま受信データが上限を超えたため破棄しました。");
            }

            foreach (var payload in payloads)
            {
                try
                {
                    onPayload(payload);
                }
                catch (Exception ex)
                {
                    _logger.Error($"{LogPrefix} ペイロード処理中にエラーが発生しました: {ex.Message}");
                }
            }
        }
    }

    private void SendInitMagicWord()
    {
        MagicWordSender.Send(_initClient, _initMagicWord, _iphoneAddress, LogPrefix, _logger);
    }

    private void SendStopMagicWord()
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            MagicWordSender.Send(_initClient, StopMagicWord, _iphoneAddress, LogPrefix, _logger);
        }
        catch (Exception ex)
        {
            _logger.Error($"{LogPrefix} 終了コマンドの送信に失敗しました: {ex.Message}");
        }
    }

    public void Dispose()
    {
        _disposed = true;
        _tcpListener.Stop();
        _initClient.Dispose();
    }
}
