using DialogueDown.Diagnostics;
using DialogueDown.Markdown;
using DialogueDown.Script.Transpiler.Parsers;

namespace DialogueDown.Script.Transpiler.Builders;

/// <summary>
/// Reports a speaker prefix the line builder's peel never reaches, so the name goes unrecognized
/// and the line is silently unattributed. A styled run at the line's start — <c>*Alice*:</c> —
/// reports <see cref="DiagnosticCatalog.StyledSpeakerPrefix"/>; a plain or styled run after a
/// leading game call, link, or image reports
/// <see cref="DiagnosticCatalog.SpeakerPrefixAfterNonTextInline"/>. The line builder calls this
/// when the speaker peel fails: styling breaks the plain-text run the prefix grammar needs, and a
/// leading non-text inline ends it before the prefix. Only a terminating <c>:</c> outside the
/// styling counts, so a deliberately styled line such as <c>*Alice: hi*</c> does not warn.
/// </summary>
internal static class StyledSpeakerPrefixDetector
{
    public static void Report(IReadOnlyList<MarkdownInline> leading, IDiagnosticSink diagnostics)
    {
        if (leading is [CodeSpanInline or LinkInline or ImageInline, ..])
        {
            ReportAfterNonTextInline(leading, leading[0], diagnostics);
            return;
        }

        if (SpeakerPrefixCandidateReader.TryReadStyled(leading, out var text, out var span)
            && SpeakerPrefixProbe.BeginsWithSpeakerPrefix(text))
        {
            diagnostics.Report(
                new Diagnostic(DiagnosticCatalog.StyledSpeakerPrefix, span, [text]));
        }
    }

    // Steps over the leading game call, link, or image and probes the run that follows, since the
    // peel reads a prefix only from the line's first text inline.
    private static void ReportAfterNonTextInline(
        IReadOnlyList<MarkdownInline> leading, MarkdownInline leadingInline, IDiagnosticSink diagnostics)
    {
        if (SpeakerPrefixCandidateReader.TryReadAfterLeadingInline(leading, out var text, out var span)
            && SpeakerPrefixProbe.BeginsWithSpeakerPrefix(text))
        {
            var (kind, remedy) = Describe(leadingInline);
            diagnostics.Report(new Diagnostic(
                DiagnosticCatalog.SpeakerPrefixAfterNonTextInline, span, [text, kind, remedy]));
        }
    }

    // The message's two variable clauses for the leading inline: its kind, and how to fix the line.
    // A call and a link/image take different remedies, so each of the three kinds this scan can
    // reach is named; the default rejects any other inline type rather than guess its message.
    private static (string Kind, string Remedy) Describe(MarkdownInline leading) => leading switch
    {
        CodeSpanInline => ("game call", "Put the speaker first, or move the call onto its own line."),
        LinkInline => ("link", "Put the speaker first, or escape the colon."),
        ImageInline => ("image", "Put the speaker first, or escape the colon."),
        _ => throw new ArgumentOutOfRangeException(
            nameof(leading), leading.GetType().Name, "Unhandled leading inline kind."),
    };
}
