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
/// - **=> [Go to the market](#market)**     reported
/// - => [**Go to the market**](#market)     the label is styled: fine
/// </code>
/// The diagnostic points at the jump itself, not the emphasis around it, since the emphasis can
/// also hold words that are not at fault.
/// </remarks>
internal sealed class StyledJumpRule : DiagnosticRule
{
    protected override DiagnosticDescriptor Descriptor { get; } = DiagnosticCatalog.StyledJump;

    protected override void Analyze(DialogueTreeIndex nodes, Reporter report)
    {
        foreach (var jump in nodes.OfType<Jump>())
        {
            if (nodes.AncestorsOf(jump).Any(node => node is StyledText))
            {
                report(jump.Span);
            }
        }
    }
}
