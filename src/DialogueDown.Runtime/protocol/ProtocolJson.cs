using System.Text.Json;
using System.Text.Json.Nodes;
using DialogueDown.Runtime.Protocol.Readers;
using DialogueDown.Runtime.Protocol.Writers;
using EventWriter = System.Func<DialogueDown.Runtime.Protocol.Event, System.Text.Json.Nodes.JsonNode>;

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

    private static readonly IReadOnlyDictionary<Type, EventWriter> _eventWritersByType =
        CreateEventWriters();

    /// <summary>Writes an event as JSON without changing it.</summary>
    /// <param name="message">The event to write.</param>
    /// <returns>An independent JSON object, such as <c>{"ended":{}}</c>.</returns>
    /// <exception cref="ArgumentNullException">The event is <see langword="null"/>.</exception>
    /// <exception cref="NotSupportedException">The event type has no protocol writer.</exception>
    public static JsonNode WriteEvent(Event message)
    {
        ArgumentNullException.ThrowIfNull(message);

        var type = message.GetType();
        if (!_eventWritersByType.TryGetValue(type, out var write))
        {
            throw new NotSupportedException($"Event type '{type.Name}' has no protocol writer.");
        }

        return write(message);
    }

    /// <summary>Reads a command from JSON.</summary>
    /// <param name="json">A command name or a single-property object holding its payload.</param>
    /// <returns>The command the message describes.</returns>
    /// <exception cref="JsonException">The input is malformed or does not match a command's JSON form.</exception>
    /// <exception cref="NotSupportedException">The message is defined but is not supported.</exception>
    public static Command ReadCommand(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        using var document = JsonDocument.Parse(json);
        return ReadCommand(document.RootElement);
    }

    /// <summary>Reads a command from an existing JSON node without changing it.</summary>
    /// <param name="json">The message; <see langword="null"/> represents JSON null.</param>
    /// <returns>The command the message describes.</returns>
    /// <exception cref="JsonException">The node cannot represent a valid command message.</exception>
    /// <exception cref="NotSupportedException">The message is defined but is not supported.</exception>
    public static Command ReadCommand(JsonNode? json)
    {
        JsonElement message;
        try
        {
            message = JsonSerializer.SerializeToElement(json);
        }
        catch (Exception error) when (error is ArgumentException or NotSupportedException)
        {
            throw new JsonException($"The message cannot be represented as JSON: {error.Message}", error);
        }

        return ReadCommand(message);
    }

    private static Command ReadCommand(JsonElement message)
    {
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

    private static IReadOnlyDictionary<Type, EventWriter> CreateEventWriters()
    {
        var writers = new Dictionary<Type, EventWriter>();

        Register<Said>(new SaidWriter().Write);
        Register<Continued>(new ContinuedWriter().Write);
        Register<Perform>(new PerformWriter().Write);
        Register<Resolve>(new ResolveWriter().Write);
        Register<Offer>(new OfferWriter().Write);
        Register<Draw>(new DrawWriter().Write);
        Register<Ended>(new EndedWriter().Write);
        Register<Refused>(new RefusedWriter().Write);

        return writers;

        void Register<TEvent>(Func<TEvent, JsonNode> write)
            where TEvent : Event
        {
            writers.Add(typeof(TEvent), message => write((TEvent)message));
        }
    }
}
