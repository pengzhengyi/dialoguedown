using DialogueDown.Common;
using MarkdigLinkInline = Markdig.Syntax.Inlines.LinkInline;

namespace DialogueDown.Markdown;

/// <summary>
/// Finds where a link's label sits in the source: the text between its brackets, without
/// whitespace at either edge. In <c>[ Go ](#m)</c> it is <c>Go</c>; in <c>[](#m)</c> it is the
/// empty span right after <c>[</c>.
/// </summary>
internal static class MarkdigLinkLabel
{
    /// <summary>
    /// The label's span, or <see langword="null"/> for a reference link such as
    /// <c>[Go][ref]</c>, whose target is written in a separate definition.
    /// </summary>
    /// <remarks>
    /// The label runs from the start of its first inline to the end of its last, which holds
    /// even when the label contains brackets or a code span, as in <c>[a `]` b](#m)</c>.
    /// </remarks>
    public static SourceSpan? SpanOf(string source, MarkdigLinkInline link)
    {
        if (link.Reference is not null)
        {
            return null;
        }

        if (link.FirstChild is null)
        {
            return SourceSpan.EmptyAt(link.Span.Start + 1);
        }

        return SourceSpan
            .Covering(link.FirstChild.Span.ToSourceSpan(), link.LastChild!.Span.ToSourceSpan())
            .TrimWhitespace(source);
    }
}
