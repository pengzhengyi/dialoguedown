using DialogueDown.Common;
using DialogueDown.Tests.Support;

namespace DialogueDown.Tests.Common;

public sealed class SourceSpanTests
{
    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(0, 5, 5)]
    [InlineData(3, 4, 7)]
    public void Constructor_ValidStartAndLength_ExposesStartLengthAndEnd(
        int start, int length, int expectedEnd)
    {
        var span = new SourceSpan(start, length);

        Assert.Equal(start, span.Start);
        Assert.Equal(length, span.Length);
        Assert.Equal(expectedEnd, span.End);
    }

    [Fact]
    public void Constructor_NegativeStart_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SourceSpan(-1, 1));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-5)]
    public void Constructor_NegativeLength_Throws(int length)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SourceSpan(0, length));
    }

    [Fact]
    public void Constructor_ZeroLength_IsAnEmptySpanAtTheStart()
    {
        var span = new SourceSpan(4, 0);

        Assert.Equal(4, span.Start);
        Assert.Equal(0, span.Length);
        Assert.Equal(4, span.End);
        Assert.True(span.IsEmpty);
    }

    [Fact]
    public void EmptyAt_ReturnsAZeroWidthSpanAtThePosition()
    {
        var span = SourceSpan.EmptyAt(7);

        Assert.Equal(7, span.Start);
        Assert.Equal(7, span.End);
        Assert.True(span.IsEmpty);
    }

    [Theory]
    [InlineData(0, 0, 1, 1)] // single character: [0, 1)
    [InlineData(3, 6, 4, 7)] // positions 3 through 6 inclusive: [3, 7)
    [InlineData(0, 4, 5, 5)] // positions 0 through 4 inclusive: [0, 5)
    public void Inclusive_EndNotBeforeStart_SpansThroughTheInclusiveEnd(
        int start, int endInclusive, int expectedLength, int expectedEnd)
    {
        var span = SourceSpan.Inclusive(start, endInclusive);

        Assert.Equal(start, span.Start);
        Assert.Equal(expectedLength, span.Length);
        Assert.Equal(expectedEnd, span.End);
    }

    [Theory]
    [InlineData(5, 4)] // end one before start
    [InlineData(3, 0)] // end well before start
    public void Inclusive_EndBeforeStart_Throws(int start, int endInclusive) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => SourceSpan.Inclusive(start, endInclusive));

    [Fact]
    public void Inclusive_NegativeStart_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => SourceSpan.Inclusive(-1, 2));

    [Fact]
    public void IsEmpty_NonZeroLength_IsFalse()
    {
        Assert.False(new SourceSpan(2, 3).IsEmpty);
    }

    [Fact]
    public void Equality_SameStartAndLength_AreEqual()
    {
        Assert.Equal(new SourceSpan(2, 3), new SourceSpan(2, 3));
    }

    [Fact]
    public void Equality_DifferentStartOrLength_AreNotEqual()
    {
        Assert.NotEqual(new SourceSpan(2, 3), new SourceSpan(2, 4));
        Assert.NotEqual(new SourceSpan(2, 3), new SourceSpan(1, 3));
    }

    [Theory]
    [InlineData(0, 2, 2, 3, 0, 5)] // contiguous: [0,2) through [2,5)
    [InlineData(0, 2, 6, 1, 0, 7)] // gapped: [0,2) through [6,7), spanning the gap
    [InlineData(3, 4, 3, 4, 3, 7)] // single span: covers itself
    public void Covering_EndFollowsStart_SpansFromStartBeginningToEndEnding(
        int startPos, int startLen, int endPos, int endLen, int expectedStart, int expectedEnd)
    {
        var covering = SourceSpan.Covering(new SourceSpan(startPos, startLen), new SourceSpan(endPos, endLen));

        Assert.Equal(expectedStart, covering.Start);
        Assert.Equal(expectedEnd, covering.End);
    }

    [Theory]
    [InlineData(5, 2, 1, 2)] // end begins before start
    [InlineData(2, 5, 3, 1)] // end ends before start ends
    public void Covering_EndPrecedesStart_Throws(
        int startPos, int startLen, int endPos, int endLen) =>
        Assert.Throws<ArgumentException>(
            () => SourceSpan.Covering(new SourceSpan(startPos, startLen), new SourceSpan(endPos, endLen)));

    [Fact]
    public void Covering_ASingleNode_CoversThatNodesSpan()
    {
        var covering = SourceSpan.Covering([new Spanned(new SourceSpan(3, 4))]);

        Assert.Equal(3, covering.Start);
        Assert.Equal(7, covering.End);
    }

    [Fact]
    public void Covering_NodesInOrder_SpansFromTheFirstThroughTheLast()
    {
        var covering = SourceSpan.Covering(
        [
            new Spanned(new SourceSpan(0, 2)),
            new Spanned(new SourceSpan(2, 3)),
            new Spanned(new SourceSpan(8, 1)), // a gap before the last node is still covered
        ]);

        Assert.Equal(0, covering.Start);
        Assert.Equal(9, covering.End);
    }

    [Fact]
    public void Covering_NoNodes_Throws() =>
        Assert.Throws<ArgumentException>(() => SourceSpan.Covering([]));

    [Fact]
    public void Covering_NullNodes_Throws() =>
        Assert.Throws<ArgumentNullException>(() => SourceSpan.Covering(null!));

    [Theory]
    [InlineData(2, 6)] // itself
    [InlineData(3, 2)] // strictly inside
    [InlineData(2, 1)] // sharing the start
    [InlineData(7, 1)] // sharing the end
    [InlineData(2, 0)] // empty, at the start
    [InlineData(8, 0)] // empty, at the end
    public void Contains_ASpanWithinIt_IsTrue(int start, int length) =>
        Assert.True(new SourceSpan(2, 6).Contains(new SourceSpan(start, length)));

    [Theory]
    [InlineData(1, 3)] // starts before it
    [InlineData(6, 3)] // ends after it
    [InlineData(1, 8)] // around it
    [InlineData(9, 1)] // after it
    [InlineData(9, 0)] // empty, past the end
    public void Contains_ASpanReachingOutside_IsFalse(int start, int length) =>
        Assert.False(new SourceSpan(2, 6).Contains(new SourceSpan(start, length)));

    [Theory]
    [InlineData("[Go]", "Go")] // no whitespace at the edges: unchanged
    [InlineData("[  Go]", "Go")] // leading
    [InlineData("[Go \t]", "Go")] // trailing, of any kind
    [InlineData("[ Go now ]", "Go now")] // both edges; the space inside is kept
    [InlineData(" [Go] ", "Go")] // whitespace outside the span is not its to trim
    public void TrimWhitespace_DropsWhitespaceAtEitherEdgeOfTheCoveredText(
        string source, string expected)
    {
        var span = BetweenBrackets(source);

        var trimmed = span.TrimWhitespace(source);

        Assert.Equal(expected, SourceText.At(source, trimmed));
    }

    [Fact]
    public void TrimWhitespace_OnlyWhitespace_IsTheEmptySpanAtItsStart()
    {
        const string Source = "[   ]";

        var trimmed = BetweenBrackets(Source).TrimWhitespace(Source);

        Assert.Equal(SourceSpan.EmptyAt(1), trimmed); // just after "["
    }

    [Fact]
    public void TrimWhitespace_EmptySpan_IsUnchanged()
    {
        var trimmed = SourceSpan.EmptyAt(1).TrimWhitespace("[]");

        Assert.Equal(SourceSpan.EmptyAt(1), trimmed);
    }

    [Fact]
    public void TrimWhitespace_NullSource_Throws() =>
        Assert.Throws<ArgumentNullException>(() => SourceSpan.EmptyAt(0).TrimWhitespace(null!));

    /// <summary>
    /// The span of the text between the <c>[</c> and <c>]</c> that mark it in
    /// <paramref name="source"/>: in <c>[ Go ]</c>, the span of <c> Go </c>. The brackets must
    /// hold at least one character.
    /// </summary>
    private static SourceSpan BetweenBrackets(string source) =>
        SourceSpan.Inclusive(
            source.IndexOf('[', StringComparison.Ordinal) + 1,
            source.IndexOf(']', StringComparison.Ordinal) - 1);

    private sealed record Spanned(SourceSpan Span) : ISpanned;
}
