using System.Text.Json.Nodes;

namespace DialogueDown.Runtime.Protocol.Writers;

/// <summary>Writes requested keys under the kind of answer each needs.</summary>
internal sealed class ResolveWriter
{
    /// <summary>Creates an independent JSON message, omitting kinds that request no keys.</summary>
    /// <param name="resolve">The request to write.</param>
    /// <returns>An object such as <c>{"resolve":{"text":["playerName"]}}</c>.</returns>
    public JsonNode Write(Resolve resolve)
    {
        ArgumentNullException.ThrowIfNull(resolve);

        return new JsonObject
        {
            ["resolve"] = new JsonObject()
                .AddKeys("boolean", resolve.BooleanKeys)
                .AddKeys("text", resolve.TextKeys)
                .AddKeys("number", resolve.NumberKeys),
        };
    }
}
