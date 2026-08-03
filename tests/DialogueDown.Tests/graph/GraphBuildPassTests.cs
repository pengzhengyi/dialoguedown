using DialogueDown.Diagnostics;
using DialogueDown.Graph;
using DialogueDown.Script.Semantics;
using DialogueDown.Tests.Support;
using static DialogueDown.Tests.Support.GraphDraftFactory;

namespace DialogueDown.Tests.Graph;

public sealed class GraphBuildPassTests
{
    private readonly RecordingPass _pass = new();

    [Fact]
    public void Apply_NullDraft_Throws() =>
        Assert.Throws<ArgumentNullException>(
            () => _pass.Apply(null!, Pipeline.UntilAnalyzed(""), DiagnosticsContextFactory.Context()));

    [Fact]
    public void Apply_NullModel_Throws() =>
        Assert.Throws<ArgumentNullException>(
            () => _pass.Apply(Draft(), null!, DiagnosticsContextFactory.Context()));

    [Fact]
    public void Apply_NullContext_Throws() =>
        Assert.Throws<ArgumentNullException>(
            () => _pass.Apply(Draft(), Pipeline.UntilAnalyzed(""), null!));

    [Fact]
    public void Apply_ValidInputs_ForwardsThemToTheConcretePass()
    {
        var draft = Draft();
        var model = Pipeline.UntilAnalyzed("");
        var context = DiagnosticsContextFactory.Context();

        _pass.Apply(draft, model, context);

        Assert.Same(draft, _pass.Draft);
        Assert.Same(model, _pass.Model);
        Assert.Same(context, _pass.Context);
    }

    private sealed class RecordingPass : GraphBuildPass
    {
        public GraphDraft? Draft { get; private set; }

        public SemanticModel? Model { get; private set; }

        public DiagnosticsContext? Context { get; private set; }

        protected override void ApplyCore(
            GraphDraft draft,
            SemanticModel model,
            DiagnosticsContext context)
        {
            Draft = draft;
            Model = model;
            Context = context;
        }
    }
}
