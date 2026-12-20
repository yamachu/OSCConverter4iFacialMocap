using System.Collections.Generic;

namespace Yamachu.iFacialMocap.Client;

/// <summary>
/// ARKitの<c>ARFaceAnchor.BlendShapeLocation</c>に対応する形へ構造化したブレンドシェイプ値(0〜100)。
/// iFacialMocapはARKitベースのため、ブレンドシェイプ名はARKitの名称に準拠する
/// (例: iFacialMocapの "eyeBlink_L" は ARKit の "eyeBlinkLeft" に対応)。
/// <see cref="FacialMocapFrame.BlendShapes"/> に該当キーが無かった項目は既定値の0になる。
/// </summary>
public readonly struct ArKitBlendShapes
{
    public int BrowDownLeft { get; init; }
    public int BrowDownRight { get; init; }
    public int BrowInnerUp { get; init; }
    public int BrowOuterUpLeft { get; init; }
    public int BrowOuterUpRight { get; init; }

    public int CheekPuff { get; init; }
    public int CheekSquintLeft { get; init; }
    public int CheekSquintRight { get; init; }

    public int EyeBlinkLeft { get; init; }
    public int EyeBlinkRight { get; init; }
    public int EyeLookDownLeft { get; init; }
    public int EyeLookDownRight { get; init; }
    public int EyeLookInLeft { get; init; }
    public int EyeLookInRight { get; init; }
    public int EyeLookOutLeft { get; init; }
    public int EyeLookOutRight { get; init; }
    public int EyeLookUpLeft { get; init; }
    public int EyeLookUpRight { get; init; }
    public int EyeSquintLeft { get; init; }
    public int EyeSquintRight { get; init; }
    public int EyeWideLeft { get; init; }
    public int EyeWideRight { get; init; }

    public int JawForward { get; init; }
    public int JawLeft { get; init; }
    public int JawOpen { get; init; }
    public int JawRight { get; init; }

    public int MouthClose { get; init; }
    public int MouthDimpleLeft { get; init; }
    public int MouthDimpleRight { get; init; }
    public int MouthFrownLeft { get; init; }
    public int MouthFrownRight { get; init; }
    public int MouthFunnel { get; init; }
    public int MouthLeft { get; init; }
    public int MouthLowerDownLeft { get; init; }
    public int MouthLowerDownRight { get; init; }
    public int MouthPressLeft { get; init; }
    public int MouthPressRight { get; init; }
    public int MouthPucker { get; init; }
    public int MouthRight { get; init; }
    public int MouthRollLower { get; init; }
    public int MouthRollUpper { get; init; }
    public int MouthShrugLower { get; init; }
    public int MouthShrugUpper { get; init; }
    public int MouthSmileLeft { get; init; }
    public int MouthSmileRight { get; init; }
    public int MouthStretchLeft { get; init; }
    public int MouthStretchRight { get; init; }
    public int MouthUpperUpLeft { get; init; }
    public int MouthUpperUpRight { get; init; }

    public int NoseSneerLeft { get; init; }
    public int NoseSneerRight { get; init; }

    public int TongueOut { get; init; }

    /// <summary>
    /// iFacialMocapのブレンドシェイプ名(例: "eyeBlink_L")をキーとするディクショナリから、
    /// ARKit名のプロパティへ値を詰め替える。
    /// </summary>
    public static ArKitBlendShapes FromDictionary(IReadOnlyDictionary<string, int> blendShapes)
    {
        int Get(string key) => blendShapes.TryGetValue(key, out var value) ? value : 0;

        return new ArKitBlendShapes
        {
            BrowDownLeft = Get("browDown_L"),
            BrowDownRight = Get("browDown_R"),
            BrowInnerUp = Get("browInnerUp"),
            BrowOuterUpLeft = Get("browOuterUp_L"),
            BrowOuterUpRight = Get("browOuterUp_R"),

            CheekPuff = Get("cheekPuff"),
            CheekSquintLeft = Get("cheekSquint_L"),
            CheekSquintRight = Get("cheekSquint_R"),

            EyeBlinkLeft = Get("eyeBlink_L"),
            EyeBlinkRight = Get("eyeBlink_R"),
            EyeLookDownLeft = Get("eyeLookDown_L"),
            EyeLookDownRight = Get("eyeLookDown_R"),
            EyeLookInLeft = Get("eyeLookIn_L"),
            EyeLookInRight = Get("eyeLookIn_R"),
            EyeLookOutLeft = Get("eyeLookOut_L"),
            EyeLookOutRight = Get("eyeLookOut_R"),
            EyeLookUpLeft = Get("eyeLookUp_L"),
            EyeLookUpRight = Get("eyeLookUp_R"),
            EyeSquintLeft = Get("eyeSquint_L"),
            EyeSquintRight = Get("eyeSquint_R"),
            EyeWideLeft = Get("eyeWide_L"),
            EyeWideRight = Get("eyeWide_R"),

            JawForward = Get("jawForward"),
            JawLeft = Get("jawLeft"),
            JawOpen = Get("jawOpen"),
            JawRight = Get("jawRight"),

            MouthClose = Get("mouthClose"),
            MouthDimpleLeft = Get("mouthDimple_L"),
            MouthDimpleRight = Get("mouthDimple_R"),
            MouthFrownLeft = Get("mouthFrown_L"),
            MouthFrownRight = Get("mouthFrown_R"),
            MouthFunnel = Get("mouthFunnel"),
            MouthLeft = Get("mouthLeft"),
            MouthLowerDownLeft = Get("mouthLowerDown_L"),
            MouthLowerDownRight = Get("mouthLowerDown_R"),
            MouthPressLeft = Get("mouthPress_L"),
            MouthPressRight = Get("mouthPress_R"),
            MouthPucker = Get("mouthPucker"),
            MouthRight = Get("mouthRight"),
            MouthRollLower = Get("mouthRollLower"),
            MouthRollUpper = Get("mouthRollUpper"),
            MouthShrugLower = Get("mouthShrugLower"),
            MouthShrugUpper = Get("mouthShrugUpper"),
            MouthSmileLeft = Get("mouthSmile_L"),
            MouthSmileRight = Get("mouthSmile_R"),
            MouthStretchLeft = Get("mouthStretch_L"),
            MouthStretchRight = Get("mouthStretch_R"),
            MouthUpperUpLeft = Get("mouthUpperUp_L"),
            MouthUpperUpRight = Get("mouthUpperUp_R"),

            NoseSneerLeft = Get("noseSneer_L"),
            NoseSneerRight = Get("noseSneer_R"),

            TongueOut = Get("tongueOut"),
        };
    }
}

/// <summary>
/// <see cref="FacialMocapFrame"/> をARKit準拠の型付きブレンドシェイプへ変換する拡張。
/// </summary>
public static class FacialMocapFrameExtensions
{
    /// <summary>
    /// <see cref="FacialMocapFrame.BlendShapes"/> の生ディクショナリを、
    /// ARKitのBlendShapeLocation名に対応するプロパティを持つ <see cref="ArKitBlendShapes"/> に変換する。
    /// 呼び出しの都度ディクショナリから変換するため、必要な場合にのみ呼び出すこと。
    /// </summary>
    public static ArKitBlendShapes ToStructured(this FacialMocapFrame frame)
    {
        return ArKitBlendShapes.FromDictionary(frame.BlendShapes);
    }
}
