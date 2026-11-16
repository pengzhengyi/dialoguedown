using System.Text.Json;
using System.Text.Json.Nodes;

namespace DialogueDown.Runtime.Protocol.Readers;

/// <summary>Reads <c>"start"</c>; an anchor names a start this runtime does not support.</summary>
internal sealed class StartReader : ICommandReader
{
    /// <inheritdoc/>
    public string Key => "start";

    /// <inheritdoc/>
    public Command Read(JsonNode? payload)
    {
        if (payload is null)
        {
            return new Start();
        }

        if (payload.GetValueKind() == JsonValueKind.String)
        {
            throw new NotSupportedException("The 'start' command with an anchor is not supported.");
        }

        throw new JsonException("A start is a bare name or carries an anchor as a string.");
    }
}
