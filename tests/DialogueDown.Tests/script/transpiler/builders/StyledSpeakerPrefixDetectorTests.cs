using DialogueDown.Compilation;
using DialogueDown.Configuration;
using DialogueDown.Diagnostics;
using DialogueDown.Markdown;
using DialogueDown.Script.Transpiler.Builders;
using DialogueDown.Tests.Support;

namespace DialogueDown.Tests.Script.Transpiler.Builders;

public sealed class StyledSpeakerPrefixDetectorTests
{
    [Fact]
    public void Report_AnItalicName_ReportsAStyledSpeakerPrefixWarning()
    {
        var diagnostic = Assert.Single(Check(Italic(Text("Alice")), Text(": Hello there.")));

        Assert.Equal(DiagnosticCatalog.StyledSpeakerPrefix.Code, diagnostic.Descriptor.Code);
        Assert.Equal(DiagnosticCategory.Syntax, diagnostic.Descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Equal("Alice:", Assert.Single(diagnostic.MessageArguments));
    }

    [Fact]
    public void Report_ABoldName_Reports() =>
        Assert.Single(Check(Emphasis(EmphasisKind.Bold, Text("Bob")), Text(": Hi")));

    [Fact]
    public void Report_AStrikethroughName_Reports() =>
        Assert.Single(Check(Emphasis(EmphasisKind.Strikethrough, Text("Ghost")), Text(": ...")));

    [Fact]
    public void Report_ABoldItalicName_Reports() =>
        // Nested emphasis: PlainText recurses through both layers to the name.
        Assert.Single(Check(Emphasis(EmphasisKind.Bold, Italic(Text("Carol"))), Text(": hi")));

    [Fact]
    public void Report_AStyledNameWithATag_Reports()
    {
        var diagnostic = Assert.Single(Check(Italic(Text("Alice")), Text(" #excited: hi")));

        Assert.Equal("Alice #excited:", Assert.Single(diagnostic.MessageArguments));
    }

    [Fact]
    public void Report_StylingWithinTheName_Reports()
    {
        // Only part of the name is styled, but the flattened run is still a prefix.
        var diagnostic = Assert.Single(Check(Text("A"), Italic(Text("l")), Text("ice: hi")));

        Assert.Equal("Alice:", Assert.Single(diagnostic.MessageArguments));
    }

    [Fact]
    public void Report_AFullyStyledLine_ReportsNothing() =>
        // The colon is inside the styling, so the styled run does not end before it.
        Assert.Empty(Check(Italic(Text("Alice: hi"))));

    [Fact]
    public void Report_AnUnstyledPrefixShape_ReportsNothing() =>
        // No styling means an ordinary line, not a mis-styled prefix.
        Assert.Empty(Check(Text("hello: world")));

    [Fact]
    public void Report_AStyledNonName_ReportsNothing() =>
        // A multi-word run is not a valid speaker name, so it does not parse as a prefix.
        Assert.Empty(Check(Italic(Text("the great")), Text(": hi")));

    [Fact]
    public void Report_AStyledRunWithoutAColon_ReportsNothing() =>
        Assert.Empty(Check(Italic(Text("Alice")), Text(" waves")));

    [Fact]
    public void Compiling_AStyledSpeakerPrefix_LocatesTheWarningAtTheWouldBePrefix()
    {
        var source = "*Alice*: Hello there.";

        var compiler = ScriptCompilerFactory.CreateDefault(
            CompilerOptions.Default with { Mode = CompilationMode.BestEffort });
        var diagnostic = Assert.Single(
            compiler.Compile(source).LocatedDiagnostics,
            located => located.Code == DiagnosticCatalog.StyledSpeakerPrefix.Code);

        Assert.Equal(
            "*Alice*:",
            source.Substring(diagnostic.StartOffset, diagnostic.EndOffset - diagnostic.StartOffset));
    }

    [Fact]
    public void Compiling_AStyledSpeakerPrefixInsideAChoiceOption_ReportsTheWarning()
    {
        var source = """
            Alice: Pick one.
            - *Bob*: Left.
            """;

        var compiler = ScriptCompilerFactory.CreateDefault(
            CompilerOptions.Default with { Mode = CompilationMode.BestEffort });
        var diagnostic = Assert.Single(
            compiler.Compile(source).LocatedDiagnostics,
            located => located.Code == DiagnosticCatalog.StyledSpeakerPrefix.Code);

        Assert.Equal(
            "*Bob*:",
            source.Substring(diagnostic.StartOffset, diagnostic.EndOffset - diagnostic.StartOffset));
    }

    // DLG1115 — a speaker prefix after a leading non-text inline (a game call, link, or image).
    // The detector steps over the leading inline and probes the run that follows. The cases below
    // mirror the design note's testability table; the descriptor lands with the fix, so the code
    // is compared as a string until then.
    //
    // The note's last case — that the corrected examples/visual-novel.dialogue.md binds lines 28
    // and 76 to Yuki with no DLG1115 — is held for unit 4, which makes that correction. It depends
    // on the example edit, not on this detector, so it cannot go green on unit 3's work alone.

    [Fact]
    public void Report_APlainPrefixAfterAGameCall_ReportsTheNonTextInlineWarning()
    {
        var diagnostic = Assert.Single(Check(CodeSpan("Wave()"), Text(" Alice: Hi.")));

        Assert.Equal("DLG1115", diagnostic.Descriptor.Code);
        Assert.Equal(DiagnosticCategory.Syntax, diagnostic.Descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
    }

    [Fact]
    public void Report_AStyledPrefixAfterAGameCall_ReportsTheNonTextInlineWarning() =>
        Assert.Equal(
            "DLG1115",
            Assert.Single(Check(CodeSpan("Wave()"), Text(" "), Italic(Text("Alice")), Text(": Hi.")))
                .Descriptor.Code);

    [Fact]
    public void Report_AGameCallWithNoPrefixShape_ReportsNothing() =>
        // The call is followed by ordinary speech, not a prefix shape.
        Assert.Empty(Check(CodeSpan("Wave()"), Text(" Hello there.")));

    [Fact]
    public void Report_ALinkFollowedByAPrefixShape_ReportsTheNonTextInlineWarning() =>
        Assert.Equal(
            "DLG1115",
            Assert.Single(Check(Link(Text("x")), Text(" Alice: Hi."))).Descriptor.Code);

    [Fact]
    public void Report_AnImageFollowedByAPrefixShape_ReportsTheNonTextInlineWarning() =>
        Assert.Equal(
            "DLG1115",
            Assert.Single(Check(Image(Text("x")), Text(" Alice: Hi."))).Descriptor.Code);

    [Fact]
    public void Report_ACallAndALink_ChooseDifferentMessages()
    {
        // One code, two messages: the remedy is chosen by the leading inline's kind.
        var call = Assert.Single(Check(CodeSpan("Wave()"), Text(" Alice: Hi.")));
        var link = Assert.Single(Check(Link(Text("x")), Text(" Alice: Hi.")));

        Assert.NotEqual(call.MessageArguments, link.MessageArguments);
    }

    [Fact]
    public void Compiling_APlainPrefixAfterAGameCall_ReportsTheWarningAtThePrefix()
    {
        var source = "`Wave()` Alice: Hi.";

        var diagnostic = Assert.Single(
            BestEffortDiagnostics(source),
            located => located.Code == "DLG1115");

        Assert.Contains(
            "Alice:",
            source.Substring(diagnostic.StartOffset, diagnostic.EndOffset - diagnostic.StartOffset));
    }

    [Fact]
    public void Compiling_ASpeakerBeforeALink_ReportsNoNonTextInlineWarning()
    {
        // The speaker is first, so the link belongs to the speech and the peel succeeds.
        Assert.DoesNotContain(
            BestEffortDiagnostics("Alice: [x](url) Hi"),
            located => located.Code == "DLG1115");
    }

    [Fact]
    public void Compiling_ALinkBeforeAnEscapedColonPrefix_ReportsNoNonTextInlineWarning()
    {
        // The escaped colon keeps the whole line as speech, so there is no prefix shape to report.
        Assert.DoesNotContain(
            BestEffortDiagnostics(@"[x](url) Alice\: Hi."),
            located => located.Code == "DLG1115");
    }

    [Fact]
    public void Compiling_AConditionBeforeAPlainPrefix_ReportsNoNonTextInlineWarning()
    {
        // PeelCondition runs first, so the leading code span is the line's condition, not a
        // non-text inline ahead of a prefix.
        Assert.DoesNotContain(
            BestEffortDiagnostics("`Alice.HasMap?` Alice: Hi."),
            located => located.Code == "DLG1115");
    }

    [Fact]
    public void Compiling_APlainSpeakerPrefix_ReportsNoNonTextInlineWarning() =>
        Assert.DoesNotContain(
            BestEffortDiagnostics("Alice: Hi."),
            located => located.Code == "DLG1115");

    private static IReadOnlyList<LocatedDiagnostic> BestEffortDiagnostics(string source)
    {
        var compiler = ScriptCompilerFactory.CreateDefault(
            CompilerOptions.Default with { Mode = CompilationMode.BestEffort });
        return compiler.Compile(source).LocatedDiagnostics;
    }

    private static IReadOnlyList<Diagnostic> Check(params MarkdownInline[] leading)
    {
        var bag = new DiagnosticBag();
        StyledSpeakerPrefixDetector.Report(leading, bag);
        return bag.Diagnostics;
    }

    private static TextInline Text(string text) => new(text, SourceSpanFactory.Span());

    private static CodeSpanInline CodeSpan(string content) => new(content, SourceSpanFactory.Span());

    private static LinkInline Link(params MarkdownInline[] label) =>
        new("#target", label.Length == 0 ? [Text("x")] : label, SourceSpanFactory.Span());

    private static ImageInline Image(params MarkdownInline[] alt) =>
        new("image.png", alt.Length == 0 ? [Text("x")] : alt, SourceSpanFactory.Span());

    private static EmphasisInline Italic(params MarkdownInline[] children) =>
        Emphasis(EmphasisKind.Italic, children);

    private static EmphasisInline Emphasis(EmphasisKind kind, params MarkdownInline[] children) =>
        new(kind, children, SourceSpanFactory.Span());
}
