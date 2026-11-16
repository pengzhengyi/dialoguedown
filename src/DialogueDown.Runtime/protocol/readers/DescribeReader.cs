using System.Text.Json;
using System.Text.Json.Nodes;

namespace DialogueDown.Runtime.Protocol.Readers;

/// <summary>Recognizes <c>"describe"</c> as a command this runtime does not support.</summary>
internal sealed class DescribeReader : ICommandReader
{
    /// <inheritdoc/>
    public string Key => "describe";

    /// <inheritdoc/>
    public Command Read(JsonNode? payload) =>
        payload is null
            ? throw new NotSupportedException("The 'describe' command is defined but is not supported.")
            : throw new JsonException("A describe send carries nothing.");
}
