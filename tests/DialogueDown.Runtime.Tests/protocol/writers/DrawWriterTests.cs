using DialogueDown.Runtime.Protocol;
using DialogueDown.Runtime.Protocol.Writers;
using static DialogueDown.Runtime.Tests.ProtocolWriterAssert;

namespace DialogueDown.Runtime.Tests.Protocol.Writers;

public sealed class DrawWriterTests
{
    private readonly DrawWriter _writer = new();

    [Fact]
    public void Write_WeightedShares_PreservesZeroAndFractionalSharesInOrder()
    {
        var draw = new Draw([0, 30.5, 20.25]);

        AssertWriteEquals(_writer.Write, draw, """
            {
                "draw": [0, 30.5, 20.25]
            }
            """);
    }

    [Fact]
    public void Write_TheSameRequestTwice_ReturnsIndependentMessages()
    {
        var draw = new Draw([0, 30.5, 20.25]);

        var first = _writer.Write(draw);
        var second = _writer.Write(draw);
        first["draw"]![0] = 99;

        Assert.Equal(0d, second["draw"]![0]!.GetValue<double>());
    }

    [Fact]
    public void Write_Null_ThrowsArgumentNullException()
    {
        AssertWriteThrows<ArgumentNullException>(() => _writer.Write(null!));
    }
}
