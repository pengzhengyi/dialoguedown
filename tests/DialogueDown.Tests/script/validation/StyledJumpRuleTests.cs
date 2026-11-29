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
        const string Source = "- **=> [Go to the market](#market)**";

        var diagnostic = AssertReported(Check(Source), DiagnosticCatalog.StyledJump);

        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal("=> [Go to the market](#market)", SourceText.At(Source, diagnostic.Span));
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
        const string Source = "Alice: **=> [Market](#market)** or **=> [Home](#home)**";

        var diagnostics = Check(Source);

        Assert.Equal(
            ["=> [Market](#market)", "=> [Home](#home)"],
            diagnostics.Select(diagnostic => SourceText.At(Source, diagnostic.Span)));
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

    [Theory]
    [InlineData("- **=> [Go to the market](#market)**", "- => [**Go to the market**](#market)")]
    [InlineData("Alice: *=> [the market](#market)*", "Alice: => [*the market*](#market)")]
    [InlineData("***=> [Go](#market)***", "=> [***Go***](#market)")]
    [InlineData("~~**=> [Go](#market)**~~", "=> [~~**Go**~~](#market)")]
    [InlineData("Alice: **`\"Met\"?` => [Go](#market)**", "Alice: `\"Met\"?` => [**Go**](#market)")]
    [InlineData("- Alice: **`\"Met\"?` => [Go](#market)**", "- Alice: `\"Met\"?` => [**Go**](#market)")]
    [InlineData(
        "- Alice: Hi.\n\n  **`\"Met\"?` => [Go](#market)**",
        "- Alice: Hi.\n\n  `\"Met\"?` => [**Go**](#market)")] // not the option's first line
    [InlineData("- *=> [**Go**](#market)*", "- => [***Go***](#market)")] // the label's style differs
    [InlineData("Alice: **=> [](#market)**", "Alice: => [](#market)")] // no label to style
    public void Check_EmphasisAroundOnlyTheJump_OffersToMoveItIntoTheLabel(string source, string fixedSource)
    {
        var diagnostic = AssertReported(Check(source), DiagnosticCatalog.StyledJump);

        AssertFixesTo(source, Assert.Single(diagnostic.Fixes), fixedSource);
    }

    [Theory]
    [InlineData("- **`\"Met\"?` => [Go](#market)**")] // the condition would guard the whole option
    [InlineData("Alice: **Let's go. => [the market](#market)**")] // the emphasis also holds words
    [InlineData("Alice: **_=> [Go](#market)_ and more**")] // the outer layer holds words
    [InlineData("- *=> [*Go*](#market)*")] // the label is already italic
    [InlineData("Alice: **=> [Go][ref]**\n\n[ref]: #market")] // a reference link has no label span
    public void Check_EmphasisTheFixCannotSafelyMove_ReportsWithoutAFix(string source)
    {
        var diagnostic = AssertReported(Check(source), DiagnosticCatalog.StyledJump);

        Assert.Empty(diagnostic.Fixes);
    }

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

    private static IReadOnlyList<Diagnostic> Check(ScriptBlock root) => Check(DesugaredDocument(root));

    private static IReadOnlyList<Diagnostic> Check(string source) => Check(Pipeline.UntilDesugared(source));

    private static IReadOnlyList<Diagnostic> Check(DesugaredScriptDocument document)
    {
        var bag = new DiagnosticBag();
        new StyledJumpRule().Check(DialogueTreeIndex.Build(document), bag);
        return bag.Diagnostics;
    }
}
