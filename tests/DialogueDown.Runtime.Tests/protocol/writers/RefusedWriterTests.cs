using DialogueDown.Runtime.Protocol;
using DialogueDown.Runtime.Protocol.Writers;
using static DialogueDown.Runtime.Tests.ProtocolWriterAssert;

namespace DialogueDown.Runtime.Tests.Protocol.Writers;

public sealed class RefusedWriterTests
{
    private readonly RefusedWriter _writer = new();

    [Fact]
    public void Write_ARefusal_IncludesItsProtocolReasonAndExplanation()
    {
        var refused = new Refused(RefusalReason.WrongAnswerKind, "The answer for HasKey must be a boolean.");

        AssertWriteEquals(_writer.Write, refused, """
            {
                "refused": {
                    "reason": "wrong-answer-kind",
                    "explanation": "The answer for HasKey must be a boolean."
                }
            }
            """);
    }

    [Fact]
    public void Write_TheSameRefusalTwice_ReturnsIndependentMessages()
    {
        var refused = new Refused(RefusalReason.Misplaced, "The run is waiting for an answer.");

        var first = _writer.Write(refused);
        var second = _writer.Write(refused);
        first["refused"]!["explanation"] = "Changed by the caller.";

        Assert.Equal("misplaced", second["refused"]!["reason"]!.GetValue<string>());
        Assert.Equal(refused.Explanation, second["refused"]!["explanation"]!.GetValue<string>());
    }
}
