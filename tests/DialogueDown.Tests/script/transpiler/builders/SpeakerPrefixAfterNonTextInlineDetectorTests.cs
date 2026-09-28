using DialogueDown.Compilation;
using DialogueDown.Configuration;
using DialogueDown.Diagnostics;
using DialogueDown.Markdown;
using DialogueDown.Script.Transpiler.Builders;
using static DialogueDown.Tests.Support.DiagnosticsAssert;
using static DialogueDown.Tests.Support.MarkdownAstFactory;

namespace DialogueDown.Tests.Script.Transpiler.Builders;

public sealed class SpeakerPrefixAfterNonTextInlineDetectorTests
{
    // DLG1115 — a speaker prefix after a leading non-text inline (a game call, link, or image).
    // The detector steps over the leading inline and probes the run that follows. The cases below
    // mirror the design note's testability table; the descriptor lands with the fix, so the code
    // is compared as a string until then.
    //
    // The note's last case — that the corrected examples/visual-novel.dialogue.md binds lines 28
    // and 76 to Yuki with no DLG1115 — is held for unit 4, which makes that correction. It depends
    // on the example edit, not on this detector, so it cannot go green on unit 3's work alone.

    [Fact]
    public void Report_APlainPrefixAfterAGameCall_ReportsTheNonTextInlineWarning()
    {
        // `Wave()` Alice: Hi.
        var diagnostic = AssertReported(
            Check(CodeSpan("Wave()"), Text(" Alice: Hi.")), "DLG1115");

        Assert.Equal(DiagnosticCategory.Syntax, diagnostic.Descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
    }

    [Fact]
    public void Report_AStyledPrefixAfterAGameCall_ReportsTheNonTextInlineWarning() =>
        // `Wave()` *Alice*: Hi.
        AssertReported(
            Check(CodeSpan("Wave()"), Text(" "), Emphasis(EmphasisKind.Italic, Text("Alice")), Text(": Hi.")),
            "DLG1115");

    [Fact]
    public void Report_AGameCallWithNoPrefixShape_ReportsNothing() =>
        // `Wave()` Hello there. — the call is followed by ordinary speech, not a prefix shape.
        Assert.Empty(Check(CodeSpan("Wave()"), Text(" Hello there.")));

    [Fact]
    public void Report_ALinkFollowedByAPrefixShape_ReportsTheNonTextInlineWarning() =>
        // `[x](#target)` Alice: Hi.
        AssertReported(Check(Link("#target", Text("x")), Text(" Alice: Hi.")), "DLG1115");

    [Fact]
    public void Report_AnImageFollowedByAPrefixShape_ReportsTheNonTextInlineWarning() =>
        // `![x](image.png)` Alice: Hi.
        AssertReported(Check(Image("image.png", Text("x")), Text(" Alice: Hi.")), "DLG1115");

    [Fact]
    public void Report_ACallAndALink_ChooseDifferentMessages()
    {
        // One code, two messages: the remedy is chosen by the leading inline's kind.
        // `Wave()` Alice: Hi.
        var call = AssertReported(Check(CodeSpan("Wave()"), Text(" Alice: Hi.")), "DLG1115");
        // `[x](#target)` Alice: Hi.
        var link = AssertReported(Check(Link("#target", Text("x")), Text(" Alice: Hi.")), "DLG1115");

        Assert.NotEqual(call.MessageArguments, link.MessageArguments);
    }

    [Fact]
    public void Compiling_APlainPrefixAfterAGameCall_ReportsTheWarningAtThePrefix()
    {
        var source = "`Wave()` Alice: Hi.";

        var diagnostic = Assert.Single(
            BestEffortDiagnostics(source),
            located => located.Code == "DLG1115");

        Assert.Contains(
            "Alice:",
            source.Substring(diagnostic.StartOffset, diagnostic.EndOffset - diagnostic.StartOffset));
    }

    [Fact]
    public void Compiling_ASpeakerBeforeALink_ReportsNoNonTextInlineWarning()
    {
        // The speaker is first, so the link belongs to the speech and the peel succeeds.
        Assert.DoesNotContain(
            BestEffortDiagnostics("Alice: [x](url) Hi"),
            located => located.Code == "DLG1115");
    }

    [Fact]
    public void Compiling_ALinkBeforeAnEscapedColonPrefix_ReportsNoNonTextInlineWarning()
    {
        // The escaped colon keeps the whole line as speech, so there is no prefix shape to report.
        Assert.DoesNotContain(
            BestEffortDiagnostics(@"[x](url) Alice\: Hi."),
            located => located.Code == "DLG1115");
    }

    [Fact]
    public void Compiling_AConditionBeforeAPlainPrefix_ReportsNoNonTextInlineWarning()
    {
        // PeelCondition runs first, so the leading code span is the line's condition, not a
        // non-text inline ahead of a prefix.
        Assert.DoesNotContain(
            BestEffortDiagnostics("`Alice.HasMap?` Alice: Hi."),
            located => located.Code == "DLG1115");
    }

    [Fact]
    public void Compiling_APlainSpeakerPrefix_ReportsNoNonTextInlineWarning() =>
        Assert.DoesNotContain(
            BestEffortDiagnostics("Alice: Hi."),
            located => located.Code == "DLG1115");

    private static IReadOnlyList<LocatedDiagnostic> BestEffortDiagnostics(string source)
    {
        var compiler = ScriptCompilerFactory.CreateDefault(
            CompilerOptions.Default with { Mode = CompilationMode.BestEffort });
        return compiler.Compile(source).LocatedDiagnostics;
    }

    private static IReadOnlyList<Diagnostic> Check(params MarkdownInline[] leading)
    {
        var bag = new DiagnosticBag();
        SpeakerPrefixAfterNonTextInlineDetector.Report(leading, bag);
        return bag.Diagnostics;
    }
}
