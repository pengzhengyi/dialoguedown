using System.Text.Json;
using System.Text.Json.Nodes;

namespace DialogueDown.Runtime.Protocol.Writers;

/// <summary>Writes the host's draw as a protocol message.</summary>
internal sealed class DrawnWriter
{
    /// <summary>Creates an independent JSON message preserving the number drawn.</summary>
    /// <param name="drawn">The command to write.</param>
    /// <returns>An object such as <c>{"drawn":0.42}</c>.</returns>
    /// <exception cref="JsonException">The draw is NaN or infinity.</exception>
    public JsonNode Write(Drawn drawn)
    {
        ArgumentNullException.ThrowIfNull(drawn);

        if (!double.IsFinite(drawn.Value))
        {
            throw new JsonException(
                $"The 'drawn' command cannot be written as JSON: its value {drawn.Value} is not finite.");
        }

        return new JsonObject
        {
            ["drawn"] = drawn.Value,
        };
    }
}
