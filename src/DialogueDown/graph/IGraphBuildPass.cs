using DialogueDown.Diagnostics;
using DialogueDown.Script.Semantics;

namespace DialogueDown.Graph;

/// <summary>
/// One construction pass over a graph draft. Passes run in dependency order and each owns one
/// graph concern, such as node creation or succession edges.
/// </summary>
internal interface IGraphBuildPass
{
    /// <summary>Applies this pass to <paramref name="draft"/>.</summary>
    void Apply(GraphDraft draft, SemanticModel model, DiagnosticsContext context);
}
