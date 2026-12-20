using System.Net.Sockets;
using System.Text;

namespace OSCConverter4iFacialMocap;

/// <summary>
/// OSC 1.0仕様に沿った最小限のメッセージエンコード + UDP送信。
/// </summary>
public sealed class OscSender : IDisposable
{
    private readonly UdpClient _client;

    public OscSender(string host, int port)
    {
        _client = new UdpClient();
        _client.Connect(host, port);
    }

    public void SendInt(string address, int value)
    {
        SendInternal(address, value);
    }

    public void SendFloat(string address, float value)
    {
        SendInternal(address, value);
    }

    public void SendFloat3(string address, float x, float y, float z)
    {
        SendInternal(address, x, y, z);
    }

    private void SendInternal(string address, params int[] values)
    {
        try
        {
            var data = BuildMessage(address, values);
            _client.Send(data, data.Length);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[OscSender] OSC送信に失敗しました ({address}): {ex.Message}");
        }
    }

    private void SendInternal(string address, params float[] values)
    {
        try
        {
            var data = BuildMessage(address, values);
            _client.Send(data, data.Length);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[OscSender] OSC送信に失敗しました ({address}): {ex.Message}");
        }
    }

    private static byte[] BuildMessage(string address, float[] values)
    {
        using var ms = new MemoryStream();

        WriteOscString(ms, address);

        var typeTag = "," + new string('f', values.Length);
        WriteOscString(ms, typeTag);

        foreach (var value in values)
        {
            WriteFloatBigEndian(ms, value);
        }

        return ms.ToArray();
    }

    private static byte[] BuildMessage(string address, int[] values)
    {
        using var ms = new MemoryStream();

        WriteOscString(ms, address);

        var typeTag = "," + new string('i', values.Length);
        WriteOscString(ms, typeTag);

        foreach (var value in values)
        {
            WriteIntBigEndian(ms, value);
        }

        return ms.ToArray();
    }

    /// <summary>
    /// OSC文字列: ASCIIバイト列 + 1つ以上のnull終端 + 全体を4バイト境界にパディング。
    /// </summary>
    private static void WriteOscString(Stream stream, string value)
    {
        var bytes = Encoding.ASCII.GetBytes(value);
        stream.Write(bytes, 0, bytes.Length);

        var padding = 4 - (bytes.Length % 4);
        if (padding == 0)
        {
            padding = 4;
        }

        for (var i = 0; i < padding; i++)
        {
            stream.WriteByte(0);
        }
    }

    private static void WriteFloatBigEndian(Stream stream, float value)
    {
        var bytes = BitConverter.GetBytes(value);
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(bytes);
        }

        stream.Write(bytes, 0, bytes.Length);
    }

    private static void WriteIntBigEndian(Stream stream, int value)
    {
        var bytes = BitConverter.GetBytes(value);
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(bytes);
        }

        stream.Write(bytes, 0, bytes.Length);
    }

    public void Dispose()
    {
        _client.Dispose();
    }
}
