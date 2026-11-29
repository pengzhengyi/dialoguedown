using DialogueDown.Tests.Support;

namespace DialogueDown.Tests.Emission;

/// <summary>A quoted speech plays as the words between the quotes.</summary>
public sealed class QuotedSpeechPlaybookTests
{
    [Fact]
    public void AQuotedSpeech_PlaysWithOneLeadingSpace()
    {
        var playbook = Playbooks.Serialize(
            Playbooks.Of("Alice: \" Hello\"\n", "scene.dialogue.md"));

        // The playbook carries the speech, never the source, so the space before Hello is the
        // one the pair put back at the front.
        Assert.Contains(" Hello", playbook, StringComparison.Ordinal);
    }
}
