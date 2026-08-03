using DialogueDown.Script.Ast;

namespace DialogueDown.Graph;

/// <summary>
/// Assigns sequential node ids as blocks are added. Blocks are keyed by reference, so two blocks
/// with identical content stay distinct.
/// </summary>
internal sealed class IndexNodeIdBuilder : INodeIdBuilder
{
    private readonly Dictionary<ScriptBlock, NodeId> _byBlock =
        new(ReferenceEqualityComparer.Instance);
    private NodeIdMap? _frozen;
    private NodeId? _end;
    private int _next;

    public NodeId Add(ScriptBlock block)
    {
        ArgumentNullException.ThrowIfNull(block);
        EnsureMutable();

        if (!_byBlock.TryGetValue(block, out var id))
        {
            id = Next();
            _byBlock.Add(block, id);
        }

        return id;
    }

    public NodeId AddEnd()
    {
        EnsureMutable();
        return _end ??= Next();
    }

    public NodeId Of(ScriptBlock block)
    {
        ArgumentNullException.ThrowIfNull(block);
        return _byBlock.TryGetValue(block, out var id)
            ? id
            : throw new ArgumentException(
                "This block has not been assigned a graph node id.", nameof(block));
    }

    public NodeIdMap Freeze()
    {
        if (_frozen is not null)
        {
            return _frozen;
        }

        var end = _end ?? throw new InvalidOperationException(
            "The End node must be assigned before node ids can be frozen.");
        _frozen = new NodeIdMap(
            new Dictionary<ScriptBlock, NodeId>(_byBlock, ReferenceEqualityComparer.Instance),
            end);
        return _frozen;
    }

    private NodeId Next() => new(_next++);

    private void EnsureMutable()
    {
        if (_frozen is not null)
        {
            throw new InvalidOperationException("Node ids have already been frozen.");
        }
    }
}
