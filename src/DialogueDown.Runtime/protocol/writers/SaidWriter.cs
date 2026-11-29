using System.Text.Json;
using System.Text.Json.Nodes;
using DialogueDown.Playbook;

namespace DialogueDown.Runtime.Protocol.Writers;

/// <summary>Writes a line's opening speech and optional speaker name.</summary>
internal sealed class SaidWriter
{
    /// <summary>Creates an independent JSON message, omitting the anonymous default speaker.</summary>
    /// <param name="said">The opening of the line to write.</param>
    /// <returns>An object such as <c>{"said":{"speaker":"Alice","speech":[]}}</c>.</returns>
    public JsonNode Write(Said said)
    {
        ArgumentNullException.ThrowIfNull(said);

        var payload = new JsonObject();
        if (said.Speaker is { } speaker)
        {
            payload["speaker"] = speaker;
        }

        payload["speech"] = JsonSerializer.SerializeToNode(said.Speech, PlaybookJson.Options);

        return new JsonObject
        {
            ["said"] = payload,
        };
    }
}
