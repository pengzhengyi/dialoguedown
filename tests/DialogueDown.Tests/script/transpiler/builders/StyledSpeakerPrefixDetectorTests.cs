using DialogueDown.Compilation;
using DialogueDown.Configuration;
using DialogueDown.Diagnostics;
using DialogueDown.Markdown;
using DialogueDown.Script.Transpiler.Builders;
using DialogueDown.Tests.Support;
using static DialogueDown.Tests.Support.DiagnosticsAssert;

namespace DialogueDown.Tests.Script.Transpiler.Builders;

public sealed class StyledSpeakerPrefixDetectorTests
{
    [Fact]
    public void Report_AnItalicName_ReportsAStyledSpeakerPrefixWarning()
    {
        // `*Alice*: Hello there.`
        var diagnostic = AssertReported(
            Check(Italic(Text("Alice")), Text(": Hello there.")),
            DiagnosticCatalog.StyledSpeakerPrefix);

        Assert.Equal(DiagnosticCategory.Syntax, diagnostic.Descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Equal("Alice:", Assert.Single(diagnostic.MessageArguments));
    }

    [Fact]
    public void Report_ABoldName_Reports() =>
        // `**Bob**: Hi`
        AssertReported(
            Check(Emphasis(EmphasisKind.Bold, Text("Bob")), Text(": Hi")),
            DiagnosticCatalog.StyledSpeakerPrefix);

    [Fact]
    public void Report_AStrikethroughName_Reports() =>
        // `~~Ghost~~: ...`
        AssertReported(
            Check(Emphasis(EmphasisKind.Strikethrough, Text("Ghost")), Text(": ...")),
            DiagnosticCatalog.StyledSpeakerPrefix);

    [Fact]
    public void Report_ABoldItalicName_Reports() =>
        // `***Carol***: hi` — nested emphasis: PlainText recurses through both layers to the name.
        AssertReported(
            Check(Emphasis(EmphasisKind.Bold, Italic(Text("Carol"))), Text(": hi")),
            DiagnosticCatalog.StyledSpeakerPrefix);

    [Fact]
    public void Report_AStyledNameWithATag_Reports()
    {
        // `*Alice* #excited: hi`
        var diagnostic = AssertReported(
            Check(Italic(Text("Alice")), Text(" #excited: hi")),
            DiagnosticCatalog.StyledSpeakerPrefix);

        Assert.Equal("Alice #excited:", Assert.Single(diagnostic.MessageArguments));
    }

    [Fact]
    public void Report_StylingWithinTheName_Reports()
    {
        // `A*l*ice: hi` — only part of the name is styled, but the flattened text is still a prefix.
        var diagnostic = AssertReported(
            Check(Text("A"), Italic(Text("l")), Text("ice: hi")),
            DiagnosticCatalog.StyledSpeakerPrefix);

        Assert.Equal("Alice:", Assert.Single(diagnostic.MessageArguments));
    }

    [Fact]
    public void Report_AFullyStyledLine_ReportsNothing() =>
        // The colon is inside the styling, so the styled text does not end before it.
        Assert.Empty(Check(Italic(Text("Alice: hi"))));

    [Fact]
    public void Report_AnUnstyledPrefixShape_ReportsNothing() =>
        // No styling means an ordinary line, not a mis-styled prefix.
        Assert.Empty(Check(Text("hello: world")));

    [Fact]
    public void Report_AStyledNonName_ReportsNothing() =>
        // `*the great*: hi` — several words are not a valid speaker name, so they do not parse as a prefix.
        Assert.Empty(Check(Italic(Text("the great")), Text(": hi")));

    [Fact]
    public void Report_StyledTextWithoutAColon_ReportsNothing() =>
        // `*Alice* waves`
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

    [Fact]
    public void Compiling_AnEscapedColonAfterAnItalicName_ReportsNoStyledSpeakerPrefixWarning() =>
        // `*Alice*\: Hi.` — the escaped `:` is literal, so the styled run is not a prefix shape.
        Assert.DoesNotContain(
            BestEffortDiagnostics(@"*Alice*\: Hi."),
            located => located.Code == DiagnosticCatalog.StyledSpeakerPrefix.Code);

    [Fact]
    public void Compiling_AnEscapedColonAfterABoldName_ReportsNoStyledSpeakerPrefixWarning() =>
        // `**Alice**\: Hi.` — same literal colon under bold styling.
        Assert.DoesNotContain(
            BestEffortDiagnostics(@"**Alice**\: Hi."),
            located => located.Code == DiagnosticCatalog.StyledSpeakerPrefix.Code);

    [Fact]
    public void Compiling_AnUnescapedStyledName_StillReportsTheStyledSpeakerPrefixWarning() =>
        // The regression guard: an unescaped styled prefix must not go quiet.
        Assert.Contains(
            BestEffortDiagnostics("*Alice*: Hi."),
            located => located.Code == DiagnosticCatalog.StyledSpeakerPrefix.Code);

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

    private static EmphasisInline Italic(params MarkdownInline[] children) =>
        Emphasis(EmphasisKind.Italic, children);

    private static EmphasisInline Emphasis(EmphasisKind kind, params MarkdownInline[] children) =>
        new(kind, children, SourceSpanFactory.Span());
}
