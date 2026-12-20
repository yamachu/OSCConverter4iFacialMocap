using System.Text;
using Yamachu.iFacialMocap.Client;

namespace Yamachu.iFacialMocap.Client.Tests;

public class TcpFrameDecoderTests
{
    [Fact]
    public void Append_TerminatorSplitAcrossChunks_ReturnsFrameOnceComplete()
    {
        var decoder = new TcpFrameDecoder();
        var bytes = Encoding.UTF8.GetBytes("jawOpen-10|___iFacialMocapjawOpen-20|___iFacial");

        var first = decoder.Append(bytes, 0, 20, out _);
        var second = decoder.Append(bytes, 20, bytes.Length - 20, out _);
        var third = decoder.Append(Encoding.UTF8.GetBytes("Mocap"), 0, 5, out _);

        Assert.Empty(first);
        Assert.Equal(new[] { "jawOpen-10|" }, second);
        Assert.Equal(new[] { "jawOpen-20|" }, third);
    }

    [Fact]
    public void Append_MultiByteCharSplitAcrossChunks_DecodesCorrectly()
    {
        var decoder = new TcpFrameDecoder();
        var bytes = Encoding.UTF8.GetBytes("あ___iFacialMocap");

        decoder.Append(bytes, 0, 1, out _);
        var payloads = decoder.Append(bytes, 1, bytes.Length - 1, out _);

        Assert.Equal(new[] { "あ" }, payloads);
    }

    [Fact]
    public void Append_ConsecutiveTerminators_SkipsEmptyPayloads()
    {
        var decoder = new TcpFrameDecoder();
        var bytes = Encoding.UTF8.GetBytes("___iFacialMocap___iFacialMocapa___iFacialMocap");

        var payloads = decoder.Append(bytes, 0, bytes.Length, out _);

        Assert.Equal(new[] { "a" }, payloads);
    }

    [Fact]
    public void Append_NoTerminatorBeyondLimit_DiscardsBufferAndRecovers()
    {
        var decoder = new TcpFrameDecoder();
        var garbage = Encoding.ASCII.GetBytes(new string('x', TcpFrameDecoder.MaxBufferedChars + 1));

        var payloads = decoder.Append(garbage, 0, garbage.Length, out var overflowed);
        var next = Encoding.UTF8.GetBytes("ok___iFacialMocap");
        var recovered = decoder.Append(next, 0, next.Length, out var overflowedAgain);

        Assert.Empty(payloads);
        Assert.True(overflowed);
        Assert.False(overflowedAgain);
        Assert.Equal(new[] { "ok" }, recovered);
    }
}
