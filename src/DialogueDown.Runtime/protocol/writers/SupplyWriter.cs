using System.Text.Json;
using System.Text.Json.Nodes;

namespace DialogueDown.Runtime.Protocol.Writers;

/// <summary>Writes the world's answers as bare JSON values under their keys.</summary>
internal sealed class SupplyWriter
{
    private static readonly JsonSerializerOptions _options =
        new() { Converters = { new AnswerJsonConverter() } };

    /// <summary>Creates an independent JSON message preserving each answer's kind and value.</summary>
    /// <param name="supply">The command to write.</param>
    /// <returns>An object such as <c>{"supply":{"Alice.HasKey":false}}</c>.</returns>
    /// <exception cref="JsonException">An answer cannot be written as JSON.</exception>
    public JsonNode Write(Supply supply)
    {
        ArgumentNullException.ThrowIfNull(supply);

        try
        {
            return new JsonObject
            {
                ["supply"] = JsonSerializer.SerializeToNode(supply.Answers, _options),
            };
        }
        catch (JsonException error)
        {
            throw new JsonException($"The 'supply' command cannot be written as JSON: {error.Message}", error);
        }
    }
}
