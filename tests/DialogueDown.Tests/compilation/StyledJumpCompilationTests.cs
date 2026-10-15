using DialogueDown.Diagnostics;
using DialogueDown.Tests.Support;
using static DialogueDown.Tests.Support.CompilationAssert;
using static DialogueDown.Tests.Support.DiagnosticsAssert;
using static DialogueDown.Tests.Support.SpanAssert;

namespace DialogueDown.Tests.Compilation;

/// <summary>
/// Styling written around a jump, or around its link, reaches a real compile: the styled jump
/// fails the compile at the jump's own span.
/// </summary>
public sealed class StyledJumpCompilationTests
{
    [Fact]
    public void Compile_AJumpWrappedInEmphasis_FailsWithAnErrorAtTheJump()
    {
        const string Script = """
            # Gate

            Alice: Where to?

            - **=> [Go to the market](#market)**

            # Market

            Bob: Welcome.
            """;

        var failure = AssertFailure(Pipeline.Compile(Script));

        var diagnostic = AssertReported(failure.Diagnostics, DiagnosticCatalog.StyledJump);
        Assert.Equal("=> [Go to the market](#market)", SourceAt(Script, diagnostic.Span));
    }

    [Fact]
    public void Compile_ALinkWrappedInEmphasisAfterTheArrow_FailsWithAnErrorAtTheJump()
    {
        const string Script = """
            # Gate

            Alice: Where to?

            - => **[Go to the market](#market)**

            # Market

            Bob: Welcome.
            """;

        var failure = AssertFailure(Pipeline.Compile(Script));

        var diagnostic = AssertReported(failure.Diagnostics, DiagnosticCatalog.StyledJump);
        Assert.Equal("=> **[Go to the market](#market)**", SourceAt(Script, diagnostic.Span));
        AssertNotReported(failure.Diagnostics, DiagnosticCatalog.DanglingJumpArrow);
    }
}
