using System;
using System.Collections.Generic;
using System.Globalization;

namespace Yamachu.iFacialMocap.Client;

/// <summary>
/// iFacialMocapのhead(頭部)姿勢情報。
/// Rot* はオイラー角回転(度)、Pos* は位置。
/// </summary>
public sealed class HeadPose
{
    public float RotX { get; init; }
    public float RotY { get; init; }
    public float RotZ { get; init; }
    public float PosX { get; init; }
    public float PosY { get; init; }
    public float PosZ { get; init; }
}

/// <summary>
/// iFacialMocapの目(rightEye/leftEye)のオイラー角回転(度)。位置情報は含まない。
/// </summary>
public sealed class EyeRotation
{
    public float RotX { get; init; }
    public float RotY { get; init; }
    public float RotZ { get; init; }
}

/// <summary>
/// 1パケット分のパース結果。
/// </summary>
public sealed class FacialMocapFrame
{
    /// <summary>
    /// iFacialMocapのブレンドシェイプ名（ARKit） -> 0〜100の値。
    /// </summary>
    public Dictionary<string, int> BlendShapes { get; } = new(StringComparer.Ordinal);

    public HeadPose? Head { get; set; }

    public EyeRotation? RightEye { get; set; }

    public EyeRotation? LeftEye { get; set; }
}

/// <summary>
/// iFacialMocapの `|` 区切りペイロードをパースする。
/// </summary>
public static class FacialMocapParser
{
    private const string HeadPrefix = "=head#";
    private const string RightEyePrefix = "rightEye#";
    private const string LeftEyePrefix = "leftEye#";

    public static FacialMocapFrame Parse(string payload)
    {
        var frame = new FacialMocapFrame();

        if (string.IsNullOrEmpty(payload))
        {
            return frame;
        }

        var tokens = payload.Split('|', StringSplitOptions.RemoveEmptyEntries);
        foreach (var token in tokens)
        {
            try
            {
                ParseToken(token, frame);
            }
            catch (Exception)
            {
                // 個別トークンの解析失敗は無視して残りのトークンの処理を続ける
            }
        }

        return frame;
    }

    private static void ParseToken(string token, FacialMocapFrame frame)
    {
        if (token.StartsWith(HeadPrefix, StringComparison.Ordinal))
        {
            ParseHead(token.AsSpan(HeadPrefix.Length), frame);
            return;
        }

        if (token.StartsWith(RightEyePrefix, StringComparison.Ordinal))
        {
            if (TryParseEye(token.AsSpan(RightEyePrefix.Length), out var rightEye))
            {
                frame.RightEye = rightEye;
            }

            return;
        }

        if (token.StartsWith(LeftEyePrefix, StringComparison.Ordinal))
        {
            if (TryParseEye(token.AsSpan(LeftEyePrefix.Length), out var leftEye))
            {
                frame.LeftEye = leftEye;
            }

            return;
        }

        ParseBlendShape(token, frame);
    }

    private static void ParseHead(ReadOnlySpan<char> rest, FacialMocapFrame frame)
    {
        Span<float> values = stackalloc float[6];
        if (!TryParseCommaSeparatedFloats(rest, values))
        {
            return;
        }

        frame.Head = new HeadPose
        {
            RotX = values[0],
            RotY = values[1],
            RotZ = values[2],
            PosX = values[3],
            PosY = values[4],
            PosZ = values[5],
        };
    }

    private static bool TryParseEye(ReadOnlySpan<char> rest, out EyeRotation eye)
    {
        Span<float> values = stackalloc float[3];
        if (!TryParseCommaSeparatedFloats(rest, values))
        {
            eye = null!;
            return false;
        }

        eye = new EyeRotation
        {
            RotX = values[0],
            RotY = values[1],
            RotZ = values[2],
        };
        return true;
    }

    /// <summary>
    /// <paramref name="rest"/> を ","区切りで <paramref name="values"/>.Length 個の float としてパースする。
    /// netstandard2.1 には MemoryExtensions.Split(Span&lt;Range&gt;, char) (.NET 8+) が無いため、
    /// カンマの位置を手動で辿って分割する。
    /// </summary>
    private static bool TryParseCommaSeparatedFloats(ReadOnlySpan<char> rest, Span<float> values)
    {
        var remaining = rest;
        for (var i = 0; i < values.Length - 1; i++)
        {
            var commaIndex = remaining.IndexOf(',');
            if (commaIndex < 0)
            {
                return false;
            }

            if (!TryParseFloat(remaining[..commaIndex], out values[i]))
            {
                return false;
            }

            remaining = remaining[(commaIndex + 1)..];
        }

        return TryParseFloat(remaining, out values[^1]);
    }

    private static void ParseBlendShape(string token, FacialMocapFrame frame)
    {
        // 名前自体にアンダースコアや(まれに)ハイフンを含む場合があるため、
        // 区切り文字("-" または "&")は名前と数値の間の "最後" の出現位置で分割する。
        // v2形式("&"区切り)は値に負符号("-")を含み得るため、"&"が存在する場合は
        // それを区切り文字として優先する("-"の位置を使うと符号と誤認するおそれがあるため)。
        var ampIndex = token.LastIndexOf('&');
        var sepIndex = ampIndex >= 0 ? ampIndex : token.LastIndexOf('-');

        if (sepIndex <= 0 || sepIndex >= token.Length - 1)
        {
            return;
        }

        var name = token.Substring(0, sepIndex);
        var valueSpan = token.AsSpan(sepIndex + 1);

        if (!TryParseInt(valueSpan, out var raw))
        {
            return;
        }

        frame.BlendShapes[name] = raw;
    }

    private static bool TryParseFloat(ReadOnlySpan<char> span, out float value)
    {
        return float.TryParse(span, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private static bool TryParseInt(ReadOnlySpan<char> span, out int value)
    {
        return int.TryParse(span, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }
}
