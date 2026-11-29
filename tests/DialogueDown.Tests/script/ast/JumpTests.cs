using DialogueDown.Common;
using DialogueDown.Script.Ast;
using DialogueDown.Tests.Support;
using static DialogueDown.Tests.Support.DialogueAstFactory;

namespace DialogueDown.Tests.Script.Ast;

public sealed class JumpTests
{
    [Fact]
    public void Constructor_ExposesTargetLabelAndSpans_AndIsAnInlineFragment()
    {
        // => [Play tennis](#play-tennis)
        var span = new SourceSpan(0, 30);
        var labelSpan = new SourceSpan(4, 11);
        var label = new InlineFragment[] { Text("Play tennis"), CustomTag("eager") };

        var jump = new Jump("#play-tennis", label, span, labelSpan);

        Assert.Equal("#play-tennis", jump.Target);
        Assert.Equal(label, jump.Label);
        Assert.Equal(span, jump.Span);
        Assert.Equal(labelSpan, jump.LabelSpan);
        Assert.IsAssignableFrom<InlineFragment>(jump);
        Assert.IsAssignableFrom<ScriptNode>(jump);
    }

    [Fact]
    public void Constructor_AllowsEmptyLabel() =>
        Assert.Empty(new Jump("#x", [], SourceSpanFactory.Span(), labelSpan: null).Label);

    [Fact]
    public void Constructor_AllowsEmptyTarget_LeavingItUnresolved() =>
        Assert.Equal(
            string.Empty,
            new Jump(string.Empty, [], SourceSpanFactory.Span(), labelSpan: null).Target);

    [Fact]
    public void Constructor_NullTarget_Throws() =>
        Assert.Throws<ArgumentNullException>(
            () => new Jump(null!, [], SourceSpanFactory.Span(), labelSpan: null));

    [Fact]
    public void Constructor_HasNoCondition_ByDefault() =>
        Assert.Null(new Jump("#x", [], SourceSpanFactory.Span(), labelSpan: null).Condition);

    [Fact]
    public void Constructor_CarriesAnOptionalCondition()
    {
        var condition = Condition("Rainy");

        var jump = new Jump("#x", [], SourceSpanFactory.Span(), labelSpan: null, condition);

        Assert.Same(condition, jump.Condition);
    }

    [Fact]
    public void IsConditional_ReflectsWhetherAConditionGuardsTheJump()
    {
        Assert.False(Jump("#x").IsConditional());
        Assert.True(ConditionalJump(Condition("Rainy"), "#x").IsConditional());
    }
}
