using VRC.OSCQuery;

namespace OSCConverter4iFacialMocap;

/// <summary>
/// mDNSによるOSC探索と送信先の決定を行う。
/// VRChat等の一部実装ではOSCQuery(_oscjson._tcp)のHOST_INFOが返すOSC_IPが127.0.0.1固定
/// (同一PC上での利用が前提)になっていることがあるため、HOST_INFOの内容は信用せず、
/// OSC(_osc._udp)自体のmDNS広告をそのまま探索し、そこで解決されたアドレス/ポートを送信先として使う。
/// (参考: https://qiita.com/Minetake/items/0f1a2eecf4ed60fbd2ee でも、VRChat自身が他サービスを
///  discoverする際はHOST_INFOの中身をほぼ無視し、mDNSで解決したIP/ポートをそのまま送信先として
///  登録していると説明されている)
/// </summary>
public static class OscQueryDiscovery
{
    private static readonly TimeSpan DiscoveryWaitTime = TimeSpan.FromSeconds(3);

    /// <summary>
    /// OSCサービスを探索し、送信先(host, port)を決定する。
    /// 見つからない場合はnullを返す(呼び出し側で --target の利用を案内すること)。
    /// </summary>
    public static async Task<(string Host, int Port)?> DiscoverTargetAsync()
    {
        var oscFound = new List<OSCQueryServiceProfile>();
        var oscQueryFound = new List<OSCQueryServiceProfile>();
        var sync = new object();

        using var service = new OSCQueryServiceBuilder()
            .WithDiscovery(new MeaModDiscovery())
            .AddListenerForServiceType(profile =>
            {
                lock (sync)
                {
                    if (!oscFound.Contains(profile))
                    {
                        oscFound.Add(profile);
                    }
                }
            }, OSCQueryServiceProfile.ServiceType.OSC)
            .AddListenerForServiceType(profile =>
            {
                lock (sync)
                {
                    if (!oscQueryFound.Contains(profile))
                    {
                        oscQueryFound.Add(profile);
                    }
                }
            }, OSCQueryServiceProfile.ServiceType.OSCQuery)
            .Build();

        Console.WriteLine($"OSCサービス(_osc._udp)を探索しています... ({DiscoveryWaitTime.TotalSeconds:0}秒待機)");
        await Task.Delay(DiscoveryWaitTime).ConfigureAwait(false);

        service.RefreshServices();
        await Task.Delay(DiscoveryWaitTime).ConfigureAwait(false);

        List<OSCQueryServiceProfile> oscProfiles;
        List<OSCQueryServiceProfile> oscQueryProfiles;
        lock (sync)
        {
            // 念のためRefreshServices前に集まっていた分も含め、サービス一覧から最新集合をマージする
            foreach (var profile in service.GetOSCServices())
            {
                if (!oscFound.Contains(profile))
                {
                    oscFound.Add(profile);
                }
            }

            foreach (var profile in service.GetOSCQueryServices())
            {
                if (!oscQueryFound.Contains(profile))
                {
                    oscQueryFound.Add(profile);
                }
            }

            oscProfiles = new List<OSCQueryServiceProfile>(oscFound);
            oscQueryProfiles = new List<OSCQueryServiceProfile>(oscQueryFound);
        }

        if (oscProfiles.Count == 0)
        {
            Console.Error.WriteLine("OSCサービス(_osc._udp)が見つかりませんでした。--target <host:port> オプションで送信先を直接指定してください。");
            return null;
        }

        OSCQueryServiceProfile? selected;
        if (oscProfiles.Count == 1)
        {
            selected = oscProfiles[0];
            Console.WriteLine($"OSCサービスが見つかりました: {selected.name} ({selected.address}:{selected.port})");
        }
        else
        {
            selected = PromptSelection(oscProfiles);
        }

        if (selected is null)
        {
            return null;
        }

        // 対応するOSCQuery(HTTP)サービスが見つかれば、疎通確認としてHOST_INFOを取得する(結果は送信先の決定には使わない)
        var matchingQueryService = oscQueryProfiles.Find(p => p.name == selected.name);
        if (matchingQueryService is not null)
        {
            try
            {
                var hostInfo = await Extensions.GetHostInfo(matchingQueryService.address, matchingQueryService.port).ConfigureAwait(false);
                Console.WriteLine(hostInfo is not null
                    ? $"疎通確認OK: {matchingQueryService.name} (OSC_TRANSPORT: {hostInfo.oscTransport})"
                    : "疎通確認: HOST_INFOの取得に失敗しましたが、続行します。");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"疎通確認中にエラーが発生しましたが、続行します: {ex.Message}");
            }
        }

        Console.WriteLine($"送信先: {selected.address}:{selected.port}");
        return (selected.address.ToString(), selected.port);
    }

    private static OSCQueryServiceProfile? PromptSelection(List<OSCQueryServiceProfile> profiles)
    {
        Console.WriteLine("複数のOSCサービスが見つかりました:");
        for (var i = 0; i < profiles.Count; i++)
        {
            Console.WriteLine($"  [{i}] {profiles[i].name} ({profiles[i].address}:{profiles[i].port})");
        }

        while (true)
        {
            Console.Write($"番号を選択してください (0-{profiles.Count - 1}): ");
            var input = Console.ReadLine();
            if (input is null)
            {
                Console.Error.WriteLine("標準入力が閉じられています。--target <host:port> を指定してください。");
                return null;
            }

            if (int.TryParse(input, out var index) && index >= 0 && index < profiles.Count)
            {
                return profiles[index];
            }

            Console.WriteLine("無効な入力です。もう一度入力してください。");
        }
    }
}
