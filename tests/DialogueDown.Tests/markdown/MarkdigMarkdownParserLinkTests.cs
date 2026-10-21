using DialogueDown.Common;
using DialogueDown.Markdown;
using DialogueDown.Tests.Support;
using static DialogueDown.Tests.Support.MarkdownAstAssert;
using static DialogueDown.Tests.Support.SpanAssert;

namespace DialogueDown.Tests.Markdown;

public sealed class MarkdigMarkdownParserLinkTests : MarkdigMarkdownParserTestBase
{
    [Fact]
    public void Parse_Link_ProducesLinkInlineWithTargetAndLabel()
    {
        var link = ParseSingleInline<LinkInline>("[Play tennis](#play-tennis)");

        Assert.Equal("#play-tennis", link.Target);
        AssertSingleText(link.Label, "Play tennis");
    }

    [Fact]
    public void Parse_LinkLabelWithEmphasis_PreservesStructure()
    {
        // A label is inline content, so its emphasis is kept as structure, not flattened.
        var link = ParseSingleInline<LinkInline>("[Play *tennis*](#x)");

        Assert.Equal("#x", link.Target);
        Assert.Collection(
            link.Label,
            inline => AssertText(inline, "Play "),
            inline =>
            {
                var emphasis = Assert.IsType<EmphasisInline>(inline);
                Assert.Equal(EmphasisKind.Italic, emphasis.Kind);
                AssertSingleText(emphasis.Children, "tennis");
            });
    }

    [Fact]
    public void Parse_LinkWithEmptyTarget_IsAccepted()
    {
        // Syntactically valid; an empty jump target is rejected later, not here.
        var link = ParseSingleInline<LinkInline>("[label]()");

        Assert.Empty(link.Target);
        AssertSingleText(link.Label, "label");
    }

    [Fact]
    public void Parse_LinkWithEmptyLabel_IsAccepted()
    {
        // An empty label is syntactically valid; whether a jump needs display text
        // is decided downstream, not here.
        var link = ParseSingleInline<LinkInline>("[](#x)");

        Assert.Equal("#x", link.Target);
        Assert.Empty(link.Label);
    }

    [Fact]
    public void Parse_LinkLabelWithCodeSpan_PreservesStructure()
    {
        // A code span inside a label is kept as a CodeSpanInline, not flattened to text.
        var link = ParseSingleInline<LinkInline>("[a `b` c](#x)");

        Assert.Equal("#x", link.Target);
        Assert.Collection(
            link.Label,
            inline => AssertText(inline, "a "),
            inline => Assert.Equal("b", Assert.IsType<CodeSpanInline>(inline).Content),
            inline => AssertText(inline, " c"));
    }

    [Theory]
    [InlineData("[Go](#m)", "Go")]
    [InlineData("[ Go ](#m)", "Go")]
    [InlineData(@"[\#1 pick](#m)", @"\#1 pick")]
    [InlineData("[Go [x]](#m)", "Go [x]")]
    [InlineData("[a `]` b](#m)", "a `]` b")]
    [InlineData("[Go](<#m> \"title\")", "Go")]
    [InlineData("[Go]( #m )", "Go")]
    [InlineData("[Go]()", "Go")]
    public void Parse_Link_LabelSpanCoversTheLabelBetweenItsBrackets(string source, string label)
    {
        var link = ParseSingleInline<LinkInline>(source);

        Assert.Equal(label, SourceAt(source, Assert.NotNull(link.LabelSpan)));
    }

    [Fact]
    public void Parse_LinkWithEmptyLabel_LabelSpanIsEmptyRightAfterTheOpeningBracket()
    {
        var link = ParseSingleInline<LinkInline>("[](#m)");

        Assert.Equal(SourceSpan.EmptyAt(1), link.LabelSpan);
    }

    [Theory]
    [InlineData("[Go][ref]\n\n[ref]: #m")]
    [InlineData("[Go][]\n\n[Go]: #m")]
    [InlineData("[Go]\n\n[Go]: #m")]
    [InlineData("[ref]: #m\n\n[Go][ref]")]
    public void Parse_ReferenceLink_HasNoLabelSpan(string source)
    {
        var link = ParseSingleInline<LinkInline>(source);

        Assert.Null(link.LabelSpan);
    }
}
