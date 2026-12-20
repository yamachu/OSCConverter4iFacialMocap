namespace Yamachu.iFacialMocap.Client;

/// <summary>
/// ライブラリからのログ出力先を利用側で差し替えるための最小インターフェース。
/// Unity など Console が使えない環境でも利用できるよう、依存を BCL のみに留めている。
/// </summary>
public interface IFacialMocapLogger
{
    void Info(string message);

    void Error(string message);
}

/// <summary>
/// ロガー未指定時に使う何もしない実装。
/// </summary>
internal sealed class NullFacialMocapLogger : IFacialMocapLogger
{
    public static readonly NullFacialMocapLogger Instance = new();

    private NullFacialMocapLogger()
    {
    }

    public void Info(string message)
    {
    }

    public void Error(string message)
    {
    }
}
