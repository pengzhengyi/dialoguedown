using System.Text.Json.Nodes;

namespace DialogueDown.Runtime.Protocol.Writers;

/// <summary>Writes the end of a run as a protocol message.</summary>
internal sealed class EndedWriter
{
    /// <summary>Creates an independent JSON message with an empty payload.</summary>
    /// <param name="ended">The event to write.</param>
    /// <returns>The object <c>{"ended":{}}</c>.</returns>
    public JsonNode Write(Ended ended)
    {
        ArgumentNullException.ThrowIfNull(ended);

        return new JsonObject
        {
            ["ended"] = new JsonObject(),
        };
    }
}
