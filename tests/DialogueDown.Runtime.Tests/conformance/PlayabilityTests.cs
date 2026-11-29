using System.Collections.Immutable;
using DialogueDown.Conformance;
using DialogueDown.Playbook.Nodes;
using DialogueDown.TestSupport;
using static DialogueDown.Runtime.Tests.Conformance.PlayabilityAssert;
using static DialogueDown.Runtime.Tests.Conformance.SessionEntries;

namespace DialogueDown.Runtime.Tests.Conformance;

public sealed class PlayabilityTests
{
    [Fact]
    public void CanPlay_ASendSomeReaderOwns_Is()
    {
        AssertPlayable(SentCommand("next"));
    }

    [Theory]
    [InlineData("\"frobnicate\"")]
    [InlineData("""{ "start": true }""")]
    [InlineData("""{ "next": null }""")]
    public void CanPlay_AnInvalidSend_IsAFixtureBug(string json)
    {
        var send = Sent(json);

        Assert.Throws<InvalidFixtureException>(() => Playability.CanPlay(send));
    }

    [Fact]
    public void CanPlay_AnExpectation_Is()
    {
        // Its claims are checked where they are read, so the entry itself is always takeable.
        AssertPlayable(Expected("""{ "ended": true }"""));
    }

    [Fact]
    public void CanPlay_AnExpectationNobodyCanCheck_IsNot()
    {
        // A key no matcher owns would end the run where it is read, so the screen reports it before
        // the run starts.
        AssertNotPlayable(Expected("""{ "invalidated": {} }"""));
    }

    [Theory]
    [InlineData("\"describe\"", "nothing sends describe yet")]
    [InlineData("""{ "start": "the-inn" }""", "nothing sends start yet")]
    public void WhyNotPlayable_OfAnUnsupportedSend_NamesItsCommand(string json, string reason)
    {
        AssertNotPlayable(Sent(json), reason);
    }

    [Fact]
    public void WhyNotPlayable_OfWhatCanBeTaken_IsEmpty()
    {
        AssertPlayable(SentCommand("next"));
        AssertPlayable(Expected("""{ "ended": true }"""));
    }

    [Fact]
    public void WhyNotPlayable_OfAnExpectation_NamesEachClaimNobodyChecks()
    {
        var session = ImmutableArray.Create<SessionEntry>(
            Expected("""{ "invalidated": {}, "frobnicate": true }"""));

        AssertNotPlayable(session, "nothing checks invalidated yet", "nothing checks frobnicate yet");
    }

    [Fact]
    public void WhyNotPlayable_OfASession_NamesEachUnsupportedCommandOnce()
    {
        var session = ImmutableArray.Create<SessionEntry>(
            SentCommand("next"),
            SentCommand("describe"),
            SentCommand("describe"),
            Sent("""{ "start": "the-inn" }"""),
            Sent("""{ "start": "the-gate" }"""));

        AssertNotPlayable(session, "nothing sends describe yet", "nothing sends start yet");
    }

    [Fact]
    public void WhatTheHarnessDeclines_IsWhatTheRunnerCannotPlay()
    {
        // The harness screens a playbook before stepping, and the screen restates what the runner
        // can play, so the two must agree: on every kind, and on each way a menu or a random choice
        // asks the world.
        foreach (var (name, node) in EveryKindAndEachNodeThatAsksTheWorld())
        {
            var unplayable = node.IsUnplayableKind();

            Assert.True(
                Playability.CanPlay(node) == !unplayable,
                $"{name}: the harness calls it "
                    + $"{(Playability.CanPlay(node) ? "playable" : "unplayable")}, "
                    + $"but the runner {(unplayable ? "cannot play it" : "can")}.");
        }
    }

    [Fact]
    public void TheKinds_CoverEveryNodeTheFormatDefines()
    {
        // Guards the guard: a list that stopped naming kinds would leave the check above agreeing
        // about nothing.
        UnionCoverageAssert.AssertCoversEveryMember<Node>(PlayContextFactory.OneOfEveryNodeKind());
    }

    /// <summary>
    /// One node of every kind, named by its kind, and each menu and random choice that asks the
    /// world, named by the scenario that builds it.
    /// </summary>
    /// <returns>Each node, with the name a failure reports it by.</returns>
    private static IEnumerable<(string Name, Node Node)> EveryKindAndEachNodeThatAsksTheWorld() =>
    [
        .. PlayContextFactory.OneOfEveryNodeKind().Select(node => (node.GetType().Name, node)),
        (
            nameof(PlayContextFactory.AMenuWithAConditionalOption),
            PlayContextFactory.AMenuWithAConditionalOption()),
        (nameof(PlayContextFactory.AMenuWithAQueryInALabel), PlayContextFactory.AMenuWithAQueryInALabel()),
        (
            nameof(PlayContextFactory.ARandomChoiceWithAGuardedRandomOption),
            PlayContextFactory.ARandomChoiceWithAGuardedRandomOption()),
        (nameof(PlayContextFactory.ARandomChoiceWithAKeyWeight), PlayContextFactory.ARandomChoiceWithAKeyWeight()),
    ];
}
