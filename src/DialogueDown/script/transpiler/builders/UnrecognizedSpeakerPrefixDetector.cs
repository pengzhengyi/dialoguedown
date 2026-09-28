using DialogueDown.Diagnostics;
using DialogueDown.Markdown;

namespace DialogueDown.Script.Transpiler.Builders;

/// <summary>
/// Reports a speaker prefix the line builder's peel never reaches, so the name goes unrecognized and
/// the line is silently unattributed. The peel fails for one of two reasons: Markdown styling breaks
/// the plain-text run the prefix grammar needs
/// (<see cref="DiagnosticCatalog.StyledSpeakerPrefix"/>), or a leading non-text inline ends it
/// before the prefix (<see cref="DiagnosticCatalog.SpeakerPrefixAfterNonTextInline"/>). This
/// detector tells the two cases apart and delegates to the detector that owns the diagnostic.
/// </summary>
internal static class UnrecognizedSpeakerPrefixDetector
{
    public static void Report(IReadOnlyList<MarkdownInline> leading, IDiagnosticSink diagnostics)
    {
        if (leading is [CodeSpanInline or LinkInline or ImageInline, ..])
        {
            SpeakerPrefixAfterNonTextInlineDetector.Report(leading, diagnostics);
            return;
        }

        StyledSpeakerPrefixDetector.Report(leading, diagnostics);
    }
}
