using DialogueDown.Runtime.Protocol;
using DialogueDown.Runtime.Protocol.Writers;
using static DialogueDown.Runtime.Tests.ProtocolWriterAssert;

namespace DialogueDown.Runtime.Tests.Protocol.Writers;

public sealed class NextWriterTests
{
    private readonly NextWriter _writer = new();

    [Fact]
    public void Write_ANextCommand_WritesItsBareName()
    {
        var next = new Next();

        AssertWriteEquals(_writer.Write, next, """
            "next"
            """);
    }

    [Fact]
    public void Write_TheSameCommandTwice_ReturnsIndependentNodes()
    {
        var next = new Next();

        var first = _writer.Write(next);
        var second = _writer.Write(next);

        Assert.NotSame(first, second);
    }

    [Fact]
    public void Write_Null_ThrowsArgumentNullException()
    {
        AssertWriteThrows<ArgumentNullException>(() => _writer.Write(null!));
    }
}
