using DialogueDown.Common;
using DialogueDown.Markdown;
using DialogueDown.Script.Transpiler.Builders;
using static DialogueDown.Tests.Support.MarkdownAstFactory;
using MarkdownInline = DialogueDown.Markdown.MarkdownInline;
using TextInline = DialogueDown.Markdown.TextInline;

namespace DialogueDown.Tests.Script.Transpiler.Builders;

public sealed class SpeechQuotingTests
{
    [Fact]
    public void AQuotedSpeech_LosesItsEnclosingPair()
    {
        var speech = SpeechQuoting.Strip([Inline("\"Hi\"")]);

        Assert.Equal(["Hi"], Texts(speech));
    }

    [Fact]
    public void ALeadingSpace_IsWhatThePairIsFor()
    {
        var speech = SpeechQuoting.Strip([Inline("\" Hello\"")]);

        Assert.Equal([" Hello"], Texts(speech));
    }

    [Fact]
    public void InteriorQuotes_LeaveThePairAsWritten()
    {
        var speech = SpeechQuoting.Strip([Inline("\"Yes,\" he said, \"no.\"")]);

        Assert.Equal(["\"Yes,\" he said, \"no.\""], Texts(speech));
    }

    [Fact]
    public void EscapedEdgeQuotes_AreNotADelimiter()
    {
        var speech = SpeechQuoting.Strip([Escaped("\"Hi"), Escaped("\"")]);

        Assert.Equal(["\"Hi", "\""], Texts(speech));
    }

    [Fact]
    public void AnEscapedInteriorQuote_IsOrdinary()
    {
        // "a\"b" arrives as two inlines, because a literal run is split at the escape.
        var speech = SpeechQuoting.Strip([Inline("\"a"), Escaped("\"b\"")]);

        Assert.Equal(["a", "\"b"], Texts(speech));
    }

    [Fact]
    public void ALoneQuote_IsNotAPair()
    {
        var speech = SpeechQuoting.Strip([Inline("\"")]);

        Assert.Equal(["\""], Texts(speech));
    }

    [Fact]
    public void ASoftWrappedPair_Strips()
    {
        var speech = SpeechQuoting.Strip([Inline("\"Hello,"), LineBreak(), Inline("Bob!\"")]);

        Assert.Equal(["Hello,", "Bob!"], Texts(speech));
        Assert.Contains(speech, inline => inline is LineBreak);
    }

    [Fact]
    public void StylingInsideThePair_Strips()
    {
        var speech = SpeechQuoting.Strip(
            [Inline("\""), Emphasis(EmphasisKind.Bold, Text("Bold")), Inline("\"")]);

        var styled = Assert.Single(speech);
        Assert.IsType<EmphasisInline>(styled);
    }

    [Fact]
    public void StylingAroundThePair_LeavesIt()
    {
        var speech = SpeechQuoting.Strip([Emphasis(EmphasisKind.Bold, Text("\"Bold\""))]);

        Assert.Single(speech);
        Assert.Equal(["\"Bold\""], Texts(((EmphasisInline)speech[0]).Children));
    }

    [Fact]
    public void AGameCallInsideThePair_IsOpaque()
    {
        var speech = SpeechQuoting.Strip([Inline("\"say "), CodeSpan("f(\"x\")"), Inline("\"")]);

        Assert.Equal(["say "], Texts(speech));
        Assert.Contains(speech, inline => inline is CodeSpanInline);
    }

    [Fact]
    public void ATagAfterThePair_LeavesIt()
    {
        var speech = SpeechQuoting.Strip([Inline("\"Hi\" #tag")]);

        Assert.Equal(["\"Hi\" #tag"], Texts(speech));
    }

    [Fact]
    public void ClippedEdges_KeepBothSpans()
    {
        var speech = SpeechQuoting.Strip(
            [new TextInline("\"Hi\"", new SourceSpan(10, 4), new SourceSpan(10, 4))]);

        var text = Assert.IsType<TextInline>(Assert.Single(speech));
        Assert.Equal("Hi", text.Text);
        Assert.Equal(11, text.Span.Start);
        Assert.Equal(11, text.ContentSpan.Start);
        Assert.Equal(2, text.Span.Length);
    }

    [Fact]
    public void AnEscapedSigilAfterTheOpen_KeepsItsFlag()
    {
        // A real escaped run: the raw span holds the backslash the content starts past.
        var speech = SpeechQuoting.Strip(
            [
                new TextInline("\"", new SourceSpan(0, 1)),
                new TextInline(
                    "#tag\"", new SourceSpan(1, 6), new SourceSpan(2, 5),
                    isFirstCharacterEscaped: true),
            ]);

        var text = Assert.IsType<TextInline>(Assert.Single(speech));
        Assert.Equal("#tag", text.Text);
        Assert.True(text.IsFirstCharacterEscaped);
        Assert.Equal(1, text.Span.Start);
        Assert.Equal(5, text.Span.Length);
        Assert.Equal(2, text.ContentSpan.Start);
        Assert.Equal(4, text.ContentSpan.Length);
    }

    /// <summary>A top-level text inline spanning its own text, which the clip narrows.</summary>
    private static TextInline Inline(string text) => new(text, new SourceSpan(0, text.Length));

    private static string[] Texts(IReadOnlyList<MarkdownInline> inlines) =>
        [.. inlines.OfType<TextInline>().Select(text => text.Text)];

    /// <summary>An inline whose first character was escaped: its raw span holds the backslash.</summary>
    private static TextInline Escaped(string text) =>
        new(text, new SourceSpan(0, text.Length + 1), new SourceSpan(1, text.Length),
            isFirstCharacterEscaped: true);
}
