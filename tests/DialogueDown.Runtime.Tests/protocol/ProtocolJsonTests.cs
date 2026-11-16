using System.Text.Json;
using DialogueDown.Runtime.Protocol;

namespace DialogueDown.Runtime.Tests.Protocol;

public sealed class ProtocolJsonTests
{
    [Theory]
    [InlineData("\"start\"", typeof(Start))]
    [InlineData("\"next\"", typeof(Next))]
    [InlineData("\"done\"", typeof(Done))]
    public void ReadCommand_ABareCommand_ReturnsTheCommandItNames(string json, Type commandType)
    {
        var command = ProtocolJson.ReadCommand(json);

        Assert.IsType(commandType, command);
    }

    [Theory]
    [InlineData("\"describe\"", "describe")]
    [InlineData("""{ "start": "the-inn" }""", "start")]
    public void ReadCommand_AKnownUnsupportedMessage_NamesWhatIsNotSupported(string json, string name)
    {
        var error = Assert.Throws<NotSupportedException>(() => ProtocolJson.ReadCommand(json));

        Assert.Contains(name, error.Message);
    }

    [Fact]
    public void ReadCommand_AnUnknownName_IsInvalidInput()
    {
        var error = Assert.Throws<JsonException>(() => ProtocolJson.ReadCommand("\"unknown\""));

        Assert.Contains("unknown", error.Message);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("42")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{ "next": null }""")]
    [InlineData("""{ "done": null }""")]
    [InlineData("""{ "start": null }""")]
    [InlineData("""{ "describe": null }""")]
    [InlineData("""{ "next": true }""")]
    [InlineData("""{ "describe": true }""")]
    [InlineData("""{ "unknown": true }""")]
    [InlineData("""{ "start": "the-inn", "next": null }""")]
    [InlineData("""{ "start": "the-inn", "start": "the-gate" }""")]
    public void ReadCommand_AMessageWithTheWrongShape_IsInvalidInput(string json)
    {
        Assert.Throws<JsonException>(() => ProtocolJson.ReadCommand(json));
    }

    [Fact]
    public void ReadCommand_MalformedJson_IsInvalidInput()
    {
        Assert.ThrowsAny<JsonException>(() => ProtocolJson.ReadCommand("{"));
    }
}
