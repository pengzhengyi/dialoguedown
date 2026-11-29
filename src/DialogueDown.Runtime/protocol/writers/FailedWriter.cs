using System.Text.Json.Nodes;

namespace DialogueDown.Runtime.Protocol.Writers;

/// <summary>Writes the host's explanation of a failed effect as a protocol message.</summary>
internal sealed class FailedWriter
{
    /// <summary>Creates an independent JSON message preserving the host's words.</summary>
    /// <param name="failed">The command to write.</param>
    /// <returns>An object such as <c>{"failed":"The door is jammed."}</c>.</returns>
    public JsonNode Write(Failed failed)
    {
        ArgumentNullException.ThrowIfNull(failed);

        return new JsonObject
        {
            ["failed"] = failed.Explanation,
        };
    }
}
