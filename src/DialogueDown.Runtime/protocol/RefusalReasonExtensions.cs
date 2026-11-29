namespace DialogueDown.Runtime.Protocol;

/// <summary>The protocol spelling of each refusal reason.</summary>
/// <remarks>
/// For example, <see cref="RefusalReason.EndlessLoop"/> is written <c>endless-loop</c>.
/// </remarks>
internal static class RefusalReasonExtensions
{
    /// <summary>The name the protocol gives a reason.</summary>
    /// <param name="reason">The reason.</param>
    /// <returns>The reason's protocol spelling.</returns>
    /// <exception cref="ArgumentOutOfRangeException">No name is written for the reason.</exception>
    public static string Name(this RefusalReason reason) => reason switch
    {
        RefusalReason.NotStarted => "not-started",
        RefusalReason.AlreadyEnded => "already-ended",
        RefusalReason.Misplaced => "misplaced",
        RefusalReason.UnknownCommand => "unknown-command",
        RefusalReason.LeadsNowhere => "leads-nowhere",
        RefusalReason.EndlessLoop => "endless-loop",
        RefusalReason.UnansweredKey => "unanswered-key",
        RefusalReason.UnaskedKey => "unasked-key",
        RefusalReason.WrongAnswerKind => "wrong-answer-kind",
        RefusalReason.InvalidWeight => "invalid-weight",
        RefusalReason.KeyNeededBothWays => "key-needed-both-ways",
        RefusalReason.UnplayableNode => "unplayable-node",
        RefusalReason.NoSuchOption => "no-such-option",
        RefusalReason.UnavailableOption => "unavailable-option",
        RefusalReason.InvalidDraw => "invalid-draw",
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "No name is written for this reason."),
    };

    /// <summary>Whether a name matches this reason's protocol spelling.</summary>
    /// <param name="reason">The reason a run reported.</param>
    /// <param name="claimed">The name to compare.</param>
    /// <returns><see langword="true"/> only when the two are the pair.</returns>
    public static bool Matches(this RefusalReason reason, string claimed) => reason.Name() == claimed;
}
