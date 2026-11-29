using DialogueDown.Conformance;
using static DialogueDown.Runtime.Tests.Conformance.SessionEntries;
using static DialogueDown.Runtime.Tests.Conformance.SessionOutcomeAssert;

namespace DialogueDown.Runtime.Tests.Conformance;

public sealed class SessionMatcherTests
{
    [Fact]
    public void ASessionTheRunnerAnswersInFullConforms()
    {
        AssertConformed(Match(
            PlayContextFactory.TwoLines(),
            Expected("""{ "said": { "speaker": "Alice", "speech": "Hello." } }"""),
            SentCommand("next"),
            Expected("""{ "said": { "speaker": "Bob", "speech": "Goodbye." } }"""),
            SentCommand("next"),
            Expected("""{ "ended": true }""")));
    }

    [Fact]
    public void AnExpectationTheRunnerDoesNotMeetDiverges()
    {
        AssertDiverged(
            Match(PlayContextFactory.TwoLines(), Expected("""{ "said": { "speaker": "Bob", "speech": "Hello." } }""")),
            "expected Bob to speak, but Alice did");
    }

    [Fact]
    public void AnExpectationPastTheLastEventDiverges()
    {
        AssertDiverged(
            Match(
                PlayContextFactory.OneLine(),
                Expected("""{ "said": { "speaker": "Alice", "speech": "Hello." } }"""),
                Expected("""{ "ended": true }""")),
            """the run fell silent, but the session still expects {"ended":true}""");
    }

    [Fact]
    public void EventsTheSessionNeverReadsDiverge()
    {
        // The session stops early, leaving the opening line unread.
        AssertDiverged(
            Match(PlayContextFactory.OneLine()),
            "the session ended, but the run still has 1 event unmatched");
    }

    [Fact]
    public void AnUnsupportedDescribeStopsTheSessionBeforeTheNextExpectation()
    {
        var op = new SessionOperator(PlayContextFactory.OneLine());

        var outcome = SessionMatcher.Match(op, [
            SentCommand("describe"),
            Expected("""{ "said": { "speaker": "Alice", "speech": "Hello." } }"""),
        ]);

        AssertNotYetPlayable(outcome, "nothing sends describe yet");
        Assert.Equal(1, op.UnreadEventCount);
    }

    [Fact]
    public void AnUnknownSendIsAFixtureBug()
    {
        Assert.Throws<InvalidFixtureException>(
            () => Match(PlayContextFactory.OneLine(), SentCommand("frobnicate")));
    }

    [Fact]
    public void AnExplicitStartAtTheEntrySaysTheOpeningLineOnlyOnce()
    {
        var outcome = Match(
            PlayContextFactory.OneLine(),
            SentCommand("start"),
            Expected("""{ "said": { "speaker": "Alice", "speech": "Hello." } }"""),
            SentCommand("next"),
            Expected("""{ "ended": {} }"""));

        AssertConformed(outcome);
    }

    [Fact]
    public void AStartDuringPlayRepeatsTheConversationFromItsEntry()
    {
        var outcome = Match(
            PlayContextFactory.TwoLines(),
            Expected("""{ "said": { "speaker": "Alice", "speech": "Hello." } }"""),
            SentCommand("next"),
            Expected("""{ "said": { "speaker": "Bob", "speech": "Goodbye." } }"""),
            SentCommand("start"),
            Expected("""{ "said": { "speaker": "Alice", "speech": "Hello." } }"""),
            SentCommand("next"),
            Expected("""{ "said": { "speaker": "Bob", "speech": "Goodbye." } }"""),
            SentCommand("next"),
            Expected("""{ "ended": {} }"""));

        AssertConformed(outcome);
    }

    [Fact]
    public void AnUnsupportedAnchorStartDoesNotStartTheRunAtItsEntry()
    {
        var op = new SessionOperator(PlayContextFactory.OneLine());

        var outcome = SessionMatcher.Match(op, [Sent("""{ "start": "the-inn" }""")]);

        AssertNotYetPlayable(outcome, "nothing sends start yet");
        Assert.Equal(PlayState.Initial, op.State);
        Assert.Equal(0, op.UnreadEventCount);
    }

    private static SessionOutcome Match(PlayContext context, params SessionEntry[] session) =>
        SessionMatcher.Match(new SessionOperator(context), [.. session]);

}
