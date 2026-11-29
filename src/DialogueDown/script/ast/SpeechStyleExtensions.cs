namespace DialogueDown.Script.Ast;

/// <summary>
/// Reads a <see cref="SpeechStyle"/> back as the delimiter a script writes it with, for fixes
/// that rewrite a writer's styling.
/// </summary>
internal static class SpeechStyleExtensions
{
    /// <summary>
    /// The style's standard delimiter: <c>*</c> for italic, <c>**</c> for bold, and <c>~~</c> for
    /// strikethrough. Italic and bold can also be written with <c>_</c>, which renders the same.
    /// </summary>
    public static string Delimiter(this SpeechStyle style) => style switch
    {
        SpeechStyle.Italic => "*",
        SpeechStyle.Bold => "**",
        SpeechStyle.Strikethrough => "~~",
        _ => throw new ArgumentOutOfRangeException(nameof(style), style, "Unknown speech style."),
    };
}
