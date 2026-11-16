using System.Text.Json;
using System.Text.Json.Nodes;
using DialogueDown.Runtime.Protocol;
using DialogueDown.Runtime.Protocol.Readers;

namespace DialogueDown.Runtime.Tests.Protocol.Readers;

public sealed class DrawnReaderTests
{
    private readonly DrawnReader _reader = new();

    [Fact]
    public void Read_ADraw_IsADrawnCommandCarryingIt() =>
        Assert.Equal(new Drawn(0.7), _reader.Read(JsonNode.Parse("0.7")));

    [Fact]
    public void Read_AWholeNumber_IsADrawnCommandCarryingIt() =>
        // A draw of 1 is the top of the range, and a fixture may write it without a decimal point.
        Assert.Equal(new Drawn(1.0), _reader.Read(JsonNode.Parse("1")));

    [Fact]
    public void Read_ADrawOutsideZeroToOne_IsTakenAsWritten() =>
        // Whether the run can take the draw is the runner's to say, so a fixture can expect it to
        // refuse one.
        Assert.Equal(new Drawn(1.5), _reader.Read(JsonNode.Parse("1.5")));

    [Fact]
    public void Read_ADrawWrittenAsWords_IsInvalidJson() =>
        Assert.Throws<JsonException>(() => _reader.Read(JsonNode.Parse("\"0.7\"")));

    [Fact]
    public void Read_NoDrawAtAll_IsInvalidJson() =>
        Assert.Throws<JsonException>(() => _reader.Read(payload: null));
}
