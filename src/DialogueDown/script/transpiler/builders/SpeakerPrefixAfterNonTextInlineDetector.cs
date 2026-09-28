using DialogueDown.Diagnostics;
using DialogueDown.Markdown;
using DialogueDown.Script.Transpiler.Parsers;

namespace DialogueDown.Script.Transpiler.Builders;

/// <summary>
/// Reports <see cref="DiagnosticCatalog.SpeakerPrefixAfterNonTextInline"/>: a speaker prefix after a
/// leading game call, link, or image, which the peel's first-inline-only read misses, so the name
/// goes unrecognized and the line is silently unattributed. The remedy is chosen by the leading
/// inline's kind.
/// </summary>
internal static class SpeakerPrefixAfterNonTextInlineDetector
{
    public static void Report(IReadOnlyList<MarkdownInline> leading, IDiagnosticSink diagnostics)
    {
        // Steps over the leading game call, link, or image and probes the run that follows, since the
        // peel reads a prefix only from the line's first text inline.
        if (SpeakerPrefixCandidateReader.TryReadAfterLeadingInline(leading, out var text, out var span)
            && SpeakerPrefixProbe.BeginsWithSpeakerPrefix(text))
        {
            var (kind, remedy) = Describe(leading[0]);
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
