using DialogueDown.Runtime.Protocol;
using DialogueDown.Runtime.Protocol.Writers;
using static DialogueDown.Runtime.Tests.ProtocolWriterAssert;

namespace DialogueDown.Runtime.Tests.Protocol.Writers;

public sealed class ChooseWriterTests
{
    private readonly ChooseWriter _writer = new();

    [Fact]
    public void Write_AnOptionIndex_WritesItsNumber()
    {
        var choose = new Choose(7);

        AssertWriteEquals(_writer.Write, choose, """
            {
                "choose": 7
            }
            """);
    }

    [Fact]
    public void Write_TheFirstOption_PreservesItsZeroIndex()
    {
        var choose = new Choose(0);

        AssertWriteEquals(_writer.Write, choose, """
            {
                "choose": 0
            }
            """);
    }

    [Fact]
    public void Write_TheSameCommandTwice_ReturnsIndependentMessages()
    {
        var choose = new Choose(7);

        var first = _writer.Write(choose);
        var second = _writer.Write(choose);
        first["choose"] = 0;

        Assert.Equal(7, second["choose"]!.GetValue<int>());
    }

    [Fact]
    public void Write_Null_ThrowsArgumentNullException()
    {
        AssertWriteThrows<ArgumentNullException>(() => _writer.Write(null!));
    }
}
