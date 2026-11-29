using DialogueDown.Common;
using DialogueDown.Markdown;

namespace DialogueDown.Script.Transpiler.Builders;

/// <summary>
/// Quoted speech: a speech whose prose begins and ends with an unescaped delimiter pair is that
/// speech without the pair. <c>Alice: " Hello"</c> says <c> Hello</c>: the colon rule consumes
/// the whitespace after the colon, so the pair is what puts a space back at the front.
/// </summary>
/// <remarks>
/// The pair is a delimiter, not content: whether quotation marks are shown is the host's choice.
/// The test is deliberately narrow — an enclosing pair is stripped only when the prose's first
/// character opens it, the prose's last character closes it, and no other unescaped delimiter
/// character stands between them — so a speech quoting another speaker, like
/// <c>"Yes," he said, "no."</c>, keeps its quotes as punctuation.
/// </remarks>
internal static class SpeechQuoting
{
    /// <summary>
    /// The same speech with an enclosing delimiter pair removed, or the same inlines when no pair
    /// encloses it. The prose's two edge characters are clipped from the inlines that hold them,
    /// with both spans narrowed and the escape flag carried; an inline the clip empties is dropped.
    /// </summary>
    /// <param name="inlines">A line's speech as it stands after the leading readers.</param>
    /// <returns>The speech to build fragments from.</returns>
    public static IReadOnlyList<MarkdownInline> Strip(IReadOnlyList<MarkdownInline> inlines)
    {
        // The prose is the top-level text: emphasis children, labels, alts, code spans, and
        // breaks are opaque to both the enclosure test and the interior count.
        var prose = inlines.OfType<TextInline>().ToList();
        if (prose.Count == 0 || !TryMatch(prose, out var first, out var last))
        {
            return inlines;
        }

        return Clip(inlines, first, last);
    }

    /// <summary>Whether an unescaped pair encloses the prose, reporting the inlines holding it.</summary>
    private static bool TryMatch(
        List<TextInline> prose, out TextInline first, out TextInline last)
    {
        first = prose[0];
        last = prose[^1];
        var pair = MatchEdges(first, last);
        return pair is not null && !HasInteriorDelimiter(prose, pair);
    }

    /// <summary>The pair the prose's edges open and close, or null when none does.</summary>
    private static SpeechDelimiterPair? MatchEdges(TextInline first, TextInline last)
    {
        if (IsEscapedEdge(first, last) || !HasTwoCharacters(first, last))
        {
            return null;
        }

        foreach (var pair in SpeechDelimiters.Pairs)
        {
            if (first.Text[0] == pair.Open && last.Text[^1] == pair.Close)
            {
                return pair;
            }
        }

        return null;
    }

    /// <summary>
    /// Whether either edge quote is escaped and so literal: `\"Hi\"` is a speech of "Hi", and a
    /// quote is escaped exactly when it is an inline's first character and the front end marked
    /// that character escaped.
    /// </summary>
    private static bool IsEscapedEdge(TextInline first, TextInline last) =>
        first.IsFirstCharacterEscaped
        || (!ReferenceEquals(first, last)
            && last.Text.Length == 1
            && last.IsFirstCharacterEscaped);

    /// <summary>Whether the prose holds the two characters a pair needs: a lone quote has no second edge.</summary>
    private static bool HasTwoCharacters(TextInline first, TextInline last) =>
        !ReferenceEquals(first, last) || first.Text.Length >= 2;

    /// <summary>
    /// Whether any unescaped delimiter character stands between the pair's edges, which is what
    /// keeps `"Yes," he said, "no."` as written.
    /// </summary>
    private static bool HasInteriorDelimiter(
        List<TextInline> prose, SpeechDelimiterPair pair)
    {
        for (var index = 0; index < prose.Count; index++)
        {
            var text = prose[index].Text;
            var start = index == 0 ? 1 : 0;
            var end = index == prose.Count - 1 ? text.Length - 1 : text.Length;
            for (var at = start; at < end; at++)
            {
                if (text[at] != pair.Open && text[at] != pair.Close)
                {
                    continue;
                }
                if (at == 0 && prose[index].IsFirstCharacterEscaped)
                {
                    continue;
                }
                return true;
            }
        }

        return false;
    }

    /// <summary>The speech with the two edge characters clipped and the emptied edge inlines dropped.</summary>
    private static List<MarkdownInline> Clip(
        IReadOnlyList<MarkdownInline> inlines, TextInline first, TextInline last)
    {
        var clipped = new List<MarkdownInline>(inlines.Count);
        foreach (var inline in inlines)
        {
            if (inline is not TextInline text
                || (!ReferenceEquals(text, first) && !ReferenceEquals(text, last)))
            {
                clipped.Add(inline);
                continue;
            }

            var rebuild = ClipEdges(
                text,
                trimStart: ReferenceEquals(text, first),
                trimEnd: ReferenceEquals(text, last));
            if (rebuild is not null)
            {
                clipped.Add(rebuild);
            }
        }

        return clipped;
    }

    /// <summary>One edge inline's remaining text, or null when the clip emptied it.</summary>
    private static TextInline? ClipEdges(TextInline text, bool trimStart, bool trimEnd)
    {
        var start = trimStart ? 1 : 0;
        var trims = (trimStart ? 1 : 0) + (trimEnd ? 1 : 0);
        var length = text.Text.Length - trims;
        if (length <= 0)
        {
            return null;
        }

        // Both spans shrink by the same count, so a fragment still points at the characters the
        // writer wrote; the raw span keeps the backslash its content starts past. The flag is
        // carried, because the trailing inline keeps its escaped first character (`"\#tag"` clips
        // to `#tag`, which is literal only while the flag survives).
        return new TextInline(
            text.Text.Substring(start, length),
            new SourceSpan(text.Span.Start + start, text.Span.Length - trims),
            new SourceSpan(text.ContentSpan.Start + start, text.ContentSpan.Length - trims),
            text.IsFirstCharacterEscaped);
    }
}
