using DialogueDown.Script.Ast;

namespace DialogueDown.Tests.Script.Ast;

public sealed class SpeechStyleExtensionsTests
{
    [Fact]
    public void Delimiter_UnknownStyle_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ((SpeechStyle)99).Delimiter());

    [Theory]
    [InlineData(SpeechStyle.Italic, "*")]
    [InlineData(SpeechStyle.Bold, "**")]
    [InlineData(SpeechStyle.Strikethrough, "~~")]
    internal void Delimiter_EachStyle_IsItsStandardDelimiter(SpeechStyle style, string delimiter) =>
        Assert.Equal(delimiter, style.Delimiter());
}
