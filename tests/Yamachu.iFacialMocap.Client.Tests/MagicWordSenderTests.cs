using System.Net;
using System.Net.Sockets;
using Yamachu.iFacialMocap.Client;

namespace Yamachu.iFacialMocap.Client.Tests;

public class MagicWordSenderTests
{
    [Fact]
    public void ApplyDataVersion_V1_ReturnsMagicWordUnchanged()
    {
        var result = MagicWordSender.ApplyDataVersion("iFacialMocap_XXX", FacialMocapDataVersion.V1);

        Assert.Equal("iFacialMocap_XXX", result);
    }

    [Fact]
    public void ApplyDataVersion_V2_AppendsSendDataVersionSuffix()
    {
        var result = MagicWordSender.ApplyDataVersion("iFacialMocap_XXX", FacialMocapDataVersion.V2);

        Assert.Equal("iFacialMocap_XXX|sendDataVersion=v2", result);
    }

    [Fact]
    public void Send_DisposedClient_ReturnsFalseWhenNoTargetAcceptsSend()
    {
        var client = new UdpClient();
        client.Dispose();

        var logger = new TestLogger();
        var sent = MagicWordSender.Send(client, "iFacialMocap_test", IPAddress.Loopback, "[test]", logger);

        Assert.False(sent);
        Assert.Contains(logger.Errors, message => message.Contains("送信に失敗しました", StringComparison.Ordinal));
    }

    private sealed class TestLogger : IFacialMocapLogger
    {
        public List<string> Errors { get; } = [];

        public void Info(string message)
        {
        }

        public void Error(string message) => Errors.Add(message);
    }
}
