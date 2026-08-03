using DialogueDown.Graph;
using DialogueDown.Tests.Support;
using static DialogueDown.Tests.Support.GraphDraftFactory;

namespace DialogueDown.Tests.Graph;

public sealed class NodeCreationPassTests
{
    private readonly NodeCreationPass _pass = new();

    [Fact]
    public void Apply_EmptyDocument_CreatesEndAsEntry()
    {
        var model = Pipeline.UntilAnalyzed("");
        var draft = Draft();

        _pass.Apply(draft, model, DiagnosticsContextFactory.Context(""));
        var graph = draft.Freeze();

        Assert.Equal(graph.Entry, graph.End);
        Assert.IsType<EndNode>(graph.Node(graph.End));
    }

    [Fact]
    public void Apply_Line_CreatesItsPayloadWithoutEdges_AndTheEndNode()
    {
        const string Source = "Alice: Hi.";
        var model = Pipeline.UntilAnalyzed(Source);
        var draft = Draft();

        _pass.Apply(draft, model, DiagnosticsContextFactory.Context(Source));
        var graph = draft.Freeze();

        var line = Assert.IsType<LineNode>(graph.Node(graph.Entry));
        Assert.Equal("Alice", line.Speaker.Name);
        Assert.NotEmpty(line.Speech);
        Assert.Empty(line.Out);
        Assert.IsType<EndNode>(graph.Node(graph.End));
    }

}
