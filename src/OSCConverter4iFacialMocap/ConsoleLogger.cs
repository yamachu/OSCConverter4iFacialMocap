using Yamachu.iFacialMocap.Client;

namespace OSCConverter4iFacialMocap;

/// <summary>
/// <see cref="IFacialMocapLogger"/> のConsole実装。ライブラリからのログをこれまでどおり標準出力/標準エラーへ出す。
/// </summary>
public sealed class ConsoleLogger : IFacialMocapLogger
{
    public void Info(string message) => Console.WriteLine(message);

    public void Error(string message) => Console.Error.WriteLine(message);
}
