using DialogueDown.Markdown;
using DialogueDown.Tests.Support;
using static DialogueDown.Tests.Support.MarkdownAstAssert;

namespace DialogueDown.Tests.Markdown;

public sealed class MarkdigMarkdownParserEmphasisTests : MarkdigMarkdownParserTestBase
{
    [Theory]
    [InlineData("*word*")]
    [InlineData("_word_")]
    public void Parse_SingleDelimiter_ProducesItalic(string source)
    {
        var emphasis = ParseSingleInline<EmphasisInline>(source);

        Assert.Equal(EmphasisKind.Italic, emphasis.Kind);
        AssertSingleText(emphasis.Children, "word");
    }

    [Theory]
    [InlineData("**word**")]
    [InlineData("__word__")]
    public void Parse_DoubleDelimiter_ProducesBold(string source)
    {
        var emphasis = ParseSingleInline<EmphasisInline>(source);

        Assert.Equal(EmphasisKind.Bold, emphasis.Kind);
        AssertSingleText(emphasis.Children, "word");
    }

    [Fact]
    public void Parse_DoubleTilde_ProducesStrikethrough()
    {
        var emphasis = ParseSingleInline<EmphasisInline>("~~word~~");

        Assert.Equal(EmphasisKind.Strikethrough, emphasis.Kind);
        AssertSingleText(emphasis.Children, "word");
    }

    [Fact]
    public void Parse_TripleTildeAtLineStart_IsCodeFenceNotStrikethrough()
    {
        // `~~~` opens a tilde-fenced code block (like ```), not strikethrough. The
        // default policy drops code blocks, so the document ends up empty.
        var document = Parse("~~~word~~~");

        Assert.Empty(document.Blocks);
    }

    [Fact]
    public void Parse_BoldItalic_NestsEmphasis()
    {
        // ***x*** is italic wrapping bold in Markdig, so nesting covers bold-italic.
        var outer = ParseSingleInline<EmphasisInline>("***word***");

        Assert.Equal(EmphasisKind.Italic, outer.Kind);
        var inner = AssertSingleInline<EmphasisInline>(outer.Children);
        Assert.Equal(EmphasisKind.Bold, inner.Kind);
        AssertSingleText(inner.Children, "word");
    }

    [Theory]
    [InlineData("*word*")]
    [InlineData("_word_")]
    [InlineData("**word**")]
    [InlineData("__word__")]
    [InlineData("~~word~~")]
    public void Parse_Emphasis_SpanCoversItsDelimiters(string source)
    {
        var emphasis = ParseSingleInline<EmphasisInline>(source);

        Assert.Equal(source, SourceText.At(source, emphasis.Span));
    }

    [Fact]
    public void Parse_BoldItalic_EachLayerSpansItsOwnDelimiters()
    {
        const string Source = "***word***";

        var outer = ParseSingleInline<EmphasisInline>(Source);

        var inner = AssertSingleInline<EmphasisInline>(outer.Children);
        Assert.Equal("***word***", SourceText.At(Source, outer.Span)); // italic: the outermost *
        Assert.Equal("**word**", SourceText.At(Source, inner.Span)); // bold: the two inside it
    }

    [Fact]
    public void Parse_CodeSpanInsideBold_StaysParsed()
    {
        // A query (code span) inside bold keeps its structure, not frozen as text.
        var bold = ParseSingleInline<EmphasisInline>("**Hello `\"X.Name\"`!**");

        Assert.Equal(EmphasisKind.Bold, bold.Kind);
        Assert.Collection(
            bold.Children,
            inline => AssertText(inline, "Hello "),
            inline => Assert.Equal("\"X.Name\"", Assert.IsType<CodeSpanInline>(inline).Content),
            inline => AssertText(inline, "!"));
    }

    [Fact]
    public void Parse_LinkInsideEmphasis_StaysParsed()
    {
        // A jump (link) inside emphasis keeps its target and label.
        var emphasis = ParseSingleInline<EmphasisInline>("*go [here](#x)*");

        Assert.Collection(
            emphasis.Children,
            inline => AssertText(inline, "go "),
            inline =>
            {
                var link = Assert.IsType<LinkInline>(inline);
                Assert.Equal("#x", link.Target);
                AssertSingleText(link.Label, "here");
            });
    }

    [Fact]
    public void Parse_EmphasisAmongText_KeepsSurroundingText()
    {
        var document = Parse("I *really* mean it");

        var paragraph = AssertSingleBlock<Paragraph>(document);
        Assert.Collection(
            paragraph.Inlines,
            inline => AssertText(inline, "I "),
            inline =>
            {
                var emphasis = Assert.IsType<EmphasisInline>(inline);
                Assert.Equal(EmphasisKind.Italic, emphasis.Kind);
                AssertSingleText(emphasis.Children, "really");
            },
            inline => AssertText(inline, " mean it"));
    }

    [Theory]
    [InlineData(@"\*not styled\*", "*not styled*")]
    [InlineData("keep_the_underscores", "keep_the_underscores")]
    [InlineData("a ~single~ tilde", "a ~single~ tilde")]
    [InlineData("~~open only~", "~~open only~")]
    [InlineData("~close only~~", "~close only~~")]
    public void Parse_NonEmphasis_StaysLiteralText(string source, string expected)
    {
        // Escaped asterisks and intraword underscores never form emphasis.
        var document = Parse(source);

        var paragraph = AssertSingleBlock<Paragraph>(document);
        AssertAllText(paragraph.Inlines, expected);
    }
}
