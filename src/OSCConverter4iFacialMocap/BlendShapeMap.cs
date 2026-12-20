namespace OSCConverter4iFacialMocap;

/// <summary>
/// iFacialMocapのブレンドシェイプ名からOSCパラメータ名への対応表。
/// CSV形式: "iFacialMocap名,OSCパラメータ名" (1行1対応。"#"で始まる行と空行はスキップ)
/// </summary>
public sealed class BlendShapeMap
{
    private readonly Dictionary<string, string> _map;

    private BlendShapeMap(Dictionary<string, string> map)
    {
        _map = map;
    }

    public int Count => _map.Count;

    public static BlendShapeMap Load(string path)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var rawLine in File.ReadLines(path))
        {
            var line = rawLine.Trim();

            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            if (line.Equals("ifacialmocap,osc", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var commaIndex = line.IndexOf(',');
            if (commaIndex <= 0 || commaIndex == line.Length - 1)
            {
                continue;
            }

            var from = line[..commaIndex].Trim();
            var to = line[(commaIndex + 1)..].Trim();

            if (from.Length == 0 || to.Length == 0)
            {
                continue;
            }

            map[from] = to;
        }

        return new BlendShapeMap(map);
    }

    public bool TryGetOscName(string iFacialMocapName, out string oscName)
    {
        return _map.TryGetValue(iFacialMocapName, out oscName!);
    }
}
