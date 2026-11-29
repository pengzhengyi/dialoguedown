using System.Text.Json;
using System.Text.Json.Nodes;
using DialogueDown.Playbook;

namespace DialogueDown.Runtime.Protocol.Writers;

/// <summary>Writes a menu's ordering, labels, and option availability.</summary>
internal sealed class OfferWriter
{
    /// <summary>Creates an independent JSON message with every option in the order offered.</summary>
    /// <param name="offer">The menu to write.</param>
    /// <returns>An object such as <c>{"offer":{"ordered":false,"options":[]}}</c>.</returns>
    public JsonNode Write(Offer offer)
    {
        ArgumentNullException.ThrowIfNull(offer);

        return new JsonObject
        {
            ["offer"] = new JsonObject
            {
                ["ordered"] = offer.Ordered,
                ["options"] = new JsonArray(offer.Options.Select(WriteOption).ToArray()),
            },
        };
    }

    private static JsonNode WriteOption(OfferedOption option)
    {
        return new JsonObject
        {
            ["label"] = JsonSerializer.SerializeToNode(option.Label, PlaybookJson.Options),
            ["available"] = option.Available,
        };
    }
}
