using DialogueDown.Graph;

namespace DialogueDown.Tests.Graph;

public sealed class EndNodeDraftTests
{
    [Fact]
    public void Freeze_NoEdges_CreatesTheEndNode()
    {
        var draft = new EndNodeDraft(new NodeId(0));

        Assert.IsType<EndNode>(draft.Freeze());
    }

    [Fact]
    public void Freeze_OutgoingEdge_Throws()
    {
        var draft = new EndNodeDraft(new NodeId(0));
        draft.AddEdge(new Succession(new NodeId(1)));

        Assert.Throws<InvalidOperationException>(() => draft.Freeze());
    }
}
