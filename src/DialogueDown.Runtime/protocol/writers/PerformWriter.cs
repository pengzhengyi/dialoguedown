using System.Text.Json;
using System.Text.Json.Nodes;
using DialogueDown.Playbook;

namespace DialogueDown.Runtime.Protocol.Writers;

/// <summary>Writes a request to perform an effect using the playbook's command encoding.</summary>
internal sealed class PerformWriter
{
    /// <summary>Creates an independent JSON message containing the effect.</summary>
    /// <param name="perform">The request to write.</param>
    /// <returns>An object such as <c>{"perform":{"kind":"default-command","action":"fade out"}}</c>.</returns>
    public JsonNode Write(Perform perform)
    {
        ArgumentNullException.ThrowIfNull(perform);

        return new JsonObject
        {
            ["perform"] = JsonSerializer.SerializeToNode(perform.Effect, PlaybookJson.Options),
        };
    }
}
