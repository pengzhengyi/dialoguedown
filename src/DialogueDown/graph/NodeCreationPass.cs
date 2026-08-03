using DialogueDown.Diagnostics;
using DialogueDown.Script.Ast;
using DialogueDown.Script.Semantics;

namespace DialogueDown.Graph;

/// <summary>Creates one node draft per script block and the terminal End node.</summary>
internal sealed class NodeCreationPass : GraphBuildPass
{
    protected override void ApplyCore(
        GraphDraft draft,
        SemanticModel model,
        DiagnosticsContext context)
    {
        NodeId? first = null;
        foreach (var block in model.SceneRoot.DocumentOrder())
        {
            var id = AddBlock(draft, block, model);
            first ??= id;
        }

        var end = draft.AddEnd();
        draft.Entry = first ?? end;
        draft.End = end;
    }

    private static NodeId AddBlock(
        GraphDraft draft, ScriptBlock block, SemanticModel model) => block switch
    {
        Line line => AddLine(draft, line, model),
        _ => throw new NotSupportedException(
            $"The dialogue graph builder does not handle {block.GetType().Name}."),
    };

    private static NodeId AddLine(GraphDraft draft, Line line, SemanticModel model)
    {
        var speaker = model.Speakers.Resolve(line.Speaker!);
        return draft.AddBlock(line, id => new LineNodeDraft(id, speaker, line.Speech));
    }
}
