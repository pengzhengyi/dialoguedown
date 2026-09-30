using System.Text;
using DialogueDown.Common;
using DialogueDown.Markdown;

namespace DialogueDown.Script.Transpiler.Builders;

/// <summary>
/// Locates the leading run a failed speaker peel never reached: the inlines flattened to plain text
/// through a top-level <c>:</c> that would separate a speaker from the speech, plus the span from
/// the line's start to that colon. It serves the two shapes the
/// <see cref="UnrecognizedSpeakerPrefixDetector"/> reports — a styled run at the line's start, and
/// a plain or styled run after a leading game call, link, or image — which differ in where the run
/// starts and what may precede the colon. The detector probes the located text and chooses the
/// diagnostic.
/// </summary>
internal static class SpeakerPrefixCandidateReader
{
    /// <summary>
    /// The run from the line's start to the first top-level colon, but only when styling precedes
    /// that colon — the styled case. A plain run is the normal speaker peel's business, not this
    /// reader's.
    /// </summary>
    public static bool TryReadStyled(
        IReadOnlyList<MarkdownInline> leading, out string text, out SourceSpan span)
    {
        text = string.Empty;
        span = default;

        var flattened = new StringBuilder();
        var sawStyle = false;
        foreach (var inline in leading)
        {
            if (inline.PlainText() is not { } plain)
            {
                return false; // a code span, link, or image — never part of a prefix.
            }

            // Only a colon in a top-level text inline separates a speaker from the speech; one
            // inside styling (a fully styled line) does not, so the styled run must end before
            // the ':'.
            if (inline is TextInline textInline
                && SeparatorColonIndex(textInline) is >= 0 and var colonIndex)
            {
                if (!sawStyle)
                {
                    return false; // an unstyled prefix — recognized by the normal peel, not here.
                }

                flattened.Append(plain, 0, colonIndex + 1);
                text = flattened.ToString();
                span = SourceSpan.Inclusive(
                    leading[0].Span.Start, textInline.ContentSpan.Start + colonIndex);
                return true;
            }

            sawStyle |= inline is EmphasisInline;
            flattened.Append(plain);
        }

        return false;
    }

    /// <summary>
    /// The run after a leading game call, link, or image to the first top-level colon — the case the
    /// peel's first-inline-only read misses. Any styling in the run is incidental, so none is
    /// required.
    /// </summary>
    public static bool TryReadAfterLeadingInline(
        IReadOnlyList<MarkdownInline> leading, out string text, out SourceSpan span)
    {
        text = string.Empty;
        span = default;

        var flattened = new StringBuilder();
        for (var i = 1; i < leading.Count; i++)
        {
            if (leading[i].PlainText() is not { } plain)
            {
                return false; // another code span, link, or image — never part of a prefix.
            }

            if (leading[i] is TextInline textInline
                && SeparatorColonIndex(textInline) is >= 0 and var colonIndex)
            {
                flattened.Append(plain, 0, colonIndex + 1);
                text = flattened.ToString();
                span = SourceSpan.Inclusive(
                    leading[0].Span.Start, textInline.ContentSpan.Start + colonIndex);
                return true;
            }

            flattened.Append(plain);
        }

        return false;
    }

    /// <summary>
    /// The index of the colon that would separate a speaker from the speech, or <c>-1</c> when the
    /// inline holds none. Only the first colon is considered: a colon the author escaped at the
    /// inline's start is literal, so it separates nothing — <c>Alice\: hi</c> stays speech.
    /// </summary>
    private static int SeparatorColonIndex(TextInline text)
    {
        var colonIndex = text.Text.IndexOf(':');
        return text.IsFirstCharacterEscaped && colonIndex == 0 ? -1 : colonIndex;
    }
}
