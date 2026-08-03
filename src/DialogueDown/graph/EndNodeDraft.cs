namespace DialogueDown.Graph;

/// <summary>The terminal End node under construction.</summary>
internal sealed class EndNodeDraft(NodeId id) : NodeDraft(id)
{
    protected override DialogueNode CreateNode(IReadOnlyList<Edge> edges)
    {
        if (edges.Count > 0)
        {
            throw new InvalidOperationException("The End node cannot have outgoing edges.");
        }

        return new EndNode(Id);
    }
}
