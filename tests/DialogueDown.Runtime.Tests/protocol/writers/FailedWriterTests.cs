using DialogueDown.Runtime.Protocol;
using DialogueDown.Runtime.Protocol.Writers;
using static DialogueDown.Runtime.Tests.ProtocolWriterAssert;

namespace DialogueDown.Runtime.Tests.Protocol.Writers;

public sealed class FailedWriterTests
{
    private readonly FailedWriter _writer = new();

    [Fact]
    public void Write_TheHostsExplanation_PreservesQuotesAndLineBreaks()
    {
        var failed = new Failed("""
            Cannot open "gate".
            Try again.
            """);

        AssertWriteEquals(_writer.Write, failed, """
            {
                "failed": "Cannot open \"gate\".\nTry again."
            }
            """);
    }

    [Fact]
    public void Write_AWhitespaceExplanation_PreservesIt()
    {
        var failed = new Failed(" ");

        AssertWriteEquals(_writer.Write, failed, """
            {
                "failed": " "
            }
            """);
    }

    [Fact]
    public void Write_TheSameCommandTwice_ReturnsIndependentMessages()
    {
        var failed = new Failed("The door is jammed.");

        var first = _writer.Write(failed);
        var second = _writer.Write(failed);
        first["failed"] = "Changed by the caller.";

        Assert.Equal("The door is jammed.", second["failed"]!.GetValue<string>());
    }

    [Fact]
    public void Write_Null_ThrowsArgumentNullException()
    {
        AssertWriteThrows<ArgumentNullException>(() => _writer.Write(null!));
    }
}
