using System.Text.Json.Nodes;

namespace DialogueDown.Runtime.Protocol.Writers;

/// <summary>Writes a done command as its bare protocol name.</summary>
internal sealed class DoneWriter
{
    /// <summary>Creates an independent JSON string for the command.</summary>
    /// <param name="done">The command to write.</param>
    /// <returns>The JSON string <c>"done"</c>.</returns>
    public JsonNode Write(Done done)
    {
        ArgumentNullException.ThrowIfNull(done);

        return JsonValue.Create("done");
    }
}
