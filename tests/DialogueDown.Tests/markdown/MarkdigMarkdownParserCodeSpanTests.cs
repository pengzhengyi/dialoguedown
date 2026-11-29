using DialogueDown.Markdown;
using DialogueDown.Tests.Support;

namespace DialogueDown.Tests.Markdown;

public sealed class MarkdigMarkdownParserCodeSpanTests : MarkdigMarkdownParserTestBase
{
    [Fact]
    public void Parse_CodeSpan_ProducesCodeSpanInlineWithRawContent()
    {
        var code = ParseSingleInline<CodeSpanInline>("`\"Alice.FavoriteColor\"`");

        Assert.Equal("\"Alice.FavoriteColor\"", code.Content);
    }

    [Fact]
    public void Parse_CodeSpanWithMarkers_KeepsRawContent()
    {
        // Anything inside a code span is verbatim, including would-be styling markers.
        var code = ParseSingleInline<CodeSpanInline>("`it *stays* raw`");

        Assert.Equal("it *stays* raw", code.Content);
    }

    [Fact]
    public void Parse_WhitespaceOnlyCodeSpan_IsAccepted()
    {
        // Syntactically valid; an empty/whitespace command is rejected later, not here.
        var code = ParseSingleInline<CodeSpanInline>("` `");

        Assert.Equal(" ", code.Content);
    }
}
