using System.Text.Json.Nodes;

namespace DialogueDown.Runtime.Protocol.Writers;

/// <summary>Writes a chosen option's index as a protocol message.</summary>
internal sealed class ChooseWriter
{
    /// <summary>Creates an independent JSON message preserving the option index.</summary>
    /// <param name="choose">The command to write.</param>
    /// <returns>An object such as <c>{"choose":0}</c>.</returns>
    public JsonNode Write(Choose choose)
    {
        ArgumentNullException.ThrowIfNull(choose);

        return new JsonObject
        {
            ["choose"] = choose.Index,
        };
    }
}
