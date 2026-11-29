using DialogueDown.Diagnostics;
using DialogueDown.Script.Ast;
using DialogueDown.Script.Desugar;

namespace DialogueDown.Script.Validation;

/// <summary>
/// Reports a jump written inside emphasis. Emphasis styles words, and a jump is where the dialogue
/// goes next, so there is nothing for the styling to apply to; the writer meant to style the
/// jump's label, which goes inside the brackets.
/// </summary>
/// <remarks>
/// <code>
/// - **=> [Go to the market](#market)**     reported, fixed to - => [**Go to the market**](#market)
/// - => [**Go to the market**](#market)     the label is styled: fine
/// </code>
/// The diagnostic points at the jump itself, not the emphasis around it, since the emphasis can
/// also hold words that are not at fault. The fix is offered only when moving the styling into
/// the label changes nothing else, so not when the emphasis also holds words, when the label
/// already has one of the styles, or when it would leave a condition leading a choice option.
/// </remarks>
internal sealed class StyledJumpRule : DiagnosticRule
{
    protected override DiagnosticDescriptor Descriptor { get; } = DiagnosticCatalog.StyledJump;

    protected override void Analyze(DialogueTreeIndex nodes, Reporter report)
    {
        foreach (var jump in nodes.OfType<Jump>())
        {
            // The emphasis around the jump, innermost first.
            var layers = nodes.AncestorsOf(jump).TakeWhile(node => node is StyledText).Cast<StyledText>().ToList();
            if (layers.Count > 0)
            {
                report(jump.Span, fixes: FixesFor(nodes, jump, layers));
            }
        }
    }

    private static IReadOnlyList<DiagnosticFix> FixesFor(
        DialogueTreeIndex nodes, Jump jump, IReadOnlyList<StyledText> layers)
    {
        var outermost = layers[^1];
        var styles = layers.Select(layer => layer.Style).Reverse().ToList();
        if (jump.LabelSpan is not { } labelSpan
            || !layers.All(HoldsOnlyOneThing)
            || LabelHasAnyOf(jump, styles)
            || WouldLeadAnOption(nodes, jump, outermost))
        {
            return [];
        }

        return [StyledJumpFix.Create(styles, styling: outermost.Span, styled: jump.Span, labelSpan: labelSpan)];
    }

    private static bool HoldsOnlyOneThing(StyledText layer) =>
        layer.Children.Count(child => child.NonBlank()) == 1;

    // Adding a style the label already has would double its delimiters: *Go* inside * becomes **Go**,
    // which is bold.
    private static bool LabelHasAnyOf(Jump jump, IReadOnlyList<SpeechStyle> styles) =>
        jump.Label
            .SelectMany(fragment => fragment.DescendantsAndSelf())
            .OfType<StyledText>()
            .Any(styled => styles.Contains(styled.Style));

    // Whether the fix would leave the jump's condition at the start of a choice option, where it is
    // read as the option's own condition and guards the whole option instead of only the jump.
    private static bool WouldLeadAnOption(DialogueTreeIndex nodes, Jump jump, StyledText outermost)
    {
        if (!jump.IsConditional())
        {
            return false;
        }

        var line = nodes.AncestorsOf(outermost).First();
        var body = nodes.AncestorsOf(line).FirstOrDefault() switch
        {
            Choice option => option.Body,
            RandomOption option => option.Body,
            _ => [],
        };
        return body is [var first, ..] && ReferenceEquals(first, line) && line.Span.Start == outermost.Span.Start;
    }
}
