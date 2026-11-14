using System.Text.Json;

namespace DialogueDown.Runtime.Protocol;

/// <summary>The JSON form of messages exchanged with a driver.</summary>
public static class ProtocolJson
{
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
            return message.GetString() switch
            {
                "start" => new Start(),
                "next" => new Next(),
                "done" => new Done(),
                "describe" => throw new NotSupportedException(
                    "The 'describe' command is defined but is not supported."),
                var name => throw new JsonException(
                    $"'{name}' is not a bare command in this protocol."),
            };
        }

        if (message.ValueKind == JsonValueKind.Object
            && message.EnumerateObject().Count() == 1
            && message.TryGetProperty("start", out var anchor)
            && anchor.ValueKind == JsonValueKind.String)
        {
            throw new NotSupportedException("The 'start' command with an anchor is not supported.");
        }

        throw new JsonException(
            $"Expected a bare command name such as \"next\"; received {message.GetRawText()}.");
    }
}
