using DialogueDown.Common;
using DialogueDown.Diagnostics;
using DialogueDown.Script.Ast;

namespace DialogueDown.Script.Desugar;

/// <summary>
/// Builds the fix for a styled jump: it moves the styling written around a jump, or around its
/// link, into the jump's label.
/// </summary>
/// <remarks>
/// <code>
/// **=> [Go](#m)**      becomes   => [**Go**](#m)
/// => ***[Go](#m)***    becomes   => [***Go***](#m)
/// </code>
/// The fix writes each layer's canonical delimiter, so <c>_x_</c> comes back as <c>*x*</c>, which
/// renders the same.
/// </remarks>
internal static class StyledJumpFix
{
    public const string FixTitle = "Move the styling into the label";

    /// <summary>
    /// The fix that deletes the delimiters written between <paramref name="styling"/> and
    /// <paramref name="styled"/> and writes <paramref name="styles"/> around the label's text
    /// instead. An empty label has nothing to style, so for it the fix only deletes them.
    /// </summary>
    /// <param name="styles">The style of each layer around the styled part, outermost first.</param>
    /// <param name="styling">The outermost layer, delimiters included: all of <c>***=&gt; [Go](#m)***</c>.</param>
    /// <param name="styled">What the layers wrap: the jump, or its link.</param>
    /// <param name="labelSpan">Where the label's text sits between the brackets.</param>
    /// <exception cref="ArgumentException">
    /// There are no styles, or the spans do not nest: the styling holds the styled part, which
    /// holds the label.
    /// </exception>
    public static DiagnosticFix Create(
        IReadOnlyList<SpeechStyle> styles, SourceSpan styling, SourceSpan styled, SourceSpan labelSpan)
    {
        ArgumentNullException.ThrowIfNull(styles);
        if (styles.Count == 0)
        {
            throw new ArgumentException("A styled jump has at least one layer of styling.", nameof(styles));
        }

        AssertWithin(styled, styling, nameof(styled));
        AssertWithin(labelSpan, styled, nameof(labelSpan));

        var opening = string.Concat(styles.Select(style => style.Delimiter()));
        var closing = string.Concat(styles.Reverse().Select(style => style.Delimiter()));
        var deleteOpening = new DiagnosticEdit(
            new SourceSpan(styling.Start, styled.Start - styling.Start), string.Empty);
        var deleteClosing = new DiagnosticEdit(
            new SourceSpan(styled.End, styling.End - styled.End), string.Empty);

        IReadOnlyList<DiagnosticEdit> edits = labelSpan.IsEmpty
            ? [deleteOpening, deleteClosing]
            :
            [
                deleteOpening,
                new DiagnosticEdit(SourceSpan.EmptyAt(labelSpan.Start), opening),
                new DiagnosticEdit(SourceSpan.EmptyAt(labelSpan.End), closing),
                deleteClosing,
            ];
        return new DiagnosticFix(FixTitle, edits);
    }

    private static void AssertWithin(SourceSpan inner, SourceSpan outer, string paramName)
    {
        if (!outer.Contains(inner))
        {
            throw new ArgumentException(
                $"The span {inner} must lie within {outer}; were the spans passed in the wrong order?",
                paramName);
        }
    }
}
