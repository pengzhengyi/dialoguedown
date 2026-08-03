using DialogueDown.Graph;
using DialogueDown.Tests.Support;
using static DialogueDown.Tests.Support.DialogueAstAssert;
using static DialogueDown.Tests.Support.GraphDraftFactory;
using static DialogueDown.Tests.Support.SpeakerSymbolAssert;

namespace DialogueDown.Tests.Graph;

public sealed class GraphDraftTests
{
    [Fact]
    public void Constructor_NullIdBuilder_Throws() =>
        Assert.Throws<ArgumentNullException>(() => new GraphDraft(null!));

    [Fact]
    public void Freeze_EntryNotSet_Throws()
    {
        var draft = Draft();
        draft.End = draft.AddEnd();

        Assert.Throws<InvalidOperationException>(() => draft.Freeze());
    }

    [Fact]
    public void Freeze_EndNotSet_Throws()
    {
        var draft = Draft();
        draft.Entry = draft.AddEnd();

        Assert.Throws<InvalidOperationException>(() => draft.Freeze());
    }

    [Fact]
    public void Freeze_EntryDoesNotIdentifyANode_Throws()
    {
        var draft = MinimalDraft();
        draft.Entry = new NodeId(99);

        Assert.Throws<InvalidOperationException>(() => draft.Freeze());
    }

    [Fact]
    public void Freeze_EdgeTargetDoesNotIdentifyANode_Throws()
    {
        var line = AssertSingleLine(Pipeline.Blocks("Alice: a", out var model));
        var draft = Draft();
        var lineId = draft.AddBlock(
            line,
            id => new LineNodeDraft(
                id, AssertHasSpeaker(model, line.Speaker!, "Alice"), line.Speech));
        var end = draft.AddEnd();
        draft.Entry = lineId;
        draft.End = end;
        draft.AddEdge(lineId, new Succession(new NodeId(99)));

        Assert.Throws<InvalidOperationException>(() => draft.Freeze());
    }

    [Fact]
    public void Freeze_ValidDraft_ReturnsTheImmutableGraph_AndFreezesTheDraft()
    {
        var draft = MinimalDraft();

        var graph = draft.Freeze();

        Assert.Equal(graph.Entry, graph.End);
        Assert.IsType<EndNode>(graph.Node(graph.End));
        Assert.Throws<InvalidOperationException>(
            () => draft.Entry = graph.Entry);
    }

    private static GraphDraft MinimalDraft()
    {
        var draft = Draft();
        var end = draft.AddEnd();
        draft.Entry = end;
        draft.End = end;
        return draft;
    }
}
