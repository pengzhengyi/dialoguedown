using DialogueDown.Diagnostics;
using DialogueDown.Script.Ast;
using DialogueDown.Script.Desugar;
using DialogueDown.Script.Validation;
using DialogueDown.Tests.Support;
using static DialogueDown.Tests.Support.DiagnosticsAssert;
using static DialogueDown.Tests.Support.DialogueAstFactory;

namespace DialogueDown.Tests.Script.Validation;

public sealed class StyledJumpRuleTests
{
    [Fact]
    public void Check_AnOptionsJumpInsideEmphasis_ReportsAnErrorAtTheJump()
    {
        var jump = Jump("#market", Text("Go to the market")) with { Span = SourceSpanFactory.Span(4, 30) };

        var diagnostic = AssertReported(Check(AnOptionInEmphasis(jump)), DiagnosticCatalog.StyledJump);

        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal(jump.Span, diagnostic.Span);
    }

    [Fact]
    public void Check_ALinesJumpInsideEmphasis_Reports() =>
        AssertReported(
            Check(Line(StyledText(SpeechStyle.Italic, Jump("#market", Text("the market"))))),
            DiagnosticCatalog.StyledJump);

    [Fact]
    public void Check_AConditionalJumpInsideEmphasis_Reports() =>
        AssertReported(
            Check(Line(StyledText(SpeechStyle.Bold, ConditionalJump(Condition("Met"), "#market", Text("Go"))))),
            DiagnosticCatalog.StyledJump);

    [Fact]
    public void Check_AJumpInsideTwoLayersOfEmphasis_ReportsItOnce()
    {
        var diagnostics = Check(InTwoLayersOfEmphasis(Jump("#market", Text("Go"))));

        AssertReported(diagnostics, DiagnosticCatalog.StyledJump);
        Assert.Single(diagnostics);
    }

    [Fact]
    public void Check_AJumpInsideEmphasisThatAlsoHoldsWords_Reports() =>
        AssertReported(
            Check(InEmphasisAfterWords(Jump("#market", Text("the market")))), DiagnosticCatalog.StyledJump);

    [Fact]
    public void Check_TwoStyledJumpsInOneLine_ReportsEach()
    {
        var first = Jump("#market", Text("Market")) with { Span = SourceSpanFactory.Span(9, 20) };
        var second = Jump("#home", Text("Home")) with { Span = SourceSpanFactory.Span(37, 16) };

        var diagnostics = Check(BothInEmphasis(first, second));

        Assert.Equal([first.Span, second.Span], diagnostics.Select(diagnostic => diagnostic.Span));
    }

    [Fact]
    public void Check_EmphasisInsideAJumpsLabel_ReportsNothing() =>
        AssertNotReported(
            Check(Choices(Choice(ControlLine(
                Jump("#market", StyledText(SpeechStyle.Bold, Text("Go to the market"))))))));

    [Fact]
    public void Check_EmphasisThatEndsBeforeTheJump_ReportsNothing() =>
        AssertNotReported(
            Check(Line(
                StyledText(SpeechStyle.Bold, Text("Follow me.")),
                Text(" "),
                Jump("#market", Text("the market")))));

    /// <summary>A menu option whose jump is wrapped in bold.</summary>
    /// <remarks>
    /// <code>
    /// - **=> [Go to the market](#market)**
    /// </code>
    /// </remarks>
    private static Choices AnOptionInEmphasis(Jump jump) =>
        Choices(Choice(Line(StyledText(SpeechStyle.Bold, jump))));

    /// <summary>A line whose jump is wrapped in bold, and the bold in italic.</summary>
    /// <remarks>
    /// <code>
    /// Alice: ***=> [Go](#market)***
    /// </code>
    /// </remarks>
    private static Line InTwoLayersOfEmphasis(Jump jump) =>
        Line(StyledText(SpeechStyle.Italic, StyledText(SpeechStyle.Bold, jump)));

    /// <summary>A line whose bold holds words and then <paramref name="jump"/>.</summary>
    /// <remarks>
    /// <code>
    /// Alice: **Let's go. => [the market](#market)**
    /// </code>
    /// </remarks>
    private static Line InEmphasisAfterWords(Jump jump) =>
        Line(StyledText(SpeechStyle.Bold, Text("Let's go. "), jump));

    /// <summary>A line with two jumps, each wrapped in its own bold.</summary>
    /// <remarks>
    /// <code>
    /// Alice: **=> [Market](#market)** or **=> [Home](#home)**
    /// </code>
    /// </remarks>
    private static Line BothInEmphasis(Jump first, Jump second) =>
        Line(
            StyledText(SpeechStyle.Bold, first),
            Text(" or "),
            StyledText(SpeechStyle.Bold, second));

    private static IReadOnlyList<Diagnostic> Check(ScriptBlock root)
    {
        var bag = new DiagnosticBag();
        var document = DesugaredDocument(root);
        new StyledJumpRule().Check(DialogueTreeIndex.Build(document), bag);
        return bag.Diagnostics;
    }
}
