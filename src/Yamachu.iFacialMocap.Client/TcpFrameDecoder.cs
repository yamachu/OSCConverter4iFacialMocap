using System;
using System.Collections.Generic;
using System.Text;

namespace Yamachu.iFacialMocap.Client;

/// <summary>
/// TCPで細切れに届くバイト列を "___iFacialMocap" 終端ごとのペイロード文字列に復元する。
/// </summary>
internal sealed class TcpFrameDecoder
{
    public const string FrameTerminator = "___iFacialMocap";

    // 1フレームは数KB程度なので、終端が来ないまま溜まり続ける場合は異常データとして破棄する。
    internal const int MaxBufferedChars = 1024 * 1024;

    // チャンク境界でUTF-8のマルチバイト文字が分断されても正しく復号できるよう、状態を持つDecoderを使う。
    private readonly Decoder _decoder = new UTF8Encoding(false).GetDecoder();
    private readonly StringBuilder _buffer = new();
    private char[] _charBuffer = Array.Empty<char>();

    /// <summary>
    /// 受信したバイト列を追加し、完結したペイロードを返す。空のペイロードは返さない。
    /// </summary>
    /// <param name="overflowed">終端が見つからないままバッファ上限を超えたため破棄した場合に true。</param>
    public List<string> Append(byte[] bytes, int offset, int count, out bool overflowed)
    {
        var charCount = _decoder.GetCharCount(bytes, offset, count);
        if (_charBuffer.Length < charCount)
        {
            _charBuffer = new char[charCount];
        }

        var decoded = _decoder.GetChars(bytes, offset, count, _charBuffer, 0);

        // 終端文字列がチャンク境界をまたぐ可能性があるため、直前の残りの末尾から検索を再開する。
        var searchStart = Math.Max(0, _buffer.Length - (FrameTerminator.Length - 1));
        _buffer.Append(_charBuffer, 0, decoded);

        var payloads = new List<string>();
        var text = _buffer.ToString();
        var frameStart = 0;
        int terminatorIndex;
        while ((terminatorIndex = text.IndexOf(FrameTerminator, searchStart, StringComparison.Ordinal)) >= 0)
        {
            if (terminatorIndex > frameStart)
            {
                payloads.Add(text.Substring(frameStart, terminatorIndex - frameStart));
            }

            frameStart = terminatorIndex + FrameTerminator.Length;
            searchStart = frameStart;
        }

        _buffer.Remove(0, frameStart);

        overflowed = _buffer.Length > MaxBufferedChars;
        if (overflowed)
        {
            _buffer.Clear();
        }

        return payloads;
    }
}
