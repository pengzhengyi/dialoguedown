using System.Text.Json.Nodes;
using DialogueDown.Runtime.Protocol;
using DialogueDown.Runtime.Protocol.Writers;
using static DialogueDown.Runtime.Tests.ProtocolWriterAssert;

namespace DialogueDown.Runtime.Tests.Protocol.Writers;

public sealed class EndedWriterTests
{
    private readonly EndedWriter _writer = new();

    [Fact]
    public void Write_AnEndedEvent_WritesAnEmptyObjectPayload()
    {
        var ended = new Ended();

        AssertWriteEquals(_writer.Write, ended, """
            {
                "ended": {}
            }
            """);
    }

    [Fact]
    public void Write_TheSameEndedEventTwice_ReturnsIndependentMessages()
    {
        var ended = new Ended();

        var first = _writer.Write(ended);
        var second = _writer.Write(ended);
        first["ended"]!["changed"] = true;

        Assert.Empty(Assert.IsType<JsonObject>(second["ended"]));
    }

    [Fact]
    public void Write_Null_ThrowsArgumentNullException()
    {
        AssertWriteThrows<ArgumentNullException>(() => _writer.Write(null!));
    }
}
