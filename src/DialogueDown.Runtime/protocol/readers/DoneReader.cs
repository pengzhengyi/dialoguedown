using System.Text.Json;
using System.Text.Json.Nodes;

namespace DialogueDown.Runtime.Protocol.Readers;

/// <summary>Reads <c>done</c>, which carries nothing.</summary>
internal sealed class DoneReader : ICommandReader
{
    /// <inheritdoc/>
    public string Key => "done";

    /// <inheritdoc/>
    public Command Read(JsonNode? payload) =>
        payload is null
            ? new Done()
            : throw new JsonException("A done send carries nothing.");
}
