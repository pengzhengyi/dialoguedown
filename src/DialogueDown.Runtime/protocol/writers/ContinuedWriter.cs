using System.Text.Json;
using System.Text.Json.Nodes;
using DialogueDown.Playbook;

namespace DialogueDown.Runtime.Protocol.Writers;

/// <summary>Writes the words after a command as structured speech without repeating the speaker.</summary>
internal sealed class ContinuedWriter
{
    /// <summary>Creates an independent JSON message using the playbook's speech encoding.</summary>
    /// <param name="continued">The continuation to write.</param>
    /// <returns>An object such as <c>{"continued":{"speech":[{"kind":"text","text":"Listen."}]}}</c>.</returns>
    public JsonNode Write(Continued continued)
    {
        ArgumentNullException.ThrowIfNull(continued);

        return new JsonObject
        {
            ["continued"] = new JsonObject
            {
                ["speech"] = JsonSerializer.SerializeToNode(continued.Speech, PlaybookJson.Options),
            },
        };
    }
}
