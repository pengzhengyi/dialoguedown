using DialogueDown.Graph;
using DialogueDown.Tests.Support;
using NSubstitute;

namespace DialogueDown.Tests.Graph;

public sealed class DialogueGraphBuilderTests
{
    private readonly DialogueGraphBuilder _builder = DialogueGraphBuilderFactory.CreateDefault();

    [Fact]
    public void Constructor_NullIdBuilderFactory_Throws() =>
        Assert.Throws<ArgumentNullException>(() => new DialogueGraphBuilder(null!, []));

    [Fact]
    public void Constructor_NullPasses_Throws() =>
        Assert.Throws<ArgumentNullException>(
            () => new DialogueGraphBuilder(new IndexNodeIdBuilderFactory(), null!));

    [Fact]
    public void Build_NullModel_Throws() =>
        Assert.Throws<ArgumentNullException>(
            () => _builder.Build(null!, DiagnosticsContextFactory.Context("")));

    [Fact]
    public void Build_NullContext_Throws() =>
        Assert.Throws<ArgumentNullException>(() => _builder.Build(Pipeline.UntilAnalyzed(""), null!));

    [Fact]
    public void Build_EmptyDocument_EntryIsTheEndNode()
    {
        var graph = Build("");

        Assert.IsType<EndNode>(graph.Node(graph.Entry));
        Assert.Equal(graph.Entry, graph.End);
    }

    [Fact]
    public void Build_SingleLine_EntersALineNode()
    {
        var graph = Build("Alice: Hi.");

        Assert.IsType<LineNode>(graph.Node(graph.Entry));
    }

    [Fact]
    public void Build_SingleLine_FallsThroughToEnd()
    {
        var graph = Build("Alice: Hi.");

        var line = Assert.IsType<LineNode>(graph.Node(graph.Entry));
        var succession = Assert.IsType<Succession>(Assert.Single(line.Out));
        Assert.Equal(graph.End, succession.Target);
        Assert.IsType<EndNode>(graph.Node(succession.Target));
    }

    [Fact]
    public void Build_SingleLine_ResolvesTheSpeakerAndKeepsTheSpeech()
    {
        var graph = Build("Alice: Hi.");

        var line = Assert.IsType<LineNode>(graph.Node(graph.Entry));
        Assert.Equal("Alice", line.Speaker.Name);
        Assert.NotEmpty(line.Speech);
    }

    [Fact]
    public void Build_RunsPassesInOrder_OnTheSameDraft()
    {
        var first = Substitute.For<IGraphBuildPass>();
        var second = Substitute.For<IGraphBuildPass>();
        var model = Pipeline.UntilAnalyzed("");
        var context = DiagnosticsContextFactory.Context("");
        GraphDraft? shared = null;
        first.When(pass => pass.Apply(Arg.Any<GraphDraft>(), model, context))
            .Do(call =>
            {
                var draft = Assert.IsType<GraphDraft>(call[0]);
                shared = draft;
                var end = draft.AddEnd();
                draft.Entry = end;
                draft.End = end;
            });
        second.When(pass => pass.Apply(Arg.Any<GraphDraft>(), model, context))
            .Do(call => Assert.Same(shared, call.Arg<GraphDraft>()));
        var builder = new DialogueGraphBuilder(
            new IndexNodeIdBuilderFactory(),
            [first, second]);

        builder.Build(model, context);

        Received.InOrder(() =>
        {
            first.Apply(Arg.Any<GraphDraft>(), model, context);
            second.Apply(Arg.Any<GraphDraft>(), model, context);
        });
    }

    private DialogueGraph Build(string source) =>
        _builder.Build(Pipeline.UntilAnalyzed(source), DiagnosticsContextFactory.Context(source));
}
