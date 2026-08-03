using DialogueDown.Diagnostics;
using DialogueDown.Script.Semantics;

namespace DialogueDown.Graph;

/// <summary>
/// Base class for a graph build pass. It guards the shared inputs so a concrete pass implements
/// only its construction concern.
/// </summary>
internal abstract class GraphBuildPass : IGraphBuildPass
{
    public void Apply(GraphDraft draft, SemanticModel model, DiagnosticsContext context)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(context);
        ApplyCore(draft, model, context);
    }

    protected abstract void ApplyCore(
        GraphDraft draft,
        SemanticModel model,
        DiagnosticsContext context);
}
