using DialogueDown.Playbook.Edges;
using DialogueDown.Playbook.Nodes;
using DialogueDown.Playbook.Speech;
using DialogueDown.Tests.Support;
using static DialogueDown.Tests.Support.CompilationAssert;
using static DialogueDown.Tests.Support.DiagnosticsAssert;
using static DialogueDown.Tests.Support.DialogueAstAssert;
using static DialogueDown.Tests.Support.SpeechAssert;
using Ast = DialogueDown.Script.Ast;

namespace DialogueDown.Tests.Compilation;

/// <summary>
/// Linked images survive compilation in speech and jump labels without changing scene anchors.
/// </summary>
public sealed class LinkedImageCompilationTests
{
    [Fact]
    public void Compile_ALinkedImageInSpeech_KeepsTheImageInsideTheLink()
    {
        const string Script = """
            # Gate

            Alice: See [![map](map.png) the map](#gate).
            """;

        var line = Assert.Single(
            Playbooks.Of(Script, "gate.dialogue.md").Nodes.OfType<LineNode>());

        var label = AssertLinksTo(line.Speech[1], "#gate");
        AssertSays(AssertShows(label[0], "map.png"), "map");
        AssertSays(label[1], " the map");
        Assert.Equal("See map the map.", SpeechText.Of(line.Speech));
    }

    [Fact]
    public void Compile_AnImageOnlyJump_KeepsTheImageOnBothTheOptionAndTheDivert()
    {
        const string Script = """
            # Hall

            - => [![The red door](red.png)](#red-room)

            # Red room

            Alice: Here we are.
            """;

        var playbook = Playbooks.Of(Script, "hall.dialogue.md");
        var choice = Assert.Single(playbook.Nodes.OfType<ChoiceNode>());
        var option = Assert.IsType<OptionEdge>(Assert.Single(choice.Out));
        var divert = Assert.IsType<DivertEdge>(Assert.Single(playbook.Nodes[option.Target].Out));

        AssertSays(AssertShows(Assert.Single(option.Label), "red.png"), "The red door");
        Assert.Equal(option.Label.ToArray(), divert.Label.ToArray());
    }

    [Fact]
    public void Compile_AStyledLinkedImage_KeepsTheImageAndTagAtTheirSource()
    {
        const string Script = """
            # Gate

            Alice: [**![The #red door](red.png)**](#gate)
            """;

        var line = AssertLine(Pipeline.Compiled(Script).Script.Body[1]);
        var link = AssertLink(Assert.Single(line.Speech), "#gate");
        var bold = AssertStyledText(Assert.Single(link.Label), Ast.SpeechStyle.Bold);
        var image = AssertImage(Assert.Single(bold.Children), "red.png");
        var tag = AssertCustomTag(image.Alt[1], "red");

        Assert.Equal("![The #red door](red.png)", SourceText.At(Script, image.Span));
        Assert.Equal("#red", SourceText.At(Script, tag.Span));
    }

    [Fact]
    public void Compile_AQueryInALinkedImagesAlt_CanBeReadAndFilled()
    {
        const string Script = """
            # Gate

            Alice: [![Ask `"Name"`](portrait.png)](#gate)
            """;

        var line = Assert.Single(
            Playbooks.Of(Script, "gate.dialogue.md").Nodes.OfType<LineNode>());

        Assert.Equal("Name", Assert.Single(SpeechTemplate.Keys(line.Speech)));
        Assert.Equal("Ask {Name}", SpeechText.Of(line.Speech));
        Assert.Equal("Ask Alice", SpeechText.Of(SpeechTemplate.Fill(line.Speech, _ => "Alice")));
    }

    [Theory]
    [InlineData("SlamDoor()", "DLG1103")]
    [InlineData("\"Met\"?", "DLG1106")]
    [InlineData("config.toml", "DLG1102")]
    public void Compile_AnInvalidCallInALinkedImagesAlt_ReportsAtTheCodeSpan(
        string call, string code)
    {
        var script = $$"""
            # Gate

            Alice: [![Try `{{call}}`](map.png)](#gate)
            """;

        var failure = AssertFailure(Pipeline.Compile(script));

        var diagnostic = AssertReported(failure.Diagnostics, code);
        Assert.Equal($"`{call}`", SourceText.At(script, diagnostic.Span));
    }

    [Fact]
    public void Compile_AnImageInsideALinkedImagesAlt_StaysLiteral()
    {
        const string Script = """
            # Gate

            Alice: [![![inner](in.png)](outer.png)](#gate)
            """;

        var line = Assert.Single(
            Playbooks.Of(Script, "gate.dialogue.md").Nodes.OfType<LineNode>());
        var label = AssertLinksTo(Assert.Single(line.Speech), "#gate");

        AssertSays(AssertShows(Assert.Single(label), "outer.png"), "![inner](in.png)");
    }

    [Fact]
    public void Compile_EscapesAndSoftBreaksInALinkedImagesAlt_ReadAsText()
    {
        const string Script = """
            # Gate

            Alice: [![\#red
            door](red.png)](#gate)
            """;

        var line = Assert.Single(
            Playbooks.Of(Script, "gate.dialogue.md").Nodes.OfType<LineNode>());

        Assert.Equal("#red door", SpeechText.Of(line.Speech));
    }

    [Fact]
    public void Compile_ALinkedImageInAHeading_KeepsTheExistingAnchor()
    {
        const string Script = """
            # Gate

            Alice: Go. => [Map](#mapmappng)

            # [![map](map.png)](#gate)

            Alice: Here we are.
            """;

        var playbook = Playbooks.Of(Script, "gate.dialogue.md");

        Assert.Contains("mapmappng", playbook.Anchors.Keys);
    }

    [Fact]
    public void Compile_ACallInAHeadingsLinkedImage_StaysLiteral()
    {
        const string Script = """
            # [![`SlamDoor()`](map.png)](#gate)

            Alice: Here we are.

            # Gate

            Alice: Hello.
            """;

        var heading = Assert.IsType<Ast.SceneHeading>(Pipeline.Compiled(Script).Script.Body[0]);
        var link = AssertLink(Assert.Single(heading.Title), "#gate");

        AssertSingleText(link.Label, "![`SlamDoor()`](map.png)");
    }
}
