using System.Text.Json;
using System.Text.Json.Nodes;
using DialogueDown.Runtime.Protocol;
using DialogueDown.Runtime.Protocol.Readers;

namespace DialogueDown.Runtime.Tests.Protocol.Readers;

public sealed class NextReaderTests
{
    private readonly NextReader _reader = new();

    [Fact]
    public void Read_TheBareName_IsTheNextCommand() =>
        Assert.Equal(new Next(), _reader.Read(payload: null));

    [Fact]
    public void Read_APayloadBesideTheName_IsInvalidJson() =>
        Assert.Throws<JsonException>(() => _reader.Read(JsonNode.Parse("true")));
}
