using DialogueDown.Diagnostics;
using DialogueDown.Script.Ast;
using DialogueDown.Script.Transpiler.Builders;
using DialogueDown.Tests.Support;
using static DialogueDown.Tests.Support.DiagnosticsAssert;
using static DialogueDown.Tests.Support.DialogueAstAssert;
using MarkdownInline = DialogueDown.Markdown.MarkdownInline;
using Md = DialogueDown.Tests.Support.MarkdownAstFactory;
using MdEmphasisKind = DialogueDown.Markdown.EmphasisKind;

namespace DialogueDown.Tests.Script.Transpiler.Builders;

public sealed class InlineBuilderTests
{
    private static readonly InlineBuilder _builder = TranspilerBuilderFactory.InlineBuilder();

    [Fact]
    public void Build_Text_IsTokenizedIntoTextAndTagFragments()
    {
        var speech = Build([Md.Text("mood #happy")]);

        Assert.Collection(
            speech,
            fragment => AssertText(fragment, "mood "),
            fragment => AssertCustomTag(fragment, "happy"));
    }

    [Fact]
    public void Build_AnEntity_BecomesOneTextOverTheWholeEntity()
    {
        // Alice: a&#32;b, where the entity &#32; is five characters from offset 8.
        var entity = Md.Span(8, 5);

        var speech = Build([Md.Entity(" ", entity)]);

        Assert.Equal(entity, AssertText(Assert.Single(speech), " ").Span);
    }

    [Fact]
    public void Build_Emphasis_BecomesStyledText_RecursingItsChildren()
    {
        var speech = Build([Md.Emphasis(MdEmphasisKind.Bold, Md.Text("very"))]);

        var styled = AssertStyledText(Assert.Single(speech), SpeechStyle.Bold);
        AssertText(Assert.Single(styled.Children), "very");
    }

    [Fact]
    public void Build_Emphasis_KeepsTheSpanOfItsDelimiters()
    {
        // I **very** do: the emphasis spans from the first * to the last
        var span = Md.Span(2, 8);

        var speech = Build([Md.Emphasis(MdEmphasisKind.Bold, Md.Text("very")) with { Span = span }]);

        Assert.Equal(span, AssertStyledText(Assert.Single(speech), SpeechStyle.Bold).Span);
    }

    [Fact]
    public void Build_Image_BecomesImage_RecursingItsAlt()
    {
        var speech = Build([Md.Image("cat.png", Md.Text("a cat"))]);

        var image = AssertImage(Assert.Single(speech), "cat.png");
        AssertText(Assert.Single(image.Alt), "a cat");
    }

    [Fact]
    public void Build_Link_BecomesLink_RecursingItsLabel()
    {
        var speech = Build([Md.Link("#scene", Md.Text("go there"))]);

        var link = AssertLink(Assert.Single(speech), "#scene");
        AssertText(Assert.Single(link.Label), "go there");
    }

    [Fact]
    public void Build_Link_KeepsItsLabelSpan()
    {
        // [ go ](#scene): the label's text starts at 2
        var labelSpan = Md.Span(2, 2);

        var speech = Build([Md.Link("#scene", Md.Text("go")) with { LabelSpan = labelSpan }]);

        Assert.Equal(labelSpan, AssertLink(Assert.Single(speech), "#scene").LabelSpan);
    }

    [Fact]
    public void Build_CodeSpan_BecomesAGameCall()
    {
        var speech = Build([Md.CodeSpan("\"Alice.Mood\"")]);

        AssertQuery(Assert.Single(speech), "Alice.Mood");
    }

    [Fact]
    public void Build_CodeSpanThatIsACondition_BecomesACondition()
    {
        var speech = Build([Md.CodeSpan("\"Rainy\"?")]);

        AssertCondition(Assert.Single(speech), "Rainy");
    }

    [Fact]
    public void Build_CodeSpanThatIsNotAGameCall_ReportsAndKeepsAsText()
    {
        var speech = Build([Md.CodeSpan("just words")], out var diagnostics);

        AssertText(Assert.Single(speech), "just words");
        AssertReported(diagnostics.Diagnostics, DiagnosticCatalog.NotAGameCall);
    }

    [Fact]
    public void Build_SoftBreak_BecomesALineBreakFragment()
    {
        var speech = Build([Md.LineBreak(hard: false)]);

        AssertLineBreak(Assert.Single(speech));
    }

    [Fact]
    public void Build_ArrowBeforeAndAfterText_BecomesAJumpIndicator()
    {
        var speech = Build([Md.Text("go => there")]);

        Assert.Collection(
            speech,
            fragment => AssertText(fragment, "go "),
            fragment => AssertJumpIndicator(fragment),
            fragment => AssertText(fragment, " there"));
    }

    [Fact]
    public void Build_LabelTagIsKept_ButJumpStaysText()
    {
        // A label admits text, styling, tags, and code spans, but not jumps: '=>' stays literal.
        var speech = Build([Md.Link("#x", Md.Text("go => #here"))]);

        var link = AssertLink(Assert.Single(speech), "#x");
        Assert.Collection(
            link.Label,
            fragment => AssertText(fragment, "go => "),
            fragment => AssertCustomTag(fragment, "here"));
    }

    [Fact]
    public void Build_QueryInALinkLabel_BecomesAQuery()
    {
        var speech = Build([Md.Link("#inn", Md.Text("the "), Md.CodeSpan("\"PlaceName\""))]);

        var link = AssertLink(Assert.Single(speech), "#inn");
        Assert.Collection(
            link.Label,
            fragment => AssertText(fragment, "the "),
            fragment => AssertQuery(fragment, "PlaceName"));
    }

    [Fact]
    public void Build_QueryInAnImagesAltText_BecomesAQuery()
    {
        var speech = Build([Md.Image("a.png", Md.CodeSpan("\"CompanionName\""))]);

        var image = AssertImage(Assert.Single(speech), "a.png");
        AssertQuery(Assert.Single(image.Alt), "CompanionName");
    }

    [Fact]
    public void Build_CommandInALinkLabel_BecomesACommand()
    {
        var speech = Build([Md.Link("#inn", Md.CodeSpan("Wave()"))]);

        var link = AssertLink(Assert.Single(speech), "#inn");
        AssertCustomCommand(Assert.Single(link.Label), "Wave");
    }

    [Fact]
    public void Build_ConditionInALinkLabel_BecomesACondition()
    {
        var speech = Build([Md.Link("#inn", Md.CodeSpan("\"Met\"?"))]);

        var link = AssertLink(Assert.Single(speech), "#inn");
        AssertCondition(Assert.Single(link.Label), "Met");
    }

    [Fact]
    public void Build_CodeSpanInALabelThatIsNotAGameCall_ReportsOnceAndKeepsAsText()
    {
        var speech = Build([Md.Link("#inn", Md.CodeSpan("config.toml"))], out var diagnostics);

        var link = AssertLink(Assert.Single(speech), "#inn");
        AssertText(Assert.Single(link.Label), "config.toml");
        AssertReported(diagnostics.Diagnostics, DiagnosticCatalog.NotAGameCall);
    }

    [Fact]
    public void Build_NestedImageInLabel_IsRestoredToLiteralText()
    {
        var speech = Build([Md.Link("#x", Md.Image("img.png", Md.Text("alt")))]);

        var link = AssertLink(Assert.Single(speech), "#x");
        AssertText(Assert.Single(link.Label), "![alt](img.png)");
    }

    [Fact]
    public void Build_QueryInALinkedImagesAltText_IsRestoredWithTheImage()
    {
        var speech = Build([Md.Link("#x", Md.Image("img.png", Md.CodeSpan("\"Name\"")))]);

        var link = AssertLink(Assert.Single(speech), "#x");
        AssertText(Assert.Single(link.Label), "![`\"Name\"`](img.png)");
    }

    [Fact]
    public void Build_StyledLabel_IsKept()
    {
        // Styling is admitted inside a label.
        var speech = Build(
            [Md.Link("#x", Md.Emphasis(MdEmphasisKind.Bold, Md.Text("loud")))]);

        var link = AssertLink(Assert.Single(speech), "#x");
        var styled = AssertStyledText(Assert.Single(link.Label), SpeechStyle.Bold);
        AssertText(Assert.Single(styled.Children), "loud");
    }

    [Fact]
    public void Build_AllStyles_MapToTheirDialogueStyle()
    {
        Assert.Equal(SpeechStyle.Italic, StyleOf(MdEmphasisKind.Italic));
        Assert.Equal(SpeechStyle.Bold, StyleOf(MdEmphasisKind.Bold));
        Assert.Equal(SpeechStyle.Strikethrough, StyleOf(MdEmphasisKind.Strikethrough));
    }

    [Fact]
    public void Build_AnchorsFragmentSpansAtTheInlineSource()
    {
        var text = Md.Text("hi", Md.Span(4, 2));

        var speech = Build([text]);

        Assert.Equal(4, AssertText(Assert.Single(speech), "hi").Span.Start);
    }

    [Fact]
    public void Build_TextFromAnEscapedLiteral_AnchorsAtTheContentSpan()
    {
        // Source "\* b": Markdig yields content "* b" with a raw span [2,6) that counts
        // the backslash, and a ContentSpan [3,6) that starts past it. The built text must
        // anchor at the content, not the raw span.
        var text = Md.TextEscaped("* b", Md.Span(2, 4));

        var speech = Build([text]);

        Assert.Equal(3, AssertText(Assert.Single(speech), "* b").Span.Start);
    }

    [Fact]
    public void Build_TextWithAnEscapedFirstCharacter_KeepsItsSigilAsText()
    {
        // Source "\#happy": the text is "#happy" with the escape recorded, so the tag is
        // read as plain text rather than metadata.
        var text = Md.TextEscaped("#happy", Md.Span(0, 7));

        var speech = Build([text]);

        var fragment = AssertSingleText(speech, "#happy");
        Assert.Equal(1, fragment.Span.Start);
    }

    [Fact]
    public void Build_UnknownEmphasisKind_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Build([Md.Emphasis((MdEmphasisKind)99, Md.Text("x"))]));

    [Fact]
    public void Build_UnhandledInlineKind_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Build([new UnknownMarkdownInline(SourceSpanFactory.Span())]));

    private static SpeechStyle StyleOf(MdEmphasisKind kind) =>
        AssertStyledText(Assert.Single(Build([Md.Emphasis(kind, Md.Text("x"))]))).Style;

    private static IReadOnlyList<InlineFragment> Build(IReadOnlyList<MarkdownInline> inlines) =>
        _builder.Build(inlines, new DiagnosticBag());

    private static IReadOnlyList<InlineFragment> Build(
        IReadOnlyList<MarkdownInline> inlines, out DiagnosticBag diagnostics)
    {
        diagnostics = new DiagnosticBag();
        return _builder.Build(inlines, diagnostics);
    }
}
