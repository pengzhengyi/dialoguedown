using DialogueDown.Conformance;
using DialogueDown.Runtime.Protocol;
using static DialogueDown.Runtime.Tests.Conformance.SessionEntries;

namespace DialogueDown.Runtime.Tests.Conformance;

public sealed class CommandsTests
{
    [Fact]
    public void TryRead_Start_IsTheStartCommand()
    {
        AssertReadableCommand<Start>("\"start\"");
    }

    [Fact]
    public void TryRead_Next_IsTheNextCommand()
    {
        AssertReadableCommand<Next>("\"next\"");
    }

    [Fact]
    public void TryRead_Done_IsTheDoneCommand()
    {
        AssertReadableCommand<Done>("\"done\"");
    }

    [Fact]
    public void TryRead_Failed_IsTheFailedCommand()
    {
        AssertReadableCommand<Failed>("""{ "failed": "the database refused" }""");
    }

    [Fact]
    public void TryRead_FailedWithoutAnExplanation_IsAFixtureBug()
    {
        AssertReadThrows<InvalidFixtureException>("""{ "failed": "" }""");
    }

    [Fact]
    public void TryRead_Choose_IsTheChooseCommand()
    {
        AssertReadableCommand<Choose>("""{ "choose": 0 }""");
    }

    [Fact]
    public void TryRead_ChooseWithANegativePosition_IsAFixtureBug()
    {
        AssertReadThrows<InvalidFixtureException>("""{ "choose": -1 }""");
    }

    [Fact]
    public void TryRead_Drawn_IsTheDrawnCommand()
    {
        AssertReadableCommand<Drawn>("""{ "drawn": 0.7 }""");
    }

    [Fact]
    public void TryRead_DrawnWrittenAsWords_IsAFixtureBug()
    {
        AssertReadThrows<InvalidFixtureException>("""{ "drawn": "0.7" }""");
    }

    [Fact]
    public void TryRead_ASupplyWithANullAnswer_IsAFixtureBug()
    {
        AssertReadThrows<InvalidFixtureException>("""{ "supply": { "Alice.HasKey": null } }""");
    }

    [Fact]
    public void TryRead_Describe_IsNotPlayedYet()
    {
        AssertNotReadable("\"describe\"");
    }

    [Fact]
    public void TryRead_AnAnchorStart_IsNotPlayedYet()
    {
        AssertNotReadable("""{ "start": "the-inn" }""");
    }

    [Fact]
    public void TryRead_AnUnknownName_IsAFixtureBug()
    {
        AssertReadThrows<InvalidFixtureException>("\"frobnicate\"");
    }

    [Fact]
    public void TryRead_AnUnknownKey_IsAFixtureBug()
    {
        AssertReadThrows<InvalidFixtureException>("""{ "frobnicate": 1 }""");
    }

    [Theory]
    [InlineData("""{ "next": true }""")]
    [InlineData("""{ "done": true }""")]
    [InlineData("""{ "next": null }""")]
    [InlineData("""{ "done": null }""")]
    public void TryRead_APayloadAfterABareCommand_IsAFixtureBug(string json)
    {
        AssertReadThrows<InvalidFixtureException>(json);
    }

    [Fact]
    public void TryRead_ANumber_IsAFixtureBug()
    {
        AssertReadThrows<InvalidFixtureException>("42");
    }

    [Fact]
    public void NameOf_ABareCommand_IsTheCommand()
    {
        Assert.Equal("frobnicate", Commands.NameOf(SentCommand("frobnicate")));
    }

    [Fact]
    public void NameOf_AShapedSend_IsTheKeyItIsSentUnder()
    {
        // Two payloads of one unknown command share one name, so the screen reports one gap.
        Assert.Equal("frobnicate", Commands.NameOf(Sent("""{ "frobnicate": 0 }""")));
        Assert.Equal("frobnicate", Commands.NameOf(Sent("""{ "frobnicate": 1 }""")));
    }

    [Fact]
    public void NameOf_AMessageNamingNoCommand_IsTheMessage()
    {
        Assert.Equal("42", Commands.NameOf(Sent("42")));
    }

    [Fact]
    public void IsStart_ABareStart_OpensTheRun()
    {
        Assert.True(Commands.IsStart(SentCommand("start")));
    }

    [Fact]
    public void IsStart_ASendNamingWhereToBegin_OpensTheRun()
    {
        Assert.True(Commands.IsStart(Sent("""{ "start": {} }""")));
    }

    [Fact]
    public void IsStart_ASendNamingSomethingElse_DoesNot()
    {
        Assert.False(Commands.IsStart(Sent("""{ "choose": 0 }""")));
    }

    [Fact]
    public void IsStart_ABareCommand_DoesNot()
    {
        Assert.False(Commands.IsStart(Sent("\"next\"")));
    }

    private static void AssertNotReadable(string jsonMessage)
    {
        Assert.False(Commands.TryRead(Sent(jsonMessage), out _));
    }

    private static void AssertReadThrows<TException>(string jsonMessage)
        where TException : Exception
    {
        Assert.Throws<TException>(() => Commands.TryRead(Sent(jsonMessage), out _));
    }

    private static void AssertReadableCommand<TCommand>(string jsonCommand)
    where TCommand : Command
    {
        Assert.True(Commands.TryRead(Sent(jsonCommand), out var command));
        Assert.IsType<TCommand>(command);
    }
}
