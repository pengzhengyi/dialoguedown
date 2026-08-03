using DialogueDown.Diagnostics;
using DialogueDown.Script.Semantics;

namespace DialogueDown.Graph;

/// <summary>Connects every block to the next block in document order, and the last to End.</summary>
internal sealed class SuccessionPass : GraphBuildPass
{
    protected override void ApplyCore(
        GraphDraft draft,
        SemanticModel model,
        DiagnosticsContext context)
    {
        var end = draft.End ?? throw new InvalidOperationException(
            "The End node must be created before succession edges are built.");
        var nodeIds = model.SceneRoot.DocumentOrder().Select(draft.IdOf).ToArray();
        foreach (var (source, target) in nodeIds.Zip(nodeIds.Skip(1).Append(end)))
        {
            draft.AddEdge(source, new Succession(target));
        }
    }
}
