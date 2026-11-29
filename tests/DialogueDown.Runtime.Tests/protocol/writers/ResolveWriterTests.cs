using DialogueDown.Runtime.Protocol;
using DialogueDown.Runtime.Protocol.Writers;
using static DialogueDown.Runtime.Tests.ProtocolWriterAssert;

namespace DialogueDown.Runtime.Tests.Protocol.Writers;

public sealed class ResolveWriterTests
{
    private readonly ResolveWriter _writer = new();

    [Fact]
    public void Write_AllAnswerKinds_PreservesEachKindsKeysInOrder()
    {
        var resolve = new Resolve(
            BooleanKeys: ["Guard.IsAngry", "Alice.HasKey"],
            TextKeys: ["playerName", "placeName"],
            NumberKeys: ["Guard.Mood", "Gold"]);

        AssertWriteEquals(_writer.Write, resolve, """
            {
                "resolve": {
                    "boolean": ["Guard.IsAngry", "Alice.HasKey"],
                    "text": ["playerName", "placeName"],
                    "number": ["Guard.Mood", "Gold"]
                }
            }
            """);
    }

    [Fact]
    public void Write_TextKeysOnly_OmitsUnrequestedKinds()
    {
        var resolve = new Resolve(BooleanKeys: [], TextKeys: ["playerName"], NumberKeys: []);

        AssertWriteEquals(_writer.Write, resolve, """
            {
                "resolve": {
                    "text": ["playerName"]
                }
            }
            """);
    }

    [Fact]
    public void Write_BooleanKeysOnly_OmitsUnrequestedKinds()
    {
        var resolve = new Resolve(BooleanKeys: ["Alice.HasKey"], TextKeys: [], NumberKeys: []);

        AssertWriteEquals(_writer.Write, resolve, """
            {
                "resolve": {
                    "boolean": ["Alice.HasKey"]
                }
            }
            """);
    }

    [Fact]
    public void Write_TheSameRequestTwice_ReturnsIndependentMessages()
    {
        var resolve = new Resolve(BooleanKeys: [], TextKeys: ["playerName"], NumberKeys: []);

        var first = _writer.Write(resolve);
        var second = _writer.Write(resolve);
        first["resolve"]!["text"]![0] = "Changed by the caller.";

        Assert.Equal("playerName", second["resolve"]!["text"]![0]!.GetValue<string>());
    }

    [Fact]
    public void Write_Null_ThrowsArgumentNullException()
    {
        AssertWriteThrows<ArgumentNullException>(() => _writer.Write(null!));
    }
}
