using DialogueDown.Graph;
using DialogueDown.Tests.Support;
using static DialogueDown.Tests.Support.NodeIdAssert;

namespace DialogueDown.Tests.Graph;

public sealed class IndexNodeIdBuilderTests
{
    private readonly IndexNodeIdBuilder _builder = new();

    [Fact]
    public void Add_Null_Throws() =>
        Assert.Throws<ArgumentNullException>(() => _builder.Add(null!));

    [Fact]
    public void Add_AssignsIdsIncrementally_AndMemorizesEachBlock()
    {
        var blocks = Pipeline.Blocks("Alice: a\n\nBob: b");

        var first = _builder.Add(blocks[0]);
        var repeated = _builder.Add(blocks[0]);
        var second = _builder.Add(blocks[1]);

        Equal(0, first);
        Assert.Equal(first, repeated);
        Equal(1, second);
        Assert.Equal(first, _builder.Of(blocks[0]));
    }

    [Fact]
    public void AddEnd_AssignsOneMemorizedId()
    {
        var first = _builder.AddEnd();
        var repeated = _builder.AddEnd();

        Equal(0, first);
        Assert.Equal(first, repeated);
    }

    [Fact]
    public void Of_UnassignedBlock_Throws()
    {
        var block = Assert.Single(Pipeline.Blocks("Alice: a"));

        Assert.Throws<ArgumentException>(() => _builder.Of(block));
    }

    [Fact]
    public void Freeze_WithoutEnd_Throws() =>
        Assert.Throws<InvalidOperationException>(() => _builder.Freeze());

    [Fact]
    public void Freeze_ReturnsTheAssignments_AndPreventsFurtherAdditions()
    {
        var block = Assert.Single(Pipeline.Blocks("Alice: a"));
        var id = _builder.Add(block);
        var end = _builder.AddEnd();

        var map = _builder.Freeze();

        Assert.Equal(id, map.Of(block));
        Assert.Equal(end, map.End);
        Assert.Same(map, _builder.Freeze());
        Assert.Throws<InvalidOperationException>(() => _builder.Add(block));
    }
}
