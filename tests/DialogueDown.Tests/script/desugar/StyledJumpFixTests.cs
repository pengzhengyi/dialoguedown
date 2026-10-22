using DialogueDown.Script.Ast;
using DialogueDown.Script.Desugar;
using DialogueDown.Tests.Support;
using static DialogueDown.Tests.Support.DiagnosticsAssert;
using static DialogueDown.Tests.Support.DialogueAstAssert;

namespace DialogueDown.Tests.Script.Desugar;

public sealed class StyledJumpFixTests
{
    [Theory]
    [InlineData("Alice: **=> [Go](#m)**", "Alice: => [**Go**](#m)")]
    [InlineData("Alice: *=> [the market](#m)*", "Alice: => [*the market*](#m)")]
    [InlineData("Alice: ~~=> [Go](#m)~~", "Alice: => [~~Go~~](#m)")]
    [InlineData("Alice: ***=> [Go](#m)***", "Alice: => [***Go***](#m)")] // two layers
    [InlineData("Alice: **_=> [Go](#m)_**", "Alice: => [***Go***](#m)")] // two layers, canonical
    [InlineData("Alice: ~~**=> [Go](#m)**~~", "Alice: => [~~**Go**~~](#m)")] // closing mirrors opening
    [InlineData("Alice: _=> [Go](#m)_", "Alice: => [*Go*](#m)")] // `_` comes back as `*`
    [InlineData("Alice: **=> [ Go ](#m)**", "Alice: => [ **Go** ](#m)")] // inside the edge spaces
    [InlineData(@"Alice: **=> [\#1 pick](#m)**", @"Alice: => [**\#1 pick**](#m)")] // before the escape
    [InlineData("Alice: **`\"Met\"?` => [Go](#m)**", "Alice: `\"Met\"?` => [**Go**](#m)")]
    public void Create_StylingAroundAJump_MovesIntoTheLabel(string source, string fixedSource)
    {
        var styling = StylingIn(source);
        var jump = Assert.Single(styling.DescendantsAndSelf().OfType<Jump>());

        var fix = StyledJumpFix.Create(StylesOf(styling), styling.Span, jump.Span, jump.LabelSpan!.Value);

        AssertFixesTo(source, fix, fixedSource);
    }

    [Theory]
    [InlineData("Alice: => **[Go](#m)**", "Alice: => [**Go**](#m)")]
    [InlineData("Alice: => ***[Go](#m)***", "Alice: => [***Go***](#m)")]
    public void Create_StylingAroundALink_MovesIntoTheLabel(string source, string fixedSource)
    {
        var styling = StylingIn(source);
        var link = Assert.Single(styling.DescendantsAndSelf().OfType<Link>());

        var fix = StyledJumpFix.Create(StylesOf(styling), styling.Span, link.Span, link.LabelSpan!.Value);

        AssertFixesTo(source, fix, fixedSource);
    }

    [Fact]
    public void Create_EmptyLabel_OnlyRemovesTheStyling()
    {
        const string Source = "Alice: **=> [](#m)**";
        var styling = StylingIn(Source);
        var jump = Assert.Single(styling.DescendantsAndSelf().OfType<Jump>());

        var fix = StyledJumpFix.Create(StylesOf(styling), styling.Span, jump.Span, jump.LabelSpan!.Value);

        AssertFixesTo(Source, fix, "Alice: => [](#m)");
    }

    [Fact]
    public void Create_HasAWriterFacingTitle()
    {
        const string Source = "Alice: **=> [Go](#m)**";
        var styling = StylingIn(Source);
        var jump = Assert.Single(styling.DescendantsAndSelf().OfType<Jump>());

        var fix = StyledJumpFix.Create(StylesOf(styling), styling.Span, jump.Span, jump.LabelSpan!.Value);

        Assert.Equal("Move the styling into the label", fix.Title);
    }

    [Fact]
    public void Create_NoStyling_Throws() =>
        Assert.Throws<ArgumentException>(
            "styles",
            () => StyledJumpFix.Create(
                [], SourceSpanFactory.Span(), SourceSpanFactory.Span(), SourceSpanFactory.Span()));

    [Fact]
    public void Create_StylingAndJumpSwapped_Throws()
    {
        const string Source = "Alice: **=> [Go](#m)**";
        var styling = StylingIn(Source);
        var jump = Assert.Single(styling.DescendantsAndSelf().OfType<Jump>());

        Assert.Throws<ArgumentException>(
            "styled",
            () => StyledJumpFix.Create(StylesOf(styling), jump.Span, styling.Span, jump.LabelSpan!.Value));
    }

    [Fact]
    public void Create_JumpAndLabelSwapped_Throws()
    {
        const string Source = "Alice: **=> [Go](#m)**";
        var styling = StylingIn(Source);
        var jump = Assert.Single(styling.DescendantsAndSelf().OfType<Jump>());

        Assert.Throws<ArgumentException>(
            "labelSpan",
            () => StyledJumpFix.Create(StylesOf(styling), styling.Span, jump.LabelSpan!.Value, jump.Span));
    }

    /// <summary>
    /// The emphasis in <paramref name="source"/>'s one line, delimiters included: for
    /// <c>Alice: =&gt; **[Go](#m)**</c>, the bold <c>**[Go](#m)**</c>.
    /// </summary>
    private static StyledText StylingIn(string source) =>
        Assert.Single(AssertSingleLine(Pipeline.UntilDesugared(source).Body).Speech.OfType<StyledText>());

    /// <summary>
    /// The style of each layer in <paramref name="styling"/>, outermost first: italic then bold
    /// for <c>***=&gt; [Go](#m)***</c>.
    /// </summary>
    private static IReadOnlyList<SpeechStyle> StylesOf(StyledText styling) =>
        [.. styling.DescendantsAndSelf().OfType<StyledText>().Select(layer => layer.Style)];
}
