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
            new FailedReader(),
            new SupplyReader(),
            new ChooseReader(),
            new DrawnReader(),
            new DescribeReader());

    /// <summary>Reads a command from JSON.</summary>
    /// <param name="json">A command name or a single-property object holding its payload.</param>
    /// <returns>The command the message describes.</returns>
    /// <exception cref="JsonException">The input is malformed or does not match a command's JSON form.</exception>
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
            $"Expected a command name or an object holding one non-null payload; received {message.GetRawText()}.");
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
