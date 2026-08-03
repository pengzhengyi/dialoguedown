using DialogueDown.Script.Ast;

namespace DialogueDown.Graph;

/// <summary>
/// The dialogue graph under construction. Passes incrementally add node drafts and edges, set
/// the canonical entry and End ids, then <see cref="Freeze"/> validates and creates the immutable
/// <see cref="DialogueGraph"/>.
/// </summary>
internal sealed class GraphDraft
{
    private readonly INodeIdBuilder _idBuilder;
    private readonly List<NodeDraft> _nodes = [];
    private readonly Dictionary<NodeId, NodeDraft> _nodeDraftById = [];
    private NodeId? _entry;
    private NodeId? _end;
    private bool _isFrozen;

    public GraphDraft(INodeIdBuilder idBuilder)
    {
        ArgumentNullException.ThrowIfNull(idBuilder);
        _idBuilder = idBuilder;
    }

    /// <summary>Where a run begins.</summary>
    public NodeId? Entry
    {
        get => _entry;
        set
        {
            EnsureMutable();
            _entry = value;
        }
    }

    /// <summary>The terminal End node.</summary>
    public NodeId? End
    {
        get => _end;
        set
        {
            EnsureMutable();
            _end = value;
        }
    }

    /// <summary>Adds a block node draft and returns its assigned id.</summary>
    public NodeId AddBlock(ScriptBlock block, Func<NodeId, NodeDraft> createDraft)
    {
        ArgumentNullException.ThrowIfNull(block);
        ArgumentNullException.ThrowIfNull(createDraft);
        EnsureMutable();
        var id = _idBuilder.Add(block);
        var node = createDraft(id);
        if (node.Id != id)
        {
            throw new InvalidOperationException(
                "A node draft must use the id assigned to its script block.");
        }

        Add(node);
        return id;
    }

    /// <summary>Adds the terminal End node draft and returns its assigned id.</summary>
    public NodeId AddEnd()
    {
        EnsureMutable();
        var id = _idBuilder.AddEnd();
        Add(new EndNodeDraft(id));
        return id;
    }

    /// <summary>The id assigned to <paramref name="block"/>.</summary>
    public NodeId IdOf(ScriptBlock block) => _idBuilder.Of(block);

    /// <summary>Adds an edge to an existing source node. Targets are validated at freeze time.</summary>
    public void AddEdge(NodeId source, Edge edge)
    {
        EnsureMutable();
        Node(source).AddEdge(edge);
    }

    /// <summary>The draft of the node with the given <paramref name="id"/>.</summary>
    public NodeDraft Node(NodeId id) => _nodeDraftById[id];

    /// <summary>Freezes the drafts into the immutable dialogue graph.</summary>
    public DialogueGraph Freeze()
    {
        EnsureMutable();
        var entry = RequireNode(Entry, nameof(Entry));
        var end = RequireNode(End, nameof(End));
        var ids = _idBuilder.Freeze();
        AssertSingleEnd(end, ids);
        AssertAllEdgeTargetsResolve();

        _isFrozen = true;
        return new DialogueGraph(_nodes.Select(node => node.Freeze()).ToArray(), entry, end);
    }

    private static void AssertSingleEnd(NodeId end, NodeIdMap ids)
    {
        if (ids.End != end)
        {
            throw new InvalidOperationException(
                "The draft's End id must match the node-id builder's End id.");
        }
    }

    private void Add(NodeDraft node)
    {
        _nodes.Add(node);
        _nodeDraftById.Add(node.Id, node);
    }

    private NodeId RequireNode(NodeId? id, string property)
    {
        var value = id ?? throw new InvalidOperationException(
            $"GraphDraft.{property} must be set before the graph can be frozen.");
        if (!_nodeDraftById.ContainsKey(value))
        {
            throw new InvalidOperationException(
                $"GraphDraft.{property} must identify a node in the draft.");
        }

        return value;
    }

    private void AssertAllEdgeTargetsResolve()
    {
        foreach (var edge in _nodes.SelectMany(node => node.Out))
        {
            if (!_nodeDraftById.ContainsKey(edge.Target))
            {
                throw new InvalidOperationException(
                    $"Edge target {edge.Target} does not identify a node in this graph.");
            }
        }
    }

    private void EnsureMutable()
    {
        if (_isFrozen)
        {
            throw new InvalidOperationException("This graph draft has already been frozen.");
        }
    }
}
