using Yamachu.iFacialMocap.Client;

namespace Yamachu.iFacialMocap.Client.Tests;

public class ArKitBlendShapesTests
{
    [Fact]
    public void ToStructured_MapsKnownKeysToNamedProperties()
    {
        var frame = FacialMocapParser.Parse("eyeBlink_L-80|eyeBlink_R-10|jawOpen-45|mouthSmile_L-60|tongueOut-5");

        var structured = frame.ToStructured();

        Assert.Equal(80, structured.EyeBlinkLeft);
        Assert.Equal(10, structured.EyeBlinkRight);
        Assert.Equal(45, structured.JawOpen);
        Assert.Equal(60, structured.MouthSmileLeft);
        Assert.Equal(5, structured.TongueOut);
    }

    [Fact]
    public void ToStructured_MissingKeys_DefaultToZero()
    {
        var frame = FacialMocapParser.Parse("jawOpen-45");

        var structured = frame.ToStructured();

        Assert.Equal(45, structured.JawOpen);
        Assert.Equal(0, structured.EyeBlinkLeft);
        Assert.Equal(0, structured.MouthPucker);
    }

    [Fact]
    public void ToStructured_UnknownBlendShapeKeys_AreIgnored()
    {
        // カスタムのブレンドシェイプ名(将来の互換性のため)は無視され、既知の項目のみに反映される
        var frame = FacialMocapParser.Parse("someCustomShape-99|jawOpen-45");

        var structured = frame.ToStructured();

        Assert.Equal(45, structured.JawOpen);
    }

    [Fact]
    public void ToStructured_AllArKitNamesFromSampleDocument_MapWithoutLoss()
    {
        // https://www.ifacialmocap.com/for-developer/japanese/ に掲載されているサンプル文字列
        const string payload = "mouthSmile_R-0|eyeLookOut_L-0|mouthUpperUp_L-11|eyeWide_R-0|mouthClose-8|" +
            "mouthPucker-4|mouthRollLower-9|eyeBlink_R-7|eyeLookDown_L-1|cheekSquint_R-11|eyeBlink_L-7|" +
            "tongueOut-0|jawRight-0|eyeLookIn_R-9|cheekSquint_L-11|mouthDimple_L-10|mouthPress_L-4|" +
            "eyeSquint_L-11|mouthRight-0|mouthShrugLower-0|eyeLookUp_R-0|eyeLookOut_R-0|mouthPress_R-5|" +
            "cheekPuff-2|jawForward-1|mouthLowerDown_L-9|mouthFrown_L-6|mouthShrugUpper-26|browOuterUp_L-4|" +
            "browInnerUp-20|mouthDimple_R-10|browDown_R-0|mouthUpperUp_R-10|mouthRollUpper-8|mouthFunnel-12|" +
            "mouthStretch_R-21|mouthFrown_R-13|eyeLookDown_R-17|jawOpen-12|jawLeft-0|browDown_L-0|" +
            "mouthSmile_L-0|noseSneer_R-18|mouthLowerDown_R-8|noseSneer_L-21|eyeWide_L-0|mouthStretch_L-21|" +
            "browOuterUp_R-4|eyeLookIn_L-4|eyeSquint_R-11|eyeLookUp_L-0|mouthLeft-0|";

        var frame = FacialMocapParser.Parse(payload);
        var structured = frame.ToStructured();

        Assert.Equal(11, structured.MouthUpperUpLeft);
        Assert.Equal(26, structured.MouthShrugUpper);
        Assert.Equal(20, structured.BrowInnerUp);
        Assert.Equal(18, structured.NoseSneerRight);
        Assert.Equal(12, structured.JawOpen);
        Assert.Equal(0, structured.MouthLeft);
    }
}
