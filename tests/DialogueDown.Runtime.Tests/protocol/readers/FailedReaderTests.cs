using System.Text.Json;
using System.Text.Json.Nodes;
using DialogueDown.Runtime.Protocol;
using DialogueDown.Runtime.Protocol.Readers;

namespace DialogueDown.Runtime.Tests.Protocol.Readers;

public sealed class FailedReaderTests
{
    private readonly FailedReader _reader = new();

    [Theory]
    [InlineData("\"the database refused\"", "the database refused")]
    [InlineData("\" \"", " ")]
    public void Read_TheHostsWords_IsAFailedCommandCarryingThem(string json, string explanation) =>
        Assert.Equal(new Failed(explanation), _reader.Read(JsonNode.Parse(json)));

    [Fact]
    public void Read_SomethingOtherThanWords_IsInvalidJson() =>
        Assert.Throws<JsonException>(() => _reader.Read(JsonNode.Parse("42")));

    [Fact]
    public void Read_NoPayload_IsInvalidJson() =>
        Assert.Throws<JsonException>(() => _reader.Read(payload: null));

    [Fact]
    public void Read_AnEmptyExplanation_IsInvalidJson() =>
        Assert.Throws<JsonException>(() => _reader.Read(JsonNode.Parse("\"\"")));
}
