using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace DialogueDown.Runtime.Protocol.Readers;

/// <summary>Reads <c>supply</c>, which carries what the world answered, by the key it was asked about.</summary>
/// <remarks>
/// A truth is written as <c>true</c> or <c>false</c>, words as a string, and a number as a number,
/// so the kind of answer a message gives is the kind JSON already wrote it as.
/// </remarks>
internal sealed class SupplyReader : ICommandReader
{
    private static readonly JsonSerializerOptions _options =
        new() { Converters = { new AnswerJsonConverter() } };

    /// <inheritdoc/>
    public string Key => "supply";

    /// <inheritdoc/>
    public Command Read(JsonNode? payload) =>
        payload is JsonObject answers
            ? new Supply(answers.ToImmutableDictionary(
                answer => answer.Key,
                answer => ReadAnswer(answer.Key, answer.Value),
                StringComparer.Ordinal))
            : throw new JsonException("A supply send carries what the world answered, by key.");

    private static Answer ReadAnswer(string key, JsonNode? written)
    {
        try
        {
            return written.Deserialize<Answer>(_options)!;
        }
        catch (JsonException error)
        {
            throw new JsonException($"The answer for '{key}' is invalid: {error.Message}", error);
        }
    }
}
