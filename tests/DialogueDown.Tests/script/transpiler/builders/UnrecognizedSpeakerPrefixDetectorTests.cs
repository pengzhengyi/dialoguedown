using DialogueDown.Diagnostics;
using DialogueDown.Markdown;
using DialogueDown.Script.Transpiler.Builders;
using static DialogueDown.Tests.Support.DiagnosticsAssert;
using static DialogueDown.Tests.Support.MarkdownAstFactory;

namespace DialogueDown.Tests.Script.Transpiler.Builders;

public sealed class UnrecognizedSpeakerPrefixDetectorTests
{
    [Fact]
    public void Report_AStyledPrefix_RoutesToTheStyledWarning()
    {
        // `*Alice*: Hi`
        AssertReported(
            Check(Emphasis(EmphasisKind.Italic, Text("Alice")), Text(": Hi")),
            DiagnosticCatalog.StyledSpeakerPrefix);
    }

    [Fact]
    public void Report_APlainPrefixAfterAGameCall_RoutesToTheNonTextInlineWarning() =>
        // `Wave()` Alice: Hi.
        AssertReported(
            Check(CodeSpan("Wave()"), Text(" Alice: Hi.")),
            DiagnosticCatalog.SpeakerPrefixAfterNonTextInline);

    [Fact]
    public void Report_AStyledPrefixAfterALink_RoutesToTheNonTextInlineWarning() =>
        // `[x](#target)` *Alice*: Hi.
        AssertReported(
            Check(Link("#target", Text("x")), Text(" "), Emphasis(EmphasisKind.Italic, Text("Alice")), Text(": Hi.")),
            DiagnosticCatalog.SpeakerPrefixAfterNonTextInline);

    [Fact]
    public void Report_APrefixAfterAnImage_RoutesToTheNonTextInlineWarning() =>
        // `![x](image.png)` Alice: Hi.
        AssertReported(
            Check(Image("image.png", Text("x")), Text(" Alice: Hi.")),
            DiagnosticCatalog.SpeakerPrefixAfterNonTextInline);

    [Fact]
    public void Report_APlainSpeakerLine_ReportsNothing() =>
        // No styling and no leading non-text inline: the normal peel owns it.
        Assert.Empty(Check(Text("Alice: Hi.")));

    [Fact]
    public void Report_ACallAndAStyledRunAfterIt_ReportsOnlyTheNonTextInlineWarning()
    {
        // The umbrella picks one case per line, so a line carrying a call and a styled run after it
        // reports the non-text-inline code alone — the two codes never both fire.
        // `Wave()` *Alice*: Hi.
        var diagnostics = Check(
            CodeSpan("Wave()"), Text(" "), Emphasis(EmphasisKind.Italic, Text("Alice")), Text(": Hi."));

        AssertReported(diagnostics, DiagnosticCatalog.SpeakerPrefixAfterNonTextInline);
    }

    private static IReadOnlyList<Diagnostic> Check(params MarkdownInline[] leading)
    {
        var bag = new DiagnosticBag();
        UnrecognizedSpeakerPrefixDetector.Report(leading, bag);
        return bag.Diagnostics;
    }
}
