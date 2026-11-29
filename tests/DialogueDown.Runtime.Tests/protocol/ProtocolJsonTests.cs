using System.Text.Json;
using System.Text.Json.Nodes;
using DialogueDown.Runtime.Protocol;
using DialogueDown.TestSupport;
using static DialogueDown.Runtime.Tests.ProtocolWriterAssert;
using static DialogueDown.Runtime.Tests.World;
using static DialogueDown.TestSupport.SpeechFactory;

namespace DialogueDown.Runtime.Tests.Protocol;

public sealed class ProtocolJsonTests
{
    private static readonly (Event Message, string Json)[] _everyEvent =
    [
        (EventFactory.Said("Alice", "Hello"), """
            { "said": { "speaker": "Alice", "speech": [{ "kind": "text", "text": "Hello" }] } }
            """),
        (new Continued([Text("Goodbye")]), """
            { "continued": { "speech": [{ "kind": "text", "text": "Goodbye" }] } }
            """),
        (new Perform(DefaultCommand("fade out")), """
            { "perform": { "kind": "default-command", "action": "fade out" } }
            """),
        (new Resolve(BooleanKeys: [], TextKeys: ["playerName"], NumberKeys: []), """
            { "resolve": { "text": ["playerName"] } }
            """),
        (new Offer(Ordered: false, Options: [new([Text("Go east")], Available: true)]), """
            {
                "offer": {
                    "ordered": false,
                    "options": [
                        { "label": [{ "kind": "text", "text": "Go east" }], "available": true }
                    ]
                }
            }
            """),
        (new Draw([0, 30, 20]), """
            { "draw": [0, 30, 20] }
            """),
        (new Ended(), """
            { "ended": {} }
            """),
        (new Refused(RefusalReason.Misplaced, "Wait for an answer."), """
            { "refused": { "reason": "misplaced", "explanation": "Wait for an answer." } }
            """),
    ];

    private static readonly (Command Message, string Json)[] _everyCommand =
    [
        (new Start(), """
            "start"
            """),
        (new Next(), """
            "next"
            """),
        (new Done(), """
            "done"
            """),
        (new Failed("The door is jammed."), """
            { "failed": "The door is jammed." }
            """),
        (Answering(
            ("Alice.HasKey", new BooleanAnswer(false)),
            ("playerName", new TextAnswer("Robin")),
            ("Guard.Mood", new NumberAnswer(12.5))), """
            { "supply": { "Alice.HasKey": false, "playerName": "Robin", "Guard.Mood": 12.5 } }
            """),
        (new Choose(7), """
            { "choose": 7 }
            """),
        (new Drawn(0.42), """
            { "drawn": 0.42 }
            """),
    ];

    public static TheoryData<Event, string> EveryEvent() => new(_everyEvent);

    public static TheoryData<Command, string> EveryCommand() => new(_everyCommand);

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

    [Theory]
    [MemberData(nameof(EveryCommand))]
    public void WriteCommand_ADefinedCommand_WritesItsProtocolMessage(Command message, string expectedJson)
    {
        AssertWriteEquals(ProtocolJson.WriteCommand, message, expectedJson);
    }

    [Fact]
    public void WriteCommand_EveryDefinedCommand_HasASample()
    {
        UnionCoverageAssert.AssertCoversEveryMember<Command>(_everyCommand.Select(message => message.Message));
    }

    [Fact]
    public void WriteCommand_TheSameCommandTwice_ReturnsIndependentMessages()
    {
        var supply = Answering(("playerName", "Robin"));

        var first = ProtocolJson.WriteCommand(supply);
        var second = ProtocolJson.WriteCommand(supply);
        first["supply"]!["playerName"] = "Changed by the caller.";

        Assert.Equal("Robin", second["supply"]!["playerName"]!.GetValue<string>());
    }

    [Fact]
    public void WriteCommand_ANonFiniteDraw_ThrowsJsonExceptionNamingTheCommand()
    {
        var drawn = new Drawn(double.NaN);

        var error = AssertWriteThrows<JsonException>(() => ProtocolJson.WriteCommand(drawn));

        Assert.Contains("drawn", error.Message);
        Assert.Contains("not finite", error.Message);
    }

    [Fact]
    public void WriteCommand_ANonFiniteAnswer_ThrowsJsonExceptionNamingTheCommand()
    {
        var supply = Answering(("Guard.Mood", double.PositiveInfinity));

        var error = AssertWriteThrows<JsonException>(() => ProtocolJson.WriteCommand(supply));

        Assert.Contains("supply", error.Message);
        Assert.Contains("not finite", error.Message);
    }

    [Fact]
    public void WriteCommand_AnUnhandledCommand_NamesItsType()
    {
        var message = new UnhandledCommand();

        var error = AssertWriteThrows<NotSupportedException>(() => ProtocolJson.WriteCommand(message));

        Assert.Contains(nameof(UnhandledCommand), error.Message);
    }

    [Fact]
    public void WriteCommand_Null_ThrowsArgumentNullException()
    {
        AssertWriteThrows<ArgumentNullException>(() => ProtocolJson.WriteCommand(null!));
    }

    [Theory]
    [MemberData(nameof(EveryEvent))]
    public void WriteEvent_ADefinedEvent_WritesItsProtocolMessage(Event message, string expectedJson)
    {
        AssertWriteEquals(ProtocolJson.WriteEvent, message, expectedJson);
    }

    [Fact]
    public void WriteEvent_EveryDefinedEvent_HasASample()
    {
        UnionCoverageAssert.AssertCoversEveryMember<Event>(_everyEvent.Select(message => message.Message));
    }

    [Fact]
    public void WriteEvent_TheSameEventTwice_ReturnsIndependentMessages()
    {
        var said = EventFactory.Said("Alice", "Hello");

        var first = ProtocolJson.WriteEvent(said);
        var second = ProtocolJson.WriteEvent(said);
        first["said"]!["speech"]![0]!["text"] = "Changed by the caller.";

        Assert.Equal("Hello", second["said"]!["speech"]![0]!["text"]!.GetValue<string>());
    }

    [Fact]
    public void WriteEvent_AnUnhandledEvent_NamesItsType()
    {
        var message = new UnhandledEvent();

        var error = AssertWriteThrows<NotSupportedException>(() => ProtocolJson.WriteEvent(message));

        Assert.Contains(nameof(UnhandledEvent), error.Message);
    }

    [Fact]
    public void WriteEvent_Null_ThrowsArgumentNullException()
    {
        AssertWriteThrows<ArgumentNullException>(() => ProtocolJson.WriteEvent(null!));
    }

    /// <summary>An event outside the protocol, for the unsupported-type case.</summary>
    /// <remarks>No dialogue source produces this test-only event.</remarks>
    private sealed record UnhandledEvent : Event;

    /// <summary>A command outside the protocol, for the unsupported-type case.</summary>
    /// <remarks>No driver sends this test-only command.</remarks>
    private sealed record UnhandledCommand : Command;
}
