using DialogueDown.Markdown;
using static DialogueDown.Tests.Support.MarkdownAstAssert;
using Ast = DialogueDown.Tests.Support.MarkdownAstFactory;

namespace DialogueDown.Tests.Markdown;

public sealed class LinkInlineTests
{
    [Fact]
    public void Constructor_ExposesTargetLabelAndSpans_AndIsInline()
    {
        var span = Ast.Span(0, 27);
        var labelSpan = Ast.Span(1, 11);
        var label = new MarkdownInline[] { Ast.Text("Play tennis") };

        var inline = new LinkInline("#play-tennis", label, span, labelSpan);

        Assert.Equal("#play-tennis", inline.Target);
        Assert.Equal(label, inline.Label);
        Assert.Equal(span, inline.Span);
        Assert.Equal(labelSpan, inline.LabelSpan);
        Assert.IsAssignableFrom<MarkdownInline>(inline);
    }

    [Fact]
    public void Label_CarriesInlineStructure() =>
        AssertSingleText(Ast.Link("#x", Ast.Text("here")).Label, "here");
}
