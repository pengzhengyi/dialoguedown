namespace DialogueDown.Script.Transpiler.Builders;

/// <summary>
/// The delimiter table a speech's enclosing quotes are read from. One symmetric pair today; a
/// language variant adds a pair here — Chinese quotes, corner brackets — and the enclosure test,
/// the interior count, and the clip follow, because each works from the pair's two characters
/// rather than a literal.
/// </summary>
internal static class SpeechDelimiters
{
    /// <summary>Every pair a quoted speech may be enclosed in.</summary>
    public static readonly IReadOnlyList<SpeechDelimiterPair> Pairs = [new('"', '"')];
}

/// <summary>
/// One entry in the speech delimiter table: the character a quoted speech opens with and the
/// character it closes with. A symmetric pair names one character twice.
/// </summary>
/// <param name="Open">The character the pair opens with.</param>
/// <param name="Close">The character the pair closes with.</param>
internal sealed record SpeechDelimiterPair(char Open, char Close);
