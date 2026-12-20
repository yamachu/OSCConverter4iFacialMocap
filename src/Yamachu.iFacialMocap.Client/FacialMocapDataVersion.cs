namespace Yamachu.iFacialMocap.Client;

/// <summary>
/// iFacialMocap(iOS側)から送られてくるブレンドシェイプ値のフォーマットバージョン。
/// 初期化コマンドに "|sendDataVersion=v2" を付与するかどうかで切り替わる。
/// v1は "名前-値"(値は0以上)、v2は "名前&amp;値"(Facemotion3dでは値が負数を取りうる)。
/// <see cref="FacialMocapParser"/> はどちらの区切り文字でも自動判別してパースできる。
/// </summary>
public enum FacialMocapDataVersion
{
    V1,
    V2,
}
