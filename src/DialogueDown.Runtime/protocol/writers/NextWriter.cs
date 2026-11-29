using System.Text.Json.Nodes;

namespace DialogueDown.Runtime.Protocol.Writers;

/// <summary>Writes a next command as its bare protocol name.</summary>
internal sealed class NextWriter
{
    /// <summary>Creates an independent JSON string for the command.</summary>
    /// <param name="next">The command to write.</param>
    /// <returns>The JSON string <c>"next"</c>.</returns>
    public JsonNode Write(Next next)
    {
        ArgumentNullException.ThrowIfNull(next);

        return JsonValue.Create("next");
    }
}
