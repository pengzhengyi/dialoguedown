using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace DialogueDown.Runtime.Protocol.Writers;

/// <summary>Adds requested key groups to a protocol payload.</summary>
internal static class JsonObjectExtensions
{
    /// <summary>Adds a kind's keys when the group is nonempty.</summary>
    /// <param name="payload">The object to add the group to.</param>
    /// <param name="kind">The answer kind, such as <c>boolean</c>.</param>
    /// <param name="keys">The requested keys, in order.</param>
    /// <returns>The same object for chaining.</returns>
    public static JsonObject AddKeys(this JsonObject payload, string kind, ImmutableArray<string> keys)
    {
        if (!keys.IsEmpty)
        {
            payload[kind] = JsonSerializer.SerializeToNode(keys);
        }

        return payload;
    }
}
