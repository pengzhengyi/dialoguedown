using System.Text.Json;
using DialogueDown.Runtime.Protocol;
using DialogueDown.Runtime.Protocol.Writers;
using static DialogueDown.Runtime.Tests.ProtocolWriterAssert;
using static DialogueDown.Runtime.Tests.World;

namespace DialogueDown.Runtime.Tests.Protocol.Writers;

public sealed class SupplyWriterTests
{
    private readonly SupplyWriter _writer = new();

    [Fact]
    public void Write_MixedAnswers_WritesBareValuesIncludingFalseEmptyTextAndZero()
    {
        var supply = Answering(
            ("Alice.HasKey", new BooleanAnswer(false)),
            ("playerName", new TextAnswer(string.Empty)),
            ("Guard.Mood", new NumberAnswer(12.5)),
            ("Gold", new NumberAnswer(0)));

        AssertWriteEquals(_writer.Write, supply, """
            {
                "supply": {
                    "Alice.HasKey": false,
                    "playerName": "",
                    "Guard.Mood": 12.5,
                    "Gold": 0
                }
            }
            """);
    }

    [Fact]
    public void Write_AnEmptySupply_WritesAnEmptyObjectPayload()
    {
        var supply = Answering();

        AssertWriteEquals(_writer.Write, supply, """
            {
                "supply": {}
            }
            """);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Write_ANonFiniteAnswer_ThrowsJsonExceptionNamingTheCommand(double value)
    {
        var supply = Answering(("Guard.Mood", value));

        var error = AssertWriteThrows<JsonException>(() => _writer.Write(supply));

        Assert.Contains("supply", error.Message);
        Assert.Contains("not finite", error.Message);
    }

    [Fact]
    public void Write_TheSameCommandTwice_ReturnsIndependentMessages()
    {
        var supply = Answering(("playerName", "Robin"));

        var first = _writer.Write(supply);
        var second = _writer.Write(supply);
        first["supply"]!["playerName"] = "Changed by the caller.";

        Assert.Equal("Robin", second["supply"]!["playerName"]!.GetValue<string>());
    }

    [Fact]
    public void Write_Null_ThrowsArgumentNullException()
    {
        AssertWriteThrows<ArgumentNullException>(() => _writer.Write(null!));
    }
}
