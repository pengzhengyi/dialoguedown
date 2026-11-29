using System.Text.Json;
using System.Text.Json.Nodes;

namespace DialogueDown.Runtime.Protocol.Writers;

/// <summary>Writes a random choice's shares as a protocol message.</summary>
internal sealed class DrawWriter
{
    /// <summary>Creates an independent JSON message with the shares in order.</summary>
    /// <param name="draw">The request to write.</param>
    /// <returns>An object such as <c>{"draw":[0,30,20]}</c>.</returns>
    public JsonNode Write(Draw draw)
    {
        ArgumentNullException.ThrowIfNull(draw);

        return new JsonObject
        {
            ["draw"] = JsonSerializer.SerializeToNode(draw.Shares),
        };
    }
}
