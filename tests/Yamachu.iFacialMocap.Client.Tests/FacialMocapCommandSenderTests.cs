using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Yamachu.iFacialMocap.Client;

namespace Yamachu.iFacialMocap.Client.Tests;

public class FacialMocapCommandSenderTests
{
    [Fact]
    public async Task SendLookForward_WithExplicitIp_SendsExpectedPayloadToPort49983()
    {
        using var receiver = new UdpClient(new IPEndPoint(IPAddress.Loopback, MagicWordSender.InitPort));
        var receiveTask = receiver.ReceiveAsync();

        FacialMocapCommandSender.SendLookForward("127.0.0.1");

        var completed = await Task.WhenAny(receiveTask, Task.Delay(2000));
        Assert.Same(receiveTask, completed);

        var result = await receiveTask;
        var payload = System.Text.Encoding.UTF8.GetString(result.Buffer);
        Assert.Equal("iFacialMocap_lookForward", payload);
    }

    [Fact]
    public async Task TrySendLookForward_WithExplicitIp_ReturnsTrueWhenDatagramIsSent()
    {
        using var receiver = new UdpClient(new IPEndPoint(IPAddress.Loopback, MagicWordSender.InitPort));
        var receiveTask = receiver.ReceiveAsync();

        var sent = FacialMocapCommandSender.TrySendLookForward("127.0.0.1");

        Assert.True(sent);
        var completed = await Task.WhenAny(receiveTask, Task.Delay(2000));
        Assert.Same(receiveTask, completed);
        Assert.Equal("iFacialMocap_lookForward", System.Text.Encoding.UTF8.GetString((await receiveTask).Buffer));
    }

    [Theory]
    [InlineData("not-an-ip")]
    [InlineData("::1")]
    public void SendLookForward_InvalidIp_ThrowsArgumentException(string iphoneIp)
    {
        var ex = Assert.Throws<ArgumentException>(() => FacialMocapCommandSender.SendLookForward(iphoneIp));

        Assert.Equal("iphoneIp", ex.ParamName);
    }
}
