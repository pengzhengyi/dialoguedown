using System.Text.Json;
using System.Text.Json.Nodes;
using DialogueDown.Runtime.Protocol;
using DialogueDown.Runtime.Protocol.Readers;

namespace DialogueDown.Runtime.Tests.Protocol.Readers;

public sealed class StartReaderTests
{
    private readonly StartReader _reader = new();

    [Fact]
    public void Read_TheBareName_IsTheStartCommand() =>
        Assert.Equal(new Start(), _reader.Read(payload: null));

    [Fact]
    public void Read_AnAnchor_IsNotSupported() =>
        Assert.Throws<NotSupportedException>(() => _reader.Read(JsonNode.Parse("\"the-inn\"")));

    [Theory]
    [InlineData("true")]
    [InlineData("42")]
    [InlineData("{}")]
    [InlineData("[]")]
    public void Read_AnAnchorThatIsNotText_IsInvalidJson(string json) =>
        Assert.Throws<JsonException>(() => _reader.Read(JsonNode.Parse(json)));
}
