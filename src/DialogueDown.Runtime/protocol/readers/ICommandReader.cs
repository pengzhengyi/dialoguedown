using System.Text.Json;
using System.Text.Json.Nodes;

namespace DialogueDown.Runtime.Protocol.Readers;

/// <summary>Validates one command's payload and constructs the command.</summary>
/// <remarks>
/// One reader per command, keyed by <see cref="Key"/>; two readers claiming one key fail at
/// startup.
/// </remarks>
internal interface ICommandReader
{
    /// <summary>Gets the key in a send this reader owns, e.g. "done".</summary>
    string Key { get; }

    /// <summary>Reads the command the send names.</summary>
    /// <param name="payload">What the send carries beside the key, or <see langword="null"/> for a bare command.</param>
    /// <returns>The command.</returns>
    /// <exception cref="JsonException">The send gives this command a shape it cannot take.</exception>
    Command Read(JsonNode? payload);
}
