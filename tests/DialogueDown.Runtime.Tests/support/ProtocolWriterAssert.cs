using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Nodes;

namespace DialogueDown.Runtime.Tests;

/// <summary>Checks a protocol writer's output as JSON, ignoring object property order.</summary>
internal static class ProtocolWriterAssert
{
    /// <summary>Asserts that writing a message produces exactly the expected JSON value.</summary>
    /// <typeparam name="TMessage">The command or event being written.</typeparam>
    /// <param name="write">The writer's method.</param>
    /// <param name="message">The message to write.</param>
    /// <param name="expectedJson">The complete expected JSON value.</param>
    public static void AssertWriteEquals<TMessage>(
        Func<TMessage, JsonNode> write,
        TMessage message,
        [StringSyntax(StringSyntaxAttribute.Json)] string expectedJson)
    {
        var expected = JsonNode.Parse(expectedJson);

        var actual = write(message);

        Assert.True(
            JsonNode.DeepEquals(expected, actual),
            $"Expected {expected}, received {actual}.");
    }
}
