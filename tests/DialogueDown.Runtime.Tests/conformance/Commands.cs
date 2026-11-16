using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Nodes;
using DialogueDown.Conformance;
using DialogueDown.Runtime.Protocol;

namespace DialogueDown.Runtime.Tests.Conformance;

/// <summary>Reads what a session sends.</summary>
/// <remarks>
/// The runtime reads each command. A recognized but unsupported message is not yet playable;
/// an unknown name or an invalid message shape is a fixture bug.
/// </remarks>
internal static class Commands
{
    /// <summary>The display name of a send: the command it names, or its message when it names none.</summary>
    /// <param name="send">What the session sends, in the corpus's own words.</param>
    /// <returns>The display name.</returns>
    public static string NameOf(Send send)
    {
        var message = send.Message;
        if (message.GetValueKind() == JsonValueKind.String)
        {
            return message.GetValue<string>();
        }

        return message is JsonObject { Count: 1 } shaped
            ? shaped.First().Key
            : message.ToJsonString();
    }

    /// <summary>Reads the command a send names.</summary>
    /// <param name="send">What the session sends, in the corpus's own words.</param>
    /// <param name="command">The command, or <see langword="null"/> when the send is not supported.</param>
    /// <returns><see langword="true"/> when the runtime reads the send as a command.</returns>
    /// <exception cref="InvalidFixtureException">The send has an unknown name or an invalid shape.</exception>
    public static bool TryRead(Send send, [NotNullWhen(true)] out Command? command)
    {
        command = null;

        try
        {
            command = ProtocolJson.ReadCommand(send.Message.ToJsonString());
            return true;
        }
        catch (NotSupportedException)
        {
            return false;
        }
        catch (JsonException error)
        {
            throw new InvalidFixtureException(error.Message, error);
        }
    }

    /// <summary>Whether a send is the one that opens the run.</summary>
    /// <param name="send">What the session sends.</param>
    /// <returns><see langword="true"/> when the send opens the run.</returns>
    public static bool IsStart(Send send) => NameOf(send) == "start";
}
