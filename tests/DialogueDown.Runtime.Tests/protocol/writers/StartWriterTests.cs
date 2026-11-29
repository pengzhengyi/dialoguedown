using DialogueDown.Runtime.Protocol;
using DialogueDown.Runtime.Protocol.Writers;
using static DialogueDown.Runtime.Tests.ProtocolWriterAssert;

namespace DialogueDown.Runtime.Tests.Protocol.Writers;

public sealed class StartWriterTests
{
    private readonly StartWriter _writer = new();

    [Fact]
    public void Write_AStartCommand_WritesItsBareName()
    {
        var start = new Start();

        AssertWriteEquals(_writer.Write, start, """
            "start"
            """);
    }

    [Fact]
    public void Write_TheSameCommandTwice_ReturnsIndependentNodes()
    {
        var start = new Start();

        var first = _writer.Write(start);
        var second = _writer.Write(start);

        Assert.NotSame(first, second);
    }

    [Fact]
    public void Write_Null_ThrowsArgumentNullException()
    {
        AssertWriteThrows<ArgumentNullException>(() => _writer.Write(null!));
    }
}
