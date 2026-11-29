using System.Text.Json;
using DialogueDown.Runtime.Protocol;
using DialogueDown.Runtime.Protocol.Writers;
using static DialogueDown.Runtime.Tests.ProtocolWriterAssert;

namespace DialogueDown.Runtime.Tests.Protocol.Writers;

public sealed class DrawnWriterTests
{
    private readonly DrawnWriter _writer = new();

    [Theory]
    [InlineData(0.0, """
        { "drawn": 0 }
        """)]
    [InlineData(1.0, """
        { "drawn": 1 }
        """)]
    [InlineData(0.42, """
        { "drawn": 0.42 }
        """)]
    [InlineData(-0.5, """
        { "drawn": -0.5 }
        """)]
    [InlineData(1.5, """
        { "drawn": 1.5 }
        """)]
    public void Write_AFiniteDraw_PreservesItsValueWithoutCheckingItsRange(double value, string expectedJson)
    {
        var drawn = new Drawn(value);

        AssertWriteEquals(_writer.Write, drawn, expectedJson);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Write_ANonFiniteDraw_ThrowsJsonExceptionNamingTheCommand(double value)
    {
        var drawn = new Drawn(value);

        var error = AssertWriteThrows<JsonException>(() => _writer.Write(drawn));

        Assert.Contains("drawn", error.Message);
        Assert.Contains("not finite", error.Message);
    }

    [Fact]
    public void Write_TheSameCommandTwice_ReturnsIndependentMessages()
    {
        var drawn = new Drawn(0.42);

        var first = _writer.Write(drawn);
        var second = _writer.Write(drawn);
        first["drawn"] = 0;

        Assert.Equal(0.42, second["drawn"]!.GetValue<double>());
    }

    [Fact]
    public void Write_Null_ThrowsArgumentNullException()
    {
        AssertWriteThrows<ArgumentNullException>(() => _writer.Write(null!));
    }
}
