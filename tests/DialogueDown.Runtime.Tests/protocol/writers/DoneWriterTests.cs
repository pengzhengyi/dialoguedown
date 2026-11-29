using DialogueDown.Runtime.Protocol;
using DialogueDown.Runtime.Protocol.Writers;
using static DialogueDown.Runtime.Tests.ProtocolWriterAssert;

namespace DialogueDown.Runtime.Tests.Protocol.Writers;

public sealed class DoneWriterTests
{
    private readonly DoneWriter _writer = new();

    [Fact]
    public void Write_ADoneCommand_WritesItsBareName()
    {
        var done = new Done();

        AssertWriteEquals(_writer.Write, done, """
            "done"
            """);
    }

    [Fact]
    public void Write_TheSameCommandTwice_ReturnsIndependentNodes()
    {
        var done = new Done();

        var first = _writer.Write(done);
        var second = _writer.Write(done);

        Assert.NotSame(first, second);
    }

    [Fact]
    public void Write_Null_ThrowsArgumentNullException()
    {
        AssertWriteThrows<ArgumentNullException>(() => _writer.Write(null!));
    }
}
