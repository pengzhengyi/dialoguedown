using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Nodes;
using DialogueDown.Conformance;
using DialogueDown.Runtime.Protocol;
using DialogueDown.Runtime.Protocol.Readers;
using DialogueDown.Runtime.Tests.Conformance.Readers;

namespace DialogueDown.Runtime.Tests.Conformance;

/// <summary>Reads what a session sends.</summary>
/// <remarks>
/// Each command has a reader of its own. <see cref="TryRead"/> answers <see langword="false"/> for
/// a send no reader owns, which the caller reports as not yet playable; a send that names a command
/// but gives it the wrong shape is a fixture bug.
/// </remarks>
internal static class Commands
{
    // Bare and shaped commands share one key space.
    private static readonly IReadOnlyDictionary<string, ICommandReader> _byKey =
        KeyedHandlers.ByKey<ICommandReader>(
            reader => reader.Key,
            new NextReader(),
            new DoneReader(),
            new FailedReader(),
            new SupplyReader(),
            new ChooseReader(),
            new DrawnReader());

    /// <summary>The display name of a send: the command it names, or its message when it names none.</summary>
    /// <param name="send">What the session sends, in the corpus's own words.</param>
    /// <returns>The display name.</returns>
    public static string NameOf(Send send) =>
        TryReadKeyAndPayload(send.Message, out var key, out _) ? key : send.Message.ToJsonString();

    /// <summary>Reads the command a send names.</summary>
    /// <param name="send">What the session sends, in the corpus's own words.</param>
    /// <param name="command">The command, or <see langword="null"/> when no reader owns the send.</param>
    /// <returns><see langword="true"/> when a reader owns the send and the shape it gives it is one it can take.</returns>
    /// <exception cref="InvalidFixtureException">The send gives a command a shape it cannot take.</exception>
    public static bool TryRead(Send send, [NotNullWhen(true)] out Command? command)
    {
        command = null;

        if (!TryReadKeyAndPayload(send.Message, out var key, out var payload))
        {
            return false;
        }

        if (!_byKey.TryGetValue(key, out var reader))
        {
            return false;
        }

        try
        {
            command = reader.Read(payload);
        }
        catch (JsonException error)
        {
            throw new InvalidFixtureException(error.Message, error);
        }

        return true;
    }

    /// <summary>Whether a send is the one that opens the run.</summary>
    /// <param name="send">What the session sends.</param>
    /// <returns><see langword="true"/> when the send opens the run.</returns>
    public static bool IsStart(Send send) =>
        send.Message is JsonObject message && message.ContainsKey("start");

    // A bare command is a string, such as "next"; a shaped one is an object with a single key and
    // its payload, such as { "failed": "the database refused" }. Anything else names no command.
    private static bool TryReadKeyAndPayload(
        JsonNode message,
        [NotNullWhen(true)] out string? key,
        out JsonNode? payload)
    {
        payload = null;

        if (message.GetValueKind() == JsonValueKind.String)
        {
            key = message.GetValue<string>();

            return true;
        }

        if (message is JsonObject { Count: 1 } shaped)
        {
            key = shaped.First().Key;
            payload = shaped.First().Value;

            return true;
        }

        key = null;

        return false;
    }
}
