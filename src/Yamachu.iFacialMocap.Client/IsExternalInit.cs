namespace System.Runtime.CompilerServices
{
    /// <summary>
    /// netstandard2.1 には `init` アクセサ(C# 9+)が必要とするこの型が含まれていないため、
    /// ライブラリ側でシムとして提供する。ランタイムには影響しないコンパイル専用の型。
    /// </summary>
    internal static class IsExternalInit
    {
    }
}
