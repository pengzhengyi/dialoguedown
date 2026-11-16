using System.Text.Json;
using System.Text.Json.Nodes;
using DialogueDown.Runtime.Protocol;
using DialogueDown.Runtime.Protocol.Readers;

namespace DialogueDown.Runtime.Tests.Protocol.Readers;

public sealed class ChooseReaderTests
{
    private readonly ChooseReader _reader = new();

    [Fact]
    public void Read_APosition_IsAChooseCommandTakingIt() =>
        Assert.Equal(new Choose(0), _reader.Read(JsonNode.Parse("0")));

    [Fact]
    public void Read_APositionPastAnyMenu_IsTakenAsWritten() =>
        // Whether the menu has that option is the runner's to say, so a fixture can expect it to
        // refuse one it never offered.
        Assert.Equal(new Choose(7), _reader.Read(JsonNode.Parse("7")));

    [Fact]
    public void Read_ANegativePosition_IsInvalidJson() =>
        Assert.Throws<JsonException>(() => _reader.Read(JsonNode.Parse("-1")));

    [Fact]
    public void Read_ALabelInsteadOfAPosition_IsInvalidJson() =>
        // Two options can share a label, so an option is chosen by where it was written.
        Assert.Throws<JsonException>(() => _reader.Read(JsonNode.Parse("\"Go east\"")));

    [Fact]
    public void Read_AFraction_IsInvalidJson() =>
        Assert.Throws<JsonException>(() => _reader.Read(JsonNode.Parse("1.5")));

    [Fact]
    public void Read_NoPositionAtAll_IsInvalidJson() =>
        Assert.Throws<JsonException>(() => _reader.Read(payload: null));
}
