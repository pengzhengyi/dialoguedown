using System.Text.Json;
using System.Text.Json.Nodes;

namespace DialogueDown.Runtime.Protocol.Readers;

/// <summary>Reads <c>next</c>, which carries nothing.</summary>
internal sealed class NextReader : ICommandReader
{
    /// <inheritdoc/>
    public string Key => "next";

    /// <inheritdoc/>
    public Command Read(JsonNode? payload) =>
        payload is null
            ? new Next()
            : throw new JsonException("A next send carries nothing.");
}
