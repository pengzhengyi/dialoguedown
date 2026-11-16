using System.Text.Json;
using System.Text.Json.Nodes;

namespace DialogueDown.Runtime.Protocol.Readers;

/// <summary>Reads <c>failed</c>, which carries the host's own words.</summary>
internal sealed class FailedReader : ICommandReader
{
    /// <inheritdoc/>
    public string Key => "failed";

    /// <inheritdoc/>
    public Command Read(JsonNode? payload) => new Failed(Words(payload));

    private static string Words(JsonNode? payload) =>
        payload?.GetValueKind() == JsonValueKind.String
        && payload.GetValue<string>() is { Length: > 0 } words
            ? words
            : throw new JsonException("A failed send carries a nonempty explanation, as a string.");
}
