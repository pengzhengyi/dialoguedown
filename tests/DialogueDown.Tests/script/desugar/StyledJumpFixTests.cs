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
        var (styleLayers, jump) = StyledIn<Jump>(source);

        var fix = StyledJumpFix.Create(styleLayers, jump.Span, jump.LabelSpan!.Value);

        AssertFixesTo(source, fix, fixedSource);
    }

    [Theory]
    [InlineData("Alice: => **[Go](#m)**", "Alice: => [**Go**](#m)")]
    [InlineData("Alice: => ***[Go](#m)***", "Alice: => [***Go***](#m)")]
    public void Create_StylingAroundALink_MovesIntoTheLabel(string source, string fixedSource)
    {
        var (styleLayers, link) = StyledIn<Link>(source);

        var fix = StyledJumpFix.Create(styleLayers, link.Span, link.LabelSpan!.Value);

        AssertFixesTo(source, fix, fixedSource);
    }

    [Fact]
    public void Create_EmptyLabel_OnlyRemovesTheStyling()
    {
        const string Source = "Alice: **=> [](#m)**";
        var (styleLayers, jump) = StyledIn<Jump>(Source);

        var fix = StyledJumpFix.Create(styleLayers, jump.Span, jump.LabelSpan!.Value);

        AssertFixesTo(Source, fix, "Alice: => [](#m)");
    }

    [Fact]
    public void Create_HasAWriterFacingTitle()
    {
        const string Source = "Alice: **=> [Go](#m)**";
        var (styleLayers, jump) = StyledIn<Jump>(Source);

        var fix = StyledJumpFix.Create(styleLayers, jump.Span, jump.LabelSpan!.Value);

        Assert.Equal("Move the styling into the label", fix.Title);
    }

    [Fact]
    public void Create_NoStyling_Throws() =>
        Assert.Throws<ArgumentException>(
            () => StyledJumpFix.Create([], SourceSpanFactory.Span(), SourceSpanFactory.Span()));

    /// <summary>
    /// The emphasis layers around the styled jump or link in <paramref name="source"/>'s one line,
    /// outermost first, and the jump or link they wrap: for <c>Alice: ***=&gt; [Go](#m)***</c>, the
    /// italic and bold layers and the jump.
    /// </summary>
    private static (IReadOnlyList<StyledText> StyleLayers, TStyled Styled) StyledIn<TStyled>(string source)
        where TStyled : InlineFragment
    {
        var line = AssertSingleLine(Pipeline.UntilDesugared(source).Body);
        var styleLayers = new List<StyledText>();
        var fragment = line.Speech.First(fragment => fragment is StyledText);
        while (fragment is StyledText layer)
        {
            styleLayers.Add(layer);
            fragment = Assert.Single(layer.Children, child => child.NonBlank());
        }

        return (styleLayers, Assert.IsType<TStyled>(fragment));
    }
}
