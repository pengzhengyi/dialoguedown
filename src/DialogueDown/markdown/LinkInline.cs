using DialogueDown.Common;
namespace DialogueDown.Markdown;

/// <summary>
/// A Markdown link. <see cref="Target"/> is where the link points, kept exactly as
/// written. <see cref="Label"/> is the shown content as inline nodes, so a label can
/// carry styling and other inlines (for example <c>[**bold** link](url)</c>). The
/// dialogue compiler later reads the target when a link forms a jump. <see cref="LabelSpan"/>
/// is where the label's text sits between the brackets, trimmed of whitespace at its edges
/// (<c>Go</c> in <c>[ Go ](#m)</c>, an empty span after <c>[</c> in <c>[](#m)</c>), or
/// <see langword="null"/> for a reference link such as <c>[Go][ref]</c>.
/// </summary>
internal sealed record LinkInline(
    string Target, IReadOnlyList<MarkdownInline> Label, SourceSpan Span, SourceSpan? LabelSpan = null)
    : MarkdownInline(Span);
