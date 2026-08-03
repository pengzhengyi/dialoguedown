namespace DialogueDown.Graph;

/// <summary>
/// Creates a fresh node-id strategy for each graph build, keeping incremental assignment state
/// isolated when the singleton dialogue-graph builder compiles concurrently.
/// </summary>
internal interface INodeIdBuilderFactory
{
    /// <summary>Creates an empty node-id builder for one graph build.</summary>
    INodeIdBuilder Create();
}
