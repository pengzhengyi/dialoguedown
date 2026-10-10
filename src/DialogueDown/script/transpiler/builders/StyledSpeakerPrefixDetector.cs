using DialogueDown.Diagnostics;
using DialogueDown.Markdown;
using DialogueDown.Script.Transpiler.Parsers;

namespace DialogueDown.Script.Transpiler.Builders;

/// <summary>
/// Reports <see cref="DiagnosticCatalog.StyledSpeakerPrefix"/>, a warning when a line names no
/// speaker but its leading text, once the Markdown styling is removed, would parse as a speaker
/// prefix — for example <c>*Alice*:</c>. The prefix grammar reads only plain text, so a styled
/// name goes unrecognized and the line silently names no speaker. Only a terminating <c>:</c>
/// outside the styling counts, so a deliberately styled line such as <c>*Alice: hi*</c> does not
/// warn.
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
