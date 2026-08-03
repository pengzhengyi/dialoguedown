namespace DialogueDown.Graph;

/// <summary>Creates the dialogue-graph builder with its built-in passes in dependency order.</summary>
internal static class DialogueGraphBuilderFactory
{
    public static DialogueGraphBuilder CreateDefault() =>
        new(
            new IndexNodeIdBuilderFactory(),
            [
                new NodeCreationPass(),
                new SuccessionPass(),
            ]);
}
