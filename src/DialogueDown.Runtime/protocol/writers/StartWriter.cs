using System.Text.Json.Nodes;

namespace DialogueDown.Runtime.Protocol.Writers;

/// <summary>Writes a start command as its bare protocol name.</summary>
internal sealed class StartWriter
{
    /// <summary>Creates an independent JSON string for the command.</summary>
    /// <param name="start">The command to write.</param>
    /// <returns>The JSON string <c>"start"</c>.</returns>
    public JsonNode Write(Start start)
    {
        ArgumentNullException.ThrowIfNull(start);

        return JsonValue.Create("start");
    }
}
