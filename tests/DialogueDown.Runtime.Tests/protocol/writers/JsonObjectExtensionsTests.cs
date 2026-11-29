using System.Text.Json.Nodes;
using DialogueDown.Runtime.Protocol.Writers;

namespace DialogueDown.Runtime.Tests.Protocol.Writers;

public sealed class JsonObjectExtensionsTests
{
    [Fact]
    public void AddKeys_AnEmptyGroup_PreservesEarlierKeysWhenChaining()
    {
        var payload = new JsonObject().AddKeys("text", ["playerName"]);

        var result = payload
            .AddKeys("text", [])
            .AddKeys("number", ["Gold"]);

        Assert.Same(payload, result);
        Assert.Equal(2, result.Count);
        Assert.Equal("playerName", Assert.Single(result["text"]!.AsArray())!.GetValue<string>());
        Assert.Equal("Gold", Assert.Single(result["number"]!.AsArray())!.GetValue<string>());
    }
}
