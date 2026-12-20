using Yamachu.iFacialMocap.Client;

namespace Yamachu.iFacialMocap.Client.Tests;

public class FacialMocapParserTests
{
    [Fact]
    public void Parse_EmptyPayload_ReturnsEmptyFrame()
    {
        var frame = FacialMocapParser.Parse(string.Empty);

        Assert.Empty(frame.BlendShapes);
        Assert.Null(frame.Head);
    }

    [Fact]
    public void Parse_V1BlendShape_HyphenSeparator_ParsesValue()
    {
        var frame = FacialMocapParser.Parse("browDown_L-42");

        Assert.Equal(42, frame.BlendShapes["browDown_L"]);
    }

    [Fact]
    public void Parse_V2BlendShape_AmpersandSeparator_ParsesValue()
    {
        var frame = FacialMocapParser.Parse("browDown_L&42");

        Assert.Equal(42, frame.BlendShapes["browDown_L"]);
    }

    [Fact]
    public void Parse_V2BlendShape_NegativeValue_ParsesCorrectly()
    {
        // v2形式では値に負符号を含みうるため、"&"を区切り文字として優先する必要がある
        var frame = FacialMocapParser.Parse("mouthLeft-mouthRight&-15");

        Assert.Equal(-15, frame.BlendShapes["mouthLeft-mouthRight"]);
    }

    [Fact]
    public void Parse_NameContainingHyphen_SplitsAtLastHyphen()
    {
        // 名前自体にハイフンを含む場合、最後のハイフンを区切りとして使う(LastIndexOf分割の回帰防止)
        var frame = FacialMocapParser.Parse("mouthLeft-mouthRight-30");

        Assert.Equal(30, frame.BlendShapes["mouthLeft-mouthRight"]);
    }

    [Fact]
    public void Parse_HeadToken_ParsesRotationAndPosition()
    {
        var frame = FacialMocapParser.Parse("=head#1.5,-2.5,3.5,10.0,-20.0,30.0");

        Assert.NotNull(frame.Head);
        Assert.Equal(1.5f, frame.Head!.RotX);
        Assert.Equal(-2.5f, frame.Head.RotY);
        Assert.Equal(3.5f, frame.Head.RotZ);
        Assert.Equal(10.0f, frame.Head.PosX);
        Assert.Equal(-20.0f, frame.Head.PosY);
        Assert.Equal(30.0f, frame.Head.PosZ);
    }

    [Fact]
    public void Parse_HeadToken_TooFewElements_HeadRemainsNull()
    {
        var frame = FacialMocapParser.Parse("=head#1.0,2.0,3.0");

        Assert.Null(frame.Head);
    }

    [Fact]
    public void Parse_RightEyeToken_ParsesRotation()
    {
        var frame = FacialMocapParser.Parse("rightEye#6.0297494,2.4403017,0.25649446");

        Assert.NotNull(frame.RightEye);
        Assert.Equal(6.0297494f, frame.RightEye!.RotX);
        Assert.Equal(2.4403017f, frame.RightEye.RotY);
        Assert.Equal(0.25649446f, frame.RightEye.RotZ);
        Assert.Null(frame.LeftEye);
    }

    [Fact]
    public void Parse_LeftEyeToken_ParsesRotation()
    {
        var frame = FacialMocapParser.Parse("leftEye#6.034903,-1.6660284,-0.17520553");

        Assert.NotNull(frame.LeftEye);
        Assert.Equal(6.034903f, frame.LeftEye!.RotX);
        Assert.Equal(-1.6660284f, frame.LeftEye.RotY);
        Assert.Equal(-0.17520553f, frame.LeftEye.RotZ);
        Assert.Null(frame.RightEye);
    }

    [Fact]
    public void Parse_EyeToken_TooFewElements_EyeRemainsNull()
    {
        var frame = FacialMocapParser.Parse("rightEye#1.0,2.0");

        Assert.Null(frame.RightEye);
    }

    [Fact]
    public void Parse_MultipleTokens_AllAreProcessed()
    {
        var frame = FacialMocapParser.Parse("browDown_L-10|browDown_R-20|=head#1,2,3,4,5,6|rightEye#0,0,0|leftEye#0,0,0");

        Assert.Equal(10, frame.BlendShapes["browDown_L"]);
        Assert.Equal(20, frame.BlendShapes["browDown_R"]);
        Assert.NotNull(frame.Head);
        Assert.NotNull(frame.RightEye);
        Assert.NotNull(frame.LeftEye);
    }

    [Fact]
    public void Parse_InvalidTokenAmongValidTokens_ValidTokensStillParsed()
    {
        var frame = FacialMocapParser.Parse("browDown_L-10|malformedtoken|browDown_R-20");

        Assert.Equal(10, frame.BlendShapes["browDown_L"]);
        Assert.Equal(20, frame.BlendShapes["browDown_R"]);
    }
}
