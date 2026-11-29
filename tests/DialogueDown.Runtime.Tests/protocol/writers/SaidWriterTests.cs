using DialogueDown.Runtime.Protocol.Writers;
using static DialogueDown.Runtime.Tests.EventFactory;
using static DialogueDown.Runtime.Tests.ProtocolWriterAssert;
using static DialogueDown.TestSupport.SpeechFactory;

namespace DialogueDown.Runtime.Tests.Protocol.Writers;

public sealed class SaidWriterTests
{
    private readonly SaidWriter _writer = new();

    [Fact]
    public void Write_ANamedSpeaker_PreservesTheNameAndStructuredSpeech()
    {
        var said = Said("Alice", Bold("Hello"), Tag("quiet"));

        AssertWriteEquals(_writer.Write, said, """
            {
                "said": {
                    "speaker": "Alice",
                    "speech": [
                        {
                            "kind": "styled",
                            "style": "bold",
                            "children": [
                                { "kind": "text", "text": "Hello" }
                            ]
                        },
                        { "kind": "tag", "name": "quiet" }
                    ]
                }
            }
            """);
    }

    [Fact]
    public void Write_TheAnonymousDefaultSpeaker_OmitsTheSpeakerField()
    {
        var said = Said(null, "Hello");

        AssertWriteEquals(_writer.Write, said, """
            {
                "said": {
                    "speech": [
                        { "kind": "text", "text": "Hello" }
                    ]
                }
            }
            """);
    }

    [Fact]
    public void Write_AnOpeningWithoutWords_PreservesTheSpeakerAndEmptySpeech()
    {
        var said = Said("Alice");

        AssertWriteEquals(_writer.Write, said, """
            {
                "said": {
                    "speaker": "Alice",
                    "speech": []
                }
            }
            """);
    }

    [Fact]
    public void Write_TheSameLineTwice_ReturnsIndependentMessages()
    {
        var said = Said("Alice", "Hello");

        var first = _writer.Write(said);
        var second = _writer.Write(said);
        first["said"]!["speaker"] = "Bob";
        first["said"]!["speech"]![0]!["text"] = "Changed by the caller.";

        Assert.Equal("Alice", second["said"]!["speaker"]!.GetValue<string>());
        Assert.Equal("Hello", second["said"]!["speech"]![0]!["text"]!.GetValue<string>());
    }

    [Fact]
    public void Write_Null_ThrowsArgumentNullException()
    {
        AssertWriteThrows<ArgumentNullException>(() => _writer.Write(null!));
    }
}
