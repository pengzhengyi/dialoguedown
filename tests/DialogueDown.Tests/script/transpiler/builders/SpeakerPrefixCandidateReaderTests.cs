using DialogueDown.Markdown;
using DialogueDown.Script.Transpiler.Builders;
using static DialogueDown.Tests.Support.MarkdownAstFactory;
using MarkdownInline = DialogueDown.Markdown.MarkdownInline;

namespace DialogueDown.Tests.Script.Transpiler.Builders;

public sealed class SpeakerPrefixCandidateReaderTests
{
    [Fact]
    public void TryReadStyled_APlainRunBeforeTheColon_ReturnsFalse()
    {
        // `Alice: hi` — an unstyled run is the normal speaker peel's business, not this reader's.
        MarkdownInline[] leading = [Text("Alice: hi")];

        Assert.False(SpeakerPrefixCandidateReader.TryReadStyled(leading, out _, out _));
    }

    [Fact]
    public void TryReadStyled_NoColon_ReturnsFalse()
    {
        // `*Alice* waves` — nothing terminates the run.
        MarkdownInline[] leading = [Emphasis(EmphasisKind.Italic, Text("Alice")), Text(" waves")];

        Assert.False(SpeakerPrefixCandidateReader.TryReadStyled(leading, out _, out _));
    }

    [Fact]
    public void TryReadStyled_StylingBeforeTheColon_ReadsThroughTheColon()
    {
        // `*Alice*: Hi.`
        MarkdownInline[] leading = [Emphasis(EmphasisKind.Italic, Text("Alice")), Text(": Hi.")];

        var read = SpeakerPrefixCandidateReader.TryReadStyled(leading, out var text, out _);

        Assert.True(read);
        Assert.Equal("Alice:", text);
    }

    [Fact]
    public void TryReadStyled_AColonInsideTheStyling_ReturnsFalse()
    {
        // `*Alice: hi*` — the styled run must end before the colon, but the colon is inside it.
        MarkdownInline[] leading = [Emphasis(EmphasisKind.Italic, Text("Alice: hi"))];

        Assert.False(SpeakerPrefixCandidateReader.TryReadStyled(leading, out _, out _));
    }

    [Fact]
    public void TryReadStyled_ASecondNonTextInlineInterruptsTheRun_ReturnsFalse()
    {
        // `*Alice* \`x\`: hi` — the code span has no plain text, so the run cannot cross it.
        MarkdownInline[] leading =
            [Emphasis(EmphasisKind.Italic, Text("Alice")), CodeSpan("x"), Text(": hi")];

        Assert.False(SpeakerPrefixCandidateReader.TryReadStyled(leading, out _, out _));
    }

    [Fact]
    public void TryReadStyled_StylingBeforeTheColon_SpanRunsFromTheFirstInlineToTheColon()
    {
        // `*Alice* #x: Hi.` built with distinct, offset spans: the first inline starts at 10 and the
        // colon sits at index 3 of the second inline at 17, so a default-span answer (0..) fails.
        var styled = Emphasis(EmphasisKind.Italic, Span(10, 7), Text("Alice"));
        var run = Text(" #x: Hi.", Span(17, 8));
        MarkdownInline[] leading = [styled, run];

        var read = SpeakerPrefixCandidateReader.TryReadStyled(leading, out var text, out var span);

        Assert.True(read);
        Assert.Equal("Alice #x:", text);
        Assert.Equal(10, span.Start); // the line's first inline
        Assert.Equal(21, span.End);   // the colon at 17 + 3, inclusive
    }

    [Fact]
    public void TryReadStyled_AColonEscapedAtTheRunsStart_ReturnsFalse()
    {
        // `*Alice*\: Hi.` — the escaped colon is literal, so it does not terminate the run. The run
        // begins with it, so the skip must apply at `colon == 0`, exactly as in the sibling reader.
        MarkdownInline[] leading =
        [
            Emphasis(EmphasisKind.Italic, Text("Alice")),
            TextEscaped(": Hi.", Span(8, 6)),
        ];

        Assert.False(SpeakerPrefixCandidateReader.TryReadStyled(leading, out _, out _));
    }

    [Fact]
    public void TryReadAfterLeadingInline_ATopLevelColonTerminatesTheRun()
    {
        // `Wave()` Alice: Hi.
        MarkdownInline[] leading = [CodeSpan("Wave()"), Text(" Alice: Hi.")];

        var read = SpeakerPrefixCandidateReader.TryReadAfterLeadingInline(leading, out var text, out _);

        Assert.True(read);
        Assert.Equal(" Alice:", text);
    }

    [Fact]
    public void TryReadAfterLeadingInline_ALeadingLinkIsSkipped_ReadsFromTheSecondInline()
    {
        // `[x](#target)` Alice: Hi. — a link has no plain text, so starting at index 0 would abort;
        // reading from index 1 is what lets the run be found.
        MarkdownInline[] leading = [Link("#target", Text("x")), Text(" Alice: Hi.")];

        var read = SpeakerPrefixCandidateReader.TryReadAfterLeadingInline(leading, out var text, out _);

        Assert.True(read);
        Assert.Equal(" Alice:", text);
    }

    [Fact]
    public void TryReadAfterLeadingInline_ASecondNonTextInlineInterruptsTheRun_ReturnsFalse()
    {
        // `Wave()` Alice [x](#x): Hi. — the link before the colon has no plain text.
        MarkdownInline[] leading =
            [CodeSpan("Wave()"), Text(" Alice"), Link("#x"), Text(": Hi.")];

        Assert.False(SpeakerPrefixCandidateReader.TryReadAfterLeadingInline(leading, out _, out _));
    }

    [Fact]
    public void TryReadAfterLeadingInline_AColonEscapedAtTheRunsStart_ReturnsFalse()
    {
        // `[x](url)\: Hi.` — the escaped colon is literal, so it does not terminate the run. The run
        // begins with it, so the skip must apply at `colon == 0`.
        MarkdownInline[] leading =
        [
            Link("#url", Text("x")),
            TextEscaped(": Hi.", Span(8, 6)),
        ];

        Assert.False(SpeakerPrefixCandidateReader.TryReadAfterLeadingInline(leading, out _, out _));
    }

    [Fact]
    public void TryReadAfterLeadingInline_FlattenedRun_IncludesTheColon()
    {
        // `Wave()` Alice: Hi. — the run is flattened across both trailing inlines, through the colon.
        MarkdownInline[] leading = [CodeSpan("Wave()"), Text(" Alice"), Text(": Hi.")];

        var read = SpeakerPrefixCandidateReader.TryReadAfterLeadingInline(leading, out var text, out _);

        Assert.True(read);
        Assert.Equal(" Alice:", text);
    }

    [Fact]
    public void TryReadAfterLeadingInline_ATopLevelColon_SpanRunsFromTheLeadingInlineToTheColon()
    {
        // `[x](#url)\#tag: hi` — the link starts at 4; the run's raw span starts one before its
        // content (a stripped leading backslash), so an implementation anchored at Span rather than
        // ContentSpan lands one short. The colon sits at index 4 of the content at 14.
        var link = Link("#url", Span(4, 9), Text("x"));
        var run = TextEscaped("#tag: hi", Span(13, 9));
        MarkdownInline[] leading = [link, run];

        var read = SpeakerPrefixCandidateReader.TryReadAfterLeadingInline(leading, out var text, out var span);

        Assert.True(read);
        Assert.Equal("#tag:", text);
        Assert.Equal(4, span.Start);  // the leading inline's start
        Assert.Equal(19, span.End);   // the colon at 14 + 4, inclusive
    }
}
