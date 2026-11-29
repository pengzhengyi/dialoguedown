using System.Text.Json.Nodes;

namespace DialogueDown.Runtime.Protocol.Writers;

/// <summary>Writes a refusal's reason and explanation as a protocol message.</summary>
internal sealed class RefusedWriter
{
    /// <summary>Creates an independent JSON message for a refusal.</summary>
    /// <param name="refused">The refusal to write.</param>
    /// <returns>An object such as <c>{"refused":{"reason":"misplaced","explanation":"Wait for an answer."}}</c>.</returns>
    public JsonNode Write(Refused refused)
    {
        ArgumentNullException.ThrowIfNull(refused);

        return new JsonObject
        {
            ["refused"] = new JsonObject
            {
                ["reason"] = refused.Reason.Name(),
                ["explanation"] = refused.Explanation,
            },
        };
    }
}
