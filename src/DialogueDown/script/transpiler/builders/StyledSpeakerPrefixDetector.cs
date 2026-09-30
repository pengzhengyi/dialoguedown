using DialogueDown.Diagnostics;
using DialogueDown.Markdown;
using DialogueDown.Script.Transpiler.Parsers;

namespace DialogueDown.Script.Transpiler.Builders;

/// <summary>
/// Reports <see cref="DiagnosticCatalog.StyledSpeakerPrefix"/>: a speaker prefix the line builder's
/// peel never reaches because Markdown styling breaks the plain-text run the prefix grammar needs,
/// so the name goes unrecognized and the line is silently unattributed. Only a <c>:</c> outside
/// the styling can separate a speaker from the speech, so a deliberately styled line such as
/// <c>*Alice: hi*</c> does not warn.
/// </summary>
internal static class StyledSpeakerPrefixDetector
{
    public static void Report(IReadOnlyList<MarkdownInline> leading, IDiagnosticSink diagnostics)
    {
        if (SpeakerPrefixCandidateReader.TryReadStyled(leading, out var text, out var span)
            && SpeakerPrefixProbe.BeginsWithSpeakerPrefix(text))
        {
            diagnostics.Report(
                new Diagnostic(DiagnosticCatalog.StyledSpeakerPrefix, span, [text]));
        }
    }
}
