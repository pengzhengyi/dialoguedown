using System.Text.Json;
using System.Text.Json.Nodes;
using DialogueDown.Runtime.Protocol.Readers;

namespace DialogueDown.Runtime.Protocol;

/// <summary>The JSON form of messages exchanged with a driver.</summary>
public static class ProtocolJson
{
    private static readonly IReadOnlyDictionary<string, ICommandReader> _byKey =
        KeyedHandlers.ByKey<ICommandReader>(
            reader => reader.Key,
            new StartReader(),
            new NextReader(),
            new DoneReader(),
            new DescribeReader());

    /// <summary>Reads a bare command name from JSON.</summary>
    /// <param name="json">A JSON string such as <c>"next"</c>.</param>
    /// <returns>The command the name identifies.</returns>
    /// <exception cref="JsonException">The input is malformed or is not a bare command.</exception>
    /// <exception cref="NotSupportedException">The message is defined but is not supported.</exception>
    public static Command ReadCommand(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        using var document = JsonDocument.Parse(json);
        var message = document.RootElement;

        if (message.ValueKind == JsonValueKind.String)
        {
            return ReadNamed(message.GetString()!, payload: null);
        }

        if (message.ValueKind == JsonValueKind.Object
            && message.EnumerateObject().Count() == 1)
        {
            var property = message.EnumerateObject().Single();
            if (property.Value.ValueKind != JsonValueKind.Null)
            {
                return ReadNamed(property.Name, property.Value.Deserialize<JsonNode>());
            }
        }

        throw new JsonException(
            $"Expected a bare command name such as \"next\"; received {message.GetRawText()}.");
    }

    private static Command ReadNamed(string key, JsonNode? payload)
    {
        if (!_byKey.TryGetValue(key, out var reader))
        {
            throw new JsonException($"'{key}' is not a command in this protocol.");
        }

        return reader.Read(payload);
    }
}
