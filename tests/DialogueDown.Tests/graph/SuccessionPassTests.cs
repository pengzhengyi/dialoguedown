using DialogueDown.Graph;
using DialogueDown.Tests.Support;
using static DialogueDown.Tests.Support.GraphDraftFactory;

namespace DialogueDown.Tests.Graph;

public sealed class SuccessionPassTests
{
    [Fact]
    public void Apply_Lines_ConnectsEachToTheNext_AndTheLastToEnd()
    {
        const string Source = "Alice: a\n\nBob: b";
        var model = Pipeline.UntilAnalyzed(Source);
        var context = DiagnosticsContextFactory.Context(Source);
        var draft = Draft();
        new NodeCreationPass().Apply(draft, model, context);

        new SuccessionPass().Apply(draft, model, context);
        var graph = draft.Freeze();

        var first = Assert.IsType<LineNode>(graph.Node(graph.Entry));
        var firstEdge = Assert.IsType<Succession>(Assert.Single(first.Out));
        var second = Assert.IsType<LineNode>(graph.Node(firstEdge.Target));
        var secondEdge = Assert.IsType<Succession>(Assert.Single(second.Out));
        Assert.Equal(graph.End, secondEdge.Target);
    }
}
