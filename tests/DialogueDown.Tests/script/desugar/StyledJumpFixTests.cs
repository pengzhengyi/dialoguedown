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
        var (styleLayers, jump) = LayersAround<Jump>(source);

        var fix = StyledJumpFix.Create(styleLayers, jump.Span, jump.LabelSpan!.Value);

        AssertFixesTo(source, fix, fixedSource);
    }

    [Theory]
    [InlineData("Alice: => **[Go](#m)**", "Alice: => [**Go**](#m)")]
    [InlineData("Alice: => ***[Go](#m)***", "Alice: => [***Go***](#m)")]
    public void Create_StylingAroundALink_MovesIntoTheLabel(string source, string fixedSource)
    {
        var (styleLayers, link) = LayersAround<Link>(source);

        var fix = StyledJumpFix.Create(styleLayers, link.Span, link.LabelSpan!.Value);

        AssertFixesTo(source, fix, fixedSource);
    }

    [Fact]
    public void Create_EmptyLabel_OnlyRemovesTheStyling()
    {
        const string Source = "Alice: **=> [](#m)**";
        var (styleLayers, jump) = LayersAround<Jump>(Source);

        var fix = StyledJumpFix.Create(styleLayers, jump.Span, jump.LabelSpan!.Value);

        AssertFixesTo(Source, fix, "Alice: => [](#m)");
    }

    [Fact]
    public void Create_HasAWriterFacingTitle()
    {
        const string Source = "Alice: **=> [Go](#m)**";
        var (styleLayers, jump) = LayersAround<Jump>(Source);

        var fix = StyledJumpFix.Create(styleLayers, jump.Span, jump.LabelSpan!.Value);

        Assert.Equal("Move the styling into the label", fix.Title);
    }

    [Fact]
    public void Create_NoStyling_Throws() =>
        Assert.Throws<ArgumentException>(
            () => StyledJumpFix.Create([], SourceSpanFactory.Span(), SourceSpanFactory.Span()));

    /// <summary>
    /// The style layers around the jump or link in <paramref name="source"/>'s one line, outermost
    /// first, and what they wrap: for <c>Alice: ***=&gt; [Go](#m)***</c>, the italic and bold
    /// layers and the jump.
    /// </summary>
    private static (IReadOnlyList<StyledText> StyleLayers, TTarget Target) LayersAround<TTarget>(string source)
        where TTarget : InlineFragment
    {
        var line = AssertSingleLine(Pipeline.UntilDesugared(source).Body);
        var outermost = Assert.Single(line.Speech.OfType<StyledText>());
        IReadOnlyList<StyledText> styleLayers = [.. LayersFrom(outermost)];
        return (styleLayers, Assert.IsType<TTarget>(OnlyContent(styleLayers[^1])));
    }

    /// <summary>
    /// Each layer from <paramref name="outermost"/> in, until a layer's only content is not
    /// another layer:
    /// <code>
    /// **=&gt; [Go](#m)**         bold
    /// ***=&gt; [Go](#m)***       italic, bold
    /// ~~**=&gt; [Go](#m)**~~     strikethrough, bold
    /// </code>
    /// A layer that holds anything else that is not blank fails the test.
    /// </summary>
    private static IEnumerable<StyledText> LayersFrom(StyledText outermost)
    {
        for (InlineFragment fragment = outermost; fragment is StyledText layer; fragment = OnlyContent(layer))
        {
            yield return layer;
        }
    }

    private static InlineFragment OnlyContent(StyledText layer) =>
        Assert.Single(layer.Children, child => child.NonBlank());
}
