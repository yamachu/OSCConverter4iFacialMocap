using OSCConverter4iFacialMocap;
using Yamachu.iFacialMocap.Client;

string? targetArg = null;
string? mapPath = null;
string? iphoneIp = null;
var useTcp = false;
var dataVersion = FacialMocapDataVersion.V1;
var sendLookForward = false;

for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--tcp":
            useTcp = true;
            break;

        case "--target":
            if (i + 1 >= args.Length)
            {
                Console.Error.WriteLine("--target には host:port を指定してください");
                return 1;
            }

            targetArg = args[++i];
            break;

        case "--map":
            if (i + 1 >= args.Length)
            {
                Console.Error.WriteLine("--map にはCSVファイルパスを指定してください");
                return 1;
            }

            mapPath = args[++i];
            break;

        case "--iphone":
            if (i + 1 >= args.Length)
            {
                Console.Error.WriteLine("--iphone にはiPhoneのIPアドレスを指定してください");
                return 1;
            }

            iphoneIp = args[++i];
            break;

        case "--data-version":
            if (i + 1 >= args.Length)
            {
                Console.Error.WriteLine("--data-version には v1 または v2 を指定してください");
                return 1;
            }

            var dataVersionArg = args[++i];
            switch (dataVersionArg)
            {
                case "v1":
                    dataVersion = FacialMocapDataVersion.V1;
                    break;

                case "v2":
                    dataVersion = FacialMocapDataVersion.V2;
                    break;

                default:
                    Console.Error.WriteLine($"--data-version の値が不正です (v1 または v2 を指定してください): {dataVersionArg}");
                    return 1;
            }

            break;

        case "--look-forward":
            sendLookForward = true;
            break;

        case "--help":
        case "-h":
            PrintUsage();
            return 0;

        default:
            Console.Error.WriteLine($"不明な引数です: {args[i]}");
            PrintUsage();
            return 1;
    }
}

if (sendLookForward)
{
    try
    {
        if (!FacialMocapCommandSender.TrySendLookForward(iphoneIp, new ConsoleLogger()))
        {
            Console.Error.WriteLine("lookForwardコマンドを送信できる送信先がありませんでした。");
            return 1;
        }

        Console.WriteLine("lookForwardコマンドを送信しました (iPhone側で実行されたことは確認できません)。");
        return 0;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"lookForwardコマンドの送信に失敗しました: {ex}");
        return 1;
    }
}

try
{
    var effectiveMapPath = mapPath ?? Path.Combine(AppContext.BaseDirectory, "blendshapes.csv");
    BlendShapeMap blendShapeMap;
    try
    {
        blendShapeMap = BlendShapeMap.Load(effectiveMapPath);
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
    {
        Console.Error.WriteLine($"ブレンドシェイプ対応表を読み込めません ({effectiveMapPath}): {ex.Message}");
        return 1;
    }

    Console.WriteLine($"ブレンドシェイプ対応表を読み込みました ({blendShapeMap.Count}件): {effectiveMapPath}");

    string targetHost;
    int targetPort;

    if (targetArg is not null)
    {
        var separatorIndex = targetArg.LastIndexOf(':');
        if (separatorIndex <= 0 || separatorIndex == targetArg.Length - 1 ||
            !int.TryParse(targetArg[(separatorIndex + 1)..], out targetPort) ||
            targetPort is < 1 or > 65535)
        {
            Console.Error.WriteLine($"--target の形式が不正です (host:port の形式で指定してください): {targetArg}");
            return 1;
        }

        targetHost = targetArg[..separatorIndex];
    }
    else
    {
        var discovered = await OscQueryDiscovery.DiscoverTargetAsync();
        if (discovered is null)
        {
            return 1;
        }

        (targetHost, targetPort) = discovered.Value;
    }

    var logger = new ConsoleLogger();

    using var oscSender = new OscSender(targetHost, targetPort);
    using IFacialMocapReceiver receiver = useTcp
        ? new FacialMocapTcpReceiver(iphoneIp, logger, dataVersion)
        : new FacialMocapUdpReceiver(iphoneIp, logger, dataVersion);
    using var cts = new CancellationTokenSource();

    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        cts.Cancel();
    };

    Console.WriteLine(useTcp
        ? $"iFacialMocapからのデータをTCPポート{FacialMocapTcpReceiver.TcpPort}で待ち受けます。"
        : $"iFacialMocapからのデータをUDPポート{FacialMocapUdpReceiver.Port}で待ち受けます。");
    Console.WriteLine(iphoneIp is null
        ? "マジックワードをブロードキャスト(255.255.255.255)で送信します。"
        : $"マジックワードを{iphoneIp}へ送信します。");
    Console.WriteLine($"データフォーマット: {dataVersion}");
    Console.WriteLine($"OSC送信先: {targetHost}:{targetPort}");
    Console.WriteLine("Ctrl+Cで終了します。");

    void OnFrame(FacialMocapFrame frame)
    {
        foreach (var (name, value) in frame.BlendShapes)
        {
            if (blendShapeMap.TryGetOscName(name, out var oscName))
            {
                oscSender.SendInt($"/blendshape/{oscName}", value);
            }
        }

        if (frame.Head is { } head)
        {
            oscSender.SendFloat3("/tracking/trackers/head/position", head.PosX, head.PosY, head.PosZ);
            oscSender.SendFloat3("/tracking/trackers/head/rotation", head.RotX, -head.RotY, head.RotZ);
        }
    }

    await receiver.RunAsync(OnFrame, cts.Token);

    Console.WriteLine("終了しました。");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"致命的なエラーが発生しました: {ex}");
    return 1;
}

void PrintUsage()
{
    Console.WriteLine("使い方: OSCConverter4iFacialMocap [オプション]");
    Console.WriteLine("  --target <host:port>  OSC送信先を直接指定 (指定時はOSCQuery探索をスキップ)");
    Console.WriteLine("  --map <path.csv>      ブレンドシェイプ対応表CSVのパス (省略時は同梱 blendshapes.csv)");
    Console.WriteLine("  --iphone <ip>         iPhoneのIPアドレス (省略時は255.255.255.255へブロードキャスト)");
    Console.WriteLine("  --tcp                 UDPの代わりにTCP/IPモードで受信する (PC側TCP 49986番で待受)");
    Console.WriteLine("  --data-version <ver>  iPhoneへ要求するブレンドシェイプ値のフォーマット v1|v2 (省略時はv1、v2は負の値に対応)");
    Console.WriteLine("  --look-forward        Look forwardコマンドを送信して終了する (受信は行わない)");
    Console.WriteLine("  -h, --help            このヘルプを表示");
}
