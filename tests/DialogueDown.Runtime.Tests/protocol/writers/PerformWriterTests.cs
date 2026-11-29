using DialogueDown.Runtime.Protocol;
using DialogueDown.Runtime.Protocol.Writers;
using static DialogueDown.Runtime.Tests.ProtocolWriterAssert;
using static DialogueDown.TestSupport.SpeechFactory;

namespace DialogueDown.Runtime.Tests.Protocol.Writers;

public sealed class PerformWriterTests
{
    private readonly PerformWriter _writer = new();

    [Fact]
    public void Write_ADefaultCommand_PreservesItsAction()
    {
        var perform = new Perform(DefaultCommand("fade out"));

        AssertWriteEquals(_writer.Write, perform, """
            {
                "perform": {
                    "kind": "default-command",
                    "action": "fade out"
                }
            }
            """);
    }

    [Fact]
    public void Write_ACustomCommand_PreservesItsNameAndArgumentOrder()
    {
        var perform = new Perform(CustomCommand("JoinClub", "Alice", "Art"));

        AssertWriteEquals(_writer.Write, perform, """
            {
                "perform": {
                    "kind": "custom-command",
                    "name": "JoinClub",
                    "args": ["Alice", "Art"]
                }
            }
            """);
    }

    [Fact]
    public void Write_ACustomCommandWithoutArguments_WritesAnEmptyArray()
    {
        var perform = new Perform(CustomCommand("Save"));

        AssertWriteEquals(_writer.Write, perform, """
            {
                "perform": {
                    "kind": "custom-command",
                    "name": "Save",
                    "args": []
                }
            }
            """);
    }

    [Fact]
    public void Write_TheSameRequestTwice_ReturnsIndependentMessages()
    {
        var perform = new Perform(CustomCommand("JoinClub", "Alice", "Art"));

        var first = _writer.Write(perform);
        var second = _writer.Write(perform);
        first["perform"]!["name"] = "LeaveClub";
        first["perform"]!["args"]![0] = "Bob";

        Assert.Equal("JoinClub", second["perform"]!["name"]!.GetValue<string>());
        Assert.Equal("Alice", second["perform"]!["args"]![0]!.GetValue<string>());
    }

    [Fact]
    public void Write_Null_ThrowsArgumentNullException()
    {
        AssertWriteThrows<ArgumentNullException>(() => _writer.Write(null!));
    }
}
