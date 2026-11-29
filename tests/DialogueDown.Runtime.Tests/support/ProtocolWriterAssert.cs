using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Nodes;

namespace DialogueDown.Runtime.Tests;

/// <summary>Assertions about protocol JSON writers.</summary>
internal static class ProtocolWriterAssert
{
    /// <summary>Asserts that writing a message produces the expected JSON, ignoring object property order.</summary>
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

    /// <summary>Asserts that writing a message throws the expected exception type.</summary>
    /// <typeparam name="TException">The expected exception type.</typeparam>
    /// <param name="write">The call that writes the message.</param>
    /// <returns>The exception for further assertions.</returns>
    public static TException AssertWriteThrows<TException>(Func<JsonNode> write)
        where TException : Exception => Assert.Throws<TException>(write);
}
