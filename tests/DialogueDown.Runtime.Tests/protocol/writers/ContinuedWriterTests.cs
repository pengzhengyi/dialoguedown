using DialogueDown.Runtime.Protocol;
using DialogueDown.Runtime.Protocol.Writers;
using static DialogueDown.Runtime.Tests.ProtocolWriterAssert;
using static DialogueDown.TestSupport.SpeechFactory;

namespace DialogueDown.Runtime.Tests.Protocol.Writers;

public sealed class ContinuedWriterTests
{
    private readonly ContinuedWriter _writer = new();

    [Fact]
    public void Write_StructuredSpeech_PreservesNestedFragmentsAndOmitsAbsentValues()
    {
        var continued = new Continued([Text("Listen "), Bold(Italic("carefully")), Tag("quiet")]);

        AssertWriteEquals(_writer.Write, continued, """
            {
                "continued": {
                    "speech": [
                        { "kind": "text", "text": "Listen " },
                        {
                            "kind": "styled",
                            "style": "bold",
                            "children": [
                                {
                                    "kind": "styled",
                                    "style": "italic",
                                    "children": [
                                        { "kind": "text", "text": "carefully" }
                                    ]
                                }
                            ]
                        },
                        { "kind": "tag", "name": "quiet" }
                    ]
                }
            }
            """);
    }

    [Fact]
    public void Write_TheSameContinuationTwice_ReturnsIndependentMessages()
    {
        var continued = new Continued([Text("Listen")]);

        var first = _writer.Write(continued);
        var second = _writer.Write(continued);
        first["continued"]!["speech"]![0]!["text"] = "Changed by the caller.";

        Assert.Equal("Listen", second["continued"]!["speech"]![0]!["text"]!.GetValue<string>());
    }

    [Fact]
    public void Write_Null_ThrowsArgumentNullException()
    {
        AssertWriteThrows<ArgumentNullException>(() => _writer.Write(null!));
    }
}
