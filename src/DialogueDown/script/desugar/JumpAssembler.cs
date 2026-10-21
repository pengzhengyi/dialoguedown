using DialogueDown.Common;
using DialogueDown.Diagnostics;
using DialogueDown.Script.Ast;
using Pidgin;
using static DialogueDown.Script.Desugar.FragmentParsers;
using static Pidgin.Parser<DialogueDown.Script.Ast.InlineFragment>;

namespace DialogueDown.Script.Desugar;

/// <summary>
/// Folds a jump and the pieces around it into one <see cref="Jump"/>, over a single fragment
/// sequence. The rule is a small grammar, written with Pidgin parser combinators: an optional
/// guarding <see cref="Condition"/>, the <c>=&gt;</c> <see cref="JumpIndicator"/>, and the
/// <see cref="Link"/> that follows, across same-line whitespace. An arrow followed by styling that
/// holds only a link, <c>=&gt; **[x](#y)**</c>, is reported as a styled jump; any other arrow with
/// no link after it is reported as dangling. Either way the arrow becomes the characters
/// <c>=&gt;</c>. A <see cref="LineBreak"/> is not blank, so it stops the scan and keeps a jump
/// single-line. It works one level at a time; nested sequences are reached by the rewriter. An
/// assembler reports into one compilation's sink, so it is built per compilation.
/// </summary>
/// <remarks>
/// <code>
/// `Alice.HasKey?` =&gt; [Open the door](#the-door)
/// </code>
/// becomes one jump to <c>#the-door</c>, guarded by <c>Alice.HasKey</c>.
/// </remarks>
internal sealed class JumpAssembler
{
    private static readonly Parser<InlineFragment, InlineFragment> _blank =
        Token(fragment => fragment.IsBlank());

    // [Condition] blank* — an optional condition that also absorbs the whitespace after it.
    private static readonly Parser<InlineFragment, Maybe<Condition>> _condition =
        OfType<Condition>().Before(_blank.Many()).Optional();

    // [Condition] blank* => blank* Link  →  Jump
    private static readonly Parser<InlineFragment, InlineFragment> _conditionalJump =
        Parser.Map(FoldJump, _condition, OfType<JumpIndicator>().Before(_blank.Many()), OfType<Link>());

    // => blank* Styling(Link only)  →  (arrow, styling), consuming only the arrow
    private static readonly Parser<InlineFragment, (JumpIndicator Arrow, StyledText Styling)> _arrowBeforeStyledLink =
        OfType<JumpIndicator>().Then(
            Parser.Lookahead(_blank.Many().Then(OfType<StyledText>().Assert(StylesOnlyALink))),
            (arrow, styling) => (arrow, styling));

    private readonly IDiagnosticSink _diagnostics;
    private readonly Parser<InlineFragment, IEnumerable<InlineFragment>> _grammar;

    public JumpAssembler(IDiagnosticSink diagnostics)
    {
        ArgumentNullException.ThrowIfNull(diagnostics);
        _diagnostics = diagnostics;

        // Try the whole jump first (Try backtracks a condition consumed before a missing link).
        // Next comes an arrow before a styled link (Try backtracks the arrow when no such link
        // follows), then any other arrow. Anything else passes through untouched.
        _grammar = Parser.OneOf(
            Parser.Try(_conditionalJump),
            Parser.Try(_arrowBeforeStyledLink).Select(ReportStyledLinkAndDegrade),
            OfType<JumpIndicator>().Select(ReportAndDegrade),
            Any).Many();
    }

    public IReadOnlyList<InlineFragment> Assemble(IReadOnlyList<InlineFragment> fragments) =>
        _grammar.ParseOrThrow(fragments).ToList();

    private static InlineFragment FoldJump(Maybe<Condition> maybeCondition, JumpIndicator arrow, Link link)
    {
        var condition = maybeCondition.GetValueOrDefault();
        var from = condition?.Span ?? arrow.Span;
        return new Jump(
            link.Target, link.Label, SourceSpan.Covering(from, link.Span), link.LabelSpan, condition);
    }

    // Whether the styling holds only a link, ignoring blanks and looking through nested styling:
    // **[x](#y)** and ***[x](#y)*** do; **[x](#y) now** also holds words, and **x** holds no link.
    private static bool StylesOnlyALink(StyledText styling) =>
        styling.Children.Where(fragment => fragment.NonBlank()).ToList() switch
        {
            [Link] => true,
            [StyledText inner] => StylesOnlyALink(inner),
            _ => false,
        };

    // Inserts a backslash before the arrow, so it reads as the literal text "=>".
    private static DiagnosticFix EscapeFix(JumpIndicator indicator) =>
        new(
            "Escape as literal text",
            [new DiagnosticEdit(new SourceSpan(indicator.Span.Start, 0), "\\")]);

    // A => with no link after it is not a jump, so it degrades to the characters "=>" and the
    // script still compiles. The writer meant a jump, so the loss is reported, here, where the
    // fragment is still an arrow.
    private InlineFragment ReportAndDegrade(JumpIndicator indicator)
    {
        _diagnostics.Report(new Diagnostic(
            DiagnosticCatalog.DanglingJumpArrow,
            indicator.Span,
            [],
            fixes: [EscapeFix(indicator)]));
        return new Text("=>", indicator.Span);
    }

    // An arrow before styling that holds only a link, as in `=> **[Go](#market)**`, is a jump with
    // its link styled instead of its label, so it is reported as a styled jump. The span runs from
    // the arrow through the closing delimiters. The arrow becomes the text "=>" because no arrow
    // may remain after desugar; the error stops the compile, so that text never reaches a
    // playbook.
    private InlineFragment ReportStyledLinkAndDegrade((JumpIndicator Arrow, StyledText Styling) styled)
    {
        _diagnostics.Report(new Diagnostic(
            DiagnosticCatalog.StyledJump,
            SourceSpan.Covering(styled.Arrow.Span, styled.Styling.Span),
            []));
        return new Text("=>", styled.Arrow.Span);
    }
}
