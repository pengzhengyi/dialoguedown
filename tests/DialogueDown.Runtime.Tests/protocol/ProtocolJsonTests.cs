using System.Text.Json;
using System.Text.Json.Nodes;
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
        Assert.IsType(commandType, ProtocolJson.ReadCommand(JsonNode.Parse(json)));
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
    [InlineData("""{ "drawn": 1e400 }""", double.PositiveInfinity)]
    public void ReadCommand_ADraw_PreservesTheNumberWithoutCheckingItsRange(string json, double value)
    {
        var command = ProtocolJson.ReadCommand(json);

        Assert.Equal(new Drawn(value), command);
        Assert.Equal(new Drawn(value), ProtocolJson.ReadCommand(JsonNode.Parse(json)));
    }

    [Fact]
    public void ReadCommand_ADrawNodeBuiltWithAnInteger_ReadsTheNumber()
    {
        var message = new JsonObject { ["drawn"] = 1 };

        var command = ProtocolJson.ReadCommand(message);

        Assert.Equal(new Drawn(1.0), command);
    }

    [Fact]
    public void ReadCommand_AChoiceNodeBuiltWithALong_ReadsTheIndex()
    {
        var message = new JsonObject { ["choose"] = 7L };

        var command = ProtocolJson.ReadCommand(message);

        Assert.Equal(new Choose(7), command);
    }

    [Fact]
    public void ReadCommand_DoesNotChangeTheInputNode()
    {
        var message = new JsonObject { ["choose"] = 7 };
        var original = message.DeepClone();

        ProtocolJson.ReadCommand(message);

        Assert.True(JsonNode.DeepEquals(original, message), "Reading must leave the input JSON unchanged.");
    }

    [Fact]
    public void ReadCommand_ANodeWithANumberJsonCannotWrite_IsInvalidInput()
    {
        var message = new JsonObject { ["drawn"] = double.NaN };

        Assert.Throws<JsonException>(() => ProtocolJson.ReadCommand(message));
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

        var nodeError = Assert.Throws<NotSupportedException>(
            () => ProtocolJson.ReadCommand(JsonNode.Parse(json)));

        Assert.Contains(name, nodeError.Message);
    }

    [Fact]
    public void ReadCommand_AnUnknownName_IsInvalidInput()
    {
        var error = Assert.Throws<JsonException>(() => ProtocolJson.ReadCommand("\"unknown\""));

        Assert.Contains("unknown", error.Message);

        var nodeError = Assert.Throws<JsonException>(
            () => ProtocolJson.ReadCommand(JsonValue.Create("unknown")));

        Assert.Contains("unknown", nodeError.Message);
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
        Assert.Throws<JsonException>(() => ProtocolJson.ReadCommand(JsonNode.Parse(json)));
    }

    [Fact]
    public void ReadCommand_MalformedJson_IsInvalidInput()
    {
        Assert.ThrowsAny<JsonException>(() => ProtocolJson.ReadCommand("{"));
    }
}
