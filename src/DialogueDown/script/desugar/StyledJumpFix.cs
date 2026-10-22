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
    /// The fix that deletes the delimiters of <paramref name="styleLayers"/> around
    /// <paramref name="styled"/> and writes them around the label's text instead. An empty label
    /// has nothing to style, so for it the fix only deletes them.
    /// </summary>
    /// <param name="styleLayers">The style layers around the styled part, outermost first.</param>
    /// <param name="styled">What the layers wrap: the jump, or its link.</param>
    /// <param name="labelSpan">Where the label's text sits between the brackets.</param>
    public static DiagnosticFix Create(
        IReadOnlyList<StyledText> styleLayers, SourceSpan styled, SourceSpan labelSpan)
    {
        ArgumentNullException.ThrowIfNull(styleLayers);
        if (styleLayers.Count == 0)
        {
            throw new ArgumentException("A styled jump has at least one layer of styling.", nameof(styleLayers));
        }

        var outermost = styleLayers[0].Span;
        var opening = string.Concat(styleLayers.Select(layer => layer.Style.Delimiter()));
        var closing = string.Concat(styleLayers.Reverse().Select(layer => layer.Style.Delimiter()));
        var deleteOpening = new DiagnosticEdit(
            new SourceSpan(outermost.Start, styled.Start - outermost.Start), string.Empty);
        var deleteClosing = new DiagnosticEdit(
            new SourceSpan(styled.End, outermost.End - styled.End), string.Empty);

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
}
