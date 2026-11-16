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

    [Fact]
    public void ReadCommand_AFailedEffect_PreservesTheHostsExplanation()
    {
        var command = ProtocolJson.ReadCommand("""
            { "failed": "the door is jammed" }
            """);

        Assert.Equal(new Failed("the door is jammed"), command);
    }

    [Fact]
    public void ReadCommand_AChoice_PreservesTheOptionIndex()
    {
        var command = ProtocolJson.ReadCommand("""
            { "choose": 7 }
            """);

        Assert.Equal(new Choose(7), command);
    }

    [Theory]
    [InlineData("""{ "drawn": 0.7 }""", 0.7)]
    [InlineData("""{ "drawn": 1.5 }""", 1.5)]
    public void ReadCommand_ADraw_PreservesTheNumberWithoutCheckingItsRange(string json, double value)
    {
        var command = ProtocolJson.ReadCommand(json);

        Assert.Equal(new Drawn(value), command);
    }

    [Fact]
    public void ReadCommand_ASupply_PreservesEachAnswerAndItsKind()
    {
        var command = ProtocolJson.ReadCommand("""
            {
                "supply": {
                    "Alice.HasKey": false,
                    "playerName": "Robin",
                    "Guard.Mood": 20
                }
            }
            """);

        var answers = Assert.IsType<Supply>(command).Answers;
        Assert.Equal(3, answers.Count);
        Assert.Equal(new BooleanAnswer(false), answers["Alice.HasKey"]);
        Assert.Equal(new TextAnswer("Robin"), answers["playerName"]);
        Assert.Equal(new NumberAnswer(20), answers["Guard.Mood"]);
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
    [InlineData("\"failed\"")]
    [InlineData("""{ "failed": "" }""")]
    [InlineData("""{ "failed": null }""")]
    [InlineData("""{ "failed": 42 }""")]
    [InlineData("\"choose\"")]
    [InlineData("""{ "choose": -1 }""")]
    [InlineData("""{ "choose": "Go east" }""")]
    [InlineData("\"drawn\"")]
    [InlineData("""{ "drawn": "0.7" }""")]
    [InlineData("\"supply\"")]
    [InlineData("""{ "supply": [] }""")]
    [InlineData("""{ "supply": { "Alice.HasKey": null } }""")]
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
