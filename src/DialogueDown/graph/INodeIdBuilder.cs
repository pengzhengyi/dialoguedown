using DialogueDown.Script.Ast;

namespace DialogueDown.Graph;

/// <summary>
/// Incrementally assigns and memorizes graph node ids for one graph build. The strategy freezes
/// into a <see cref="NodeIdMap"/> after all blocks and the End node have been registered.
/// </summary>
internal interface INodeIdBuilder
{
    /// <summary>Returns the memorized id for <paramref name="block"/>, assigning one if needed.</summary>
    NodeId Add(ScriptBlock block);

    /// <summary>Assigns and returns the terminal End node's id.</summary>
    NodeId AddEnd();

    /// <summary>The id already assigned to <paramref name="block"/>.</summary>
    NodeId Of(ScriptBlock block);

    /// <summary>Freezes the assignments; subsequent additions are invalid.</summary>
    NodeIdMap Freeze();
}
