using DialogueDown.Runtime.Protocol;

namespace DialogueDown.Runtime.Tests.Protocol;

public sealed class RefusalReasonExtensionsTests
{
    public static TheoryData<RefusalReason> Reasons() => [.. Enum.GetValues<RefusalReason>()];

    [Theory]
    [MemberData(nameof(Reasons))]
    public void Name_EveryReason_IsWritten(RefusalReason reason)
    {
        Assert.NotEmpty(reason.Name());
    }

    [Theory]
    [InlineData(RefusalReason.NotStarted, "not-started")]
    [InlineData(RefusalReason.AlreadyEnded, "already-ended")]
    [InlineData(RefusalReason.Misplaced, "misplaced")]
    [InlineData(RefusalReason.UnknownCommand, "unknown-command")]
    [InlineData(RefusalReason.LeadsNowhere, "leads-nowhere")]
    [InlineData(RefusalReason.EndlessLoop, "endless-loop")]
    [InlineData(RefusalReason.UnansweredKey, "unanswered-key")]
    [InlineData(RefusalReason.UnaskedKey, "unasked-key")]
    [InlineData(RefusalReason.WrongAnswerKind, "wrong-answer-kind")]
    [InlineData(RefusalReason.InvalidWeight, "invalid-weight")]
    [InlineData(RefusalReason.KeyNeededBothWays, "key-needed-both-ways")]
    [InlineData(RefusalReason.UnplayableNode, "unplayable-node")]
    [InlineData(RefusalReason.NoSuchOption, "no-such-option")]
    [InlineData(RefusalReason.UnavailableOption, "unavailable-option")]
    [InlineData(RefusalReason.InvalidDraw, "invalid-draw")]
    public void Name_AReason_UsesItsProtocolSpelling(RefusalReason reason, string expected)
    {
        Assert.Equal(expected, reason.Name());
    }

    [Theory]
    [MemberData(nameof(Reasons))]
    public void Matches_TheNameItsOwnReasonIsGiven_IsTrue(RefusalReason reason)
    {
        Assert.True(reason.Matches(reason.Name()));
    }

    [Fact]
    public void Matches_AnotherReasonsName_IsFalse()
    {
        Assert.False(RefusalReason.NotStarted.Matches(RefusalReason.AlreadyEnded.Name()));
    }

    [Fact]
    public void Name_NoTwoReasonsShareOne()
    {
        var names = Enum.GetValues<RefusalReason>().Select(reason => reason.Name()).ToList();

        Assert.Equal(names.Count, names.Distinct(StringComparer.Ordinal).Count());
    }
}
