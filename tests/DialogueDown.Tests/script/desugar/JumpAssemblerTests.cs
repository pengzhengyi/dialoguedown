using DialogueDown.Common;
using DialogueDown.Diagnostics;
using DialogueDown.Script.Ast;
using DialogueDown.Script.Desugar;
using static DialogueDown.Tests.Support.DiagnosticsAssert;
using static DialogueDown.Tests.Support.DialogueAstAssert;
using static DialogueDown.Tests.Support.DialogueAstFactory;

namespace DialogueDown.Tests.Script.Desugar;

public sealed class JumpAssemblerTests
{
    private readonly DiagnosticBag _diagnostics = new();

    [Fact]
    public void IndicatorImmediatelyBeforeLink_BecomesAJump()
    {
        // => [go](#play)
        var result = Assemble([JumpIndicator(), Link("#play", Text("go"))]);

        var jump = AssertJump(Assert.Single(result), "#play");
        AssertSingleText(jump.Label, "go");
    }

    [Fact]
    public void SameLineWhitespaceBetweenIndicatorAndLink_IsFoldedIn()
    {
        // "=>   [go](#play)" — any number of spaces on the same line is consumed.
        var result = Assemble(
            [JumpIndicator(), Text("   "), Link("#play", Text("go"))]);

        AssertJump(Assert.Single(result), "#play");
    }

    [Fact]
    public void LineBreakBetweenIndicatorAndLink_LeavesTheLinkBare()
    {
        // "=>\n[go](#play)" — a jump is single-line, so the break ends it: the arrow
        // degrades to text, the break stays, and the link is left bare.
        var link = Link("#play", Text("go"));

        var result = Assemble([JumpIndicator(), LineBreak(), link]);

        Assert.Equal(3, result.Count);
        AssertText(result[0], "=>");
        AssertLineBreak(result[1]);
        Assert.Same(link, result[2]);
    }

    [Fact]
    public void JumpSpan_ReachesFromIndicatorThroughLink()
    {
        var indicator = JumpIndicator() with { Span = new SourceSpan(0, 2) };
        var link = Link("#play", Text("go")) with { Span = new SourceSpan(5, 12) };

        var jump = AssertJump(Assert.Single(Assemble([indicator, link])), "#play");

        Assert.Equal(new SourceSpan(0, 17), jump.Span);
    }

    [Fact]
    public void Jump_KeepsItsLinksLabelSpan()
    {
        // => [go](#play): the label's text starts at 4
        var labelSpan = new SourceSpan(4, 2);
        var link = Link("#play", Text("go")) with { LabelSpan = labelSpan };

        var jump = AssertJump(Assert.Single(Assemble([JumpIndicator(), link])), "#play");

        Assert.Equal(labelSpan, jump.LabelSpan);
    }

    [Fact]
    public void BareLink_WithoutAnIndicator_IsUntouched()
    {
        var link = Link("#play", Text("go"));

        Assert.Same(link, Assert.Single(Assemble([link])));
    }

    [Fact]
    public void DanglingIndicatorBetweenText_DegradesToPlainTextKeptGranular()
    {
        // "the " => " arrow" — no link follows, so the arrow is just the text "=>". It
        // stays a separate text fragment; no stage of the compile joins it to the texts beside it.
        var result = Assemble([Text("the "), JumpIndicator(), Text(" arrow")]);

        Assert.Equal(3, result.Count);
        AssertText(result[0], "the ");
        AssertText(result[1], "=>");
        AssertText(result[2], " arrow");
    }

    [Fact]
    public void DanglingIndicatorAtStart_DegradesAndKeepsFollowingText()
    {
        var result = Assemble([JumpIndicator(), Text(" not a link")]);

        Assert.Equal(2, result.Count);
        AssertText(result[0], "=>");
        AssertText(result[1], " not a link");
    }

    [Fact]
    public void DanglingIndicatorAlone_BecomesPlainArrowText()
    {
        AssertText(Assert.Single(Assemble([JumpIndicator()])), "=>");
    }

    [Fact]
    public void IndicatorThenNonWhitespaceThenLink_LeavesTheLinkBare()
    {
        // => x [go](#play) — text sits between, so the arrow is dangling and the link stays.
        var link = Link("#play", Text("go"));

        var result = Assemble([JumpIndicator(), Text(" x "), link]);

        Assert.Equal(3, result.Count);
        AssertText(result[0], "=>");
        AssertText(result[1], " x ");
        Assert.Same(link, result[2]);
    }

    [Fact]
    public void MultipleJumps_AreEachAssembled()
    {
        var result = Assemble(
        [
            JumpIndicator(), Link("#a", Text("a")),
            Text(" and "),
            JumpIndicator(), Link("#b", Text("b")),
        ]);

        Assert.Equal(3, result.Count);
        AssertJump(result[0], "#a");
        AssertText(result[1], " and ");
        AssertJump(result[2], "#b");
    }

    [Fact]
    public void FragmentsWithoutIndicators_PassThroughUnchanged()
    {
        var fragments = new InlineFragment[] { Text("hello "), CustomTag("wave") };

        var result = Assemble(fragments);

        Assert.Equal(2, result.Count);
        AssertText(result[0], "hello ");
        AssertCustomTag(result[1], "wave");
    }

    [Fact]
    public void ConditionBeforeAJump_BindsToTheJump_AndLeavesOnlyTheJump()
    {
        // `"Rainy"?` => [go](#play)
        var condition = Condition("Rainy");

        var result = Assemble(
            [condition, Text(" "), JumpIndicator(), Text(" "), Link("#play", Text("go"))]);

        var jump = AssertJump(Assert.Single(result), "#play");
        Assert.Same(condition, jump.Condition);
    }

    [Fact]
    public void JumpWithoutAPrecedingCondition_HasNoCondition()
    {
        var result = Assemble([JumpIndicator(), Link("#play", Text("go"))]);

        Assert.False(AssertJump(Assert.Single(result), "#play").IsConditional());
    }

    [Fact]
    public void TextThenConditionBeforeAJump_KeepsTheTextAndBindsTheCondition()
    {
        // Go `"Rainy"?` => [there](#play)
        var condition = Condition("Rainy");

        var result = Assemble(
            [Text("Go "), condition, JumpIndicator(), Link("#play", Text("there"))]);

        Assert.Collection(
            result,
            first => AssertText(first, "Go "),
            second => Assert.Same(condition, AssertJump(second, "#play").Condition));
    }

    [Fact]
    public void ConditionBeforeADanglingArrow_LeavesTheConditionUnbound()
    {
        // `"Rainy"?` =>   (no link) — the arrow degrades to text, the condition is left as-is.
        var condition = Condition("Rainy");

        var result = Assemble([condition, Text(" "), JumpIndicator()]);

        Assert.Collection(
            result,
            first => Assert.Same(condition, first),
            second => AssertText(second, " "),
            third => AssertText(third, "=>"));
    }

    [Fact]
    public void DanglingArrow_ReportsADanglingJumpArrowWarningAtTheArrow()
    {
        var indicator = JumpIndicator() with { Span = new SourceSpan(6, 2) };

        Assemble([Text("Go to "), indicator, Text(" the market")]);

        var diagnostic = AssertReported(_diagnostics.Diagnostics, DiagnosticCatalog.DanglingJumpArrow);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Equal(DiagnosticCategory.Syntax, diagnostic.Descriptor.Category);
        Assert.Equal(indicator.Span, diagnostic.Span);

        // The message recommends escaping the arrow; the fix is that remedy as an insertion.
        var fix = Assert.Single(diagnostic.Fixes);
        Assert.Equal("Escape as literal text", fix.Title);
        var edit = Assert.Single(fix.Edits);
        Assert.Equal(new SourceSpan(indicator.Span.Start, 0), edit.Span);
        Assert.Equal("\\", edit.NewText);
    }

    [Fact]
    public void DanglingArrowAfterACondition_ReportsAtTheArrowNotTheCondition()
    {
        // The condition is valid; the arrow is what failed to become a jump, so that is where the
        // writer must act.
        var indicator = JumpIndicator() with { Span = new SourceSpan(10, 2) };

        Assemble([Condition("Ready"), Text(" "), indicator]);

        Assert.Equal(
            indicator.Span,
            AssertReported(_diagnostics.Diagnostics, DiagnosticCatalog.DanglingJumpArrow).Span);
    }

    [Fact]
    public void ArrowBeforeAStyledLink_ReportsAStyledJumpFromTheArrowThroughTheStyling()
    {
        // => **[go](#play)** — the writer styled the link instead of its label.
        var indicator = JumpIndicator() with { Span = new SourceSpan(0, 2) };
        var styling = StyledText(SpeechStyle.Bold, Link("#play", Text("go"))) with { Span = new SourceSpan(3, 15) };

        Assemble([indicator, Text(" "), styling]);

        var diagnostic = Assert.Single(_diagnostics.Diagnostics);
        Assert.Equal(DiagnosticCatalog.StyledJump, diagnostic.Descriptor);
        Assert.Equal(new SourceSpan(0, 18), diagnostic.Span);
    }

    [Fact]
    public void ArrowBeforeALinkInTwoLayersOfStyling_ReportsAStyledJump()
    {
        // => ***[go](#play)***
        Assemble(
        [
            JumpIndicator(),
            Text(" "),
            StyledText(SpeechStyle.Italic, StyledText(SpeechStyle.Bold, Link("#play", Text("go")))),
        ]);

        AssertReported(_diagnostics.Diagnostics, DiagnosticCatalog.StyledJump);
    }

    [Fact]
    public void ArrowBeforeAStyledLink_LeavesTheArrowAsTextAndTheStylingInPlace()
    {
        var styled = StyledText(SpeechStyle.Bold, Link("#play", Text("go")));

        var result = Assemble([JumpIndicator(), Text(" "), styled]);

        Assert.Collection(
            result,
            first => AssertText(first, "=>"),
            second => AssertText(second, " "),
            third => Assert.Same(styled, third));
    }

    [Fact]
    public void ArrowBeforeStylingThatAlsoHoldsWords_ReportsADanglingArrow()
    {
        // => **[go](#play) now** — the styling is around more than the link, so it is not a
        // styled link, and the arrow has nothing to jump to.
        Assemble(
        [
            JumpIndicator(),
            Text(" "),
            StyledText(SpeechStyle.Bold, Link("#play", Text("go")), Text(" now")),
        ]);

        AssertReported(_diagnostics.Diagnostics, DiagnosticCatalog.DanglingJumpArrow);
        AssertNotReported(_diagnostics.Diagnostics, DiagnosticCatalog.StyledJump);
    }

    [Fact]
    public void ArrowBeforeStyledWords_ReportsADanglingArrow()
    {
        // => **go**
        Assemble([JumpIndicator(), Text(" "), StyledText(SpeechStyle.Bold, Text("go"))]);

        AssertReported(_diagnostics.Diagnostics, DiagnosticCatalog.DanglingJumpArrow);
        AssertNotReported(_diagnostics.Diagnostics, DiagnosticCatalog.StyledJump);
    }

    [Fact]
    public void WellFormedJump_ReportsNothing()
    {
        Assemble([JumpIndicator(), Link("#play", Text("go"))]);

        Assert.Empty(_diagnostics.Diagnostics);
    }

    [Fact]
    public void EveryDanglingArrow_IsReportedOnce()
    {
        Assemble([JumpIndicator(), Text(" and "), JumpIndicator()]);

        Assert.Equal(2, _diagnostics.Diagnostics.Count);
    }

    private IReadOnlyList<InlineFragment> Assemble(IReadOnlyList<InlineFragment> fragments) =>
        new JumpAssembler(_diagnostics).Assemble(fragments);
}
