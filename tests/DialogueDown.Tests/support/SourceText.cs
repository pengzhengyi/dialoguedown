using DialogueDown.Common;
using DialogueDown.Diagnostics;

namespace DialogueDown.Tests.Support;

/// <summary>
/// Reads the text a span covers and the text a fix leaves, so a test can say what a node or report
/// points at and what its fix writes.
/// </summary>
internal static class SourceText
{
    /// <summary>The text <paramref name="span"/> covers in <paramref name="source"/>.</summary>
    /// <param name="source">The script the span was taken from.</param>
    /// <param name="span">Where the text sits.</param>
    /// <returns>The covered text; empty for an empty span.</returns>
    public static string At(string source, SourceSpan span) => source.Substring(span.Start, span.Length);

    /// <summary>
    /// <paramref name="source"/> with every edit of <paramref name="fix"/> applied against the
    /// original offsets, as a fix is applied to a script: <c>**=&gt; [Go](#m)**</c> with the
    /// styled-jump fix becomes <c>=&gt; [**Go**](#m)</c>.
    /// </summary>
    public static string WithFix(string source, DiagnosticFix fix) => WithFixes(source, [fix]);

    /// <summary>
    /// <paramref name="source"/> with every edit of every fix in <paramref name="fixes"/> applied
    /// together against the original offsets, as the fixes of several diagnostics are applied to
    /// one script. The fixes must not overlap.
    /// </summary>
    public static string WithFixes(string source, IEnumerable<DiagnosticFix> fixes) =>
        fixes
            .SelectMany(fix => fix.Edits)
            .OrderByDescending(edit => edit.Span.Start)
            .ThenByDescending(edit => edit.Span.End)
            .Aggregate(source, (text, edit) =>
                string.Concat(text[..edit.Span.Start], edit.NewText, text[edit.Span.End..]));
}
