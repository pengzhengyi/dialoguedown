# Speaker prefix after a non-text inline diagnostic

> [!NOTE]
> Status: **in progress**. The design is settled and nothing is implemented yet;
> the fix adds `DLG1115`, a warning for a speaker prefix that follows a leading
> non-text inline — a game call, link, or image — so the line goes unrecognized.

## Table of contents

- **The problem** — [Goal and scope](#goal-and-scope) · [Functionality checklist](#functionality-checklist) · [Ubiquitous language](#ubiquitous-language) · [Writer-facing behavior](#writer-facing-behavior)
- **The design** — [Where the knowledge lives](#where-the-knowledge-lives) · [Architecture](#architecture) · [Interfaces and responsibilities](#interfaces-and-responsibilities) · [Key design decisions](#key-design-decisions)
- **Consequences** — [Deliberately deferred](#deliberately-deferred) · [The example correction](#the-example-correction) · [Integration](#integration) · [Testability](#testability)
- **Review** — [Alternatives not chosen](#alternatives-not-chosen) · [Open questions](#open-questions) · [Decisions](#decisions)

## Goal and scope

A line can put a game call before a speaker prefix:

```markdown
`ShowSprite("yuki", "shy")` Yuki @yuki #heroine: You did not have to wait with me.
```

It can mean a game call before a spoken line, or a default speaker executing the
entire line. DialogueDown declines to guess between the two intentions, so the
prefix becomes speech in the default voice, unreported. A leading link or image is
equally ambiguous; if the link is not Alice speaking, the colon must be escaped.

**In scope:** `DLG1115` (`Syntax`, `Warning`) for a leading non-text inline followed
by a prefix-shaped run, plus its guidance and error-code entry.

**Out of scope:** making the leading form a speaker prefix (rejected below), and
reading the inline as a pre-line effect ([Deliberately deferred](#deliberately-deferred)).

## Functionality checklist

- [ ] Add `DLG1115` (`Syntax`, `Warning`).
- [ ] Step past a leading game call, or report a following link or image.
- [ ] Recognize a plain or styled prefix after the leading inline.
- [ ] Point at the unrecognized prefix (line start through the `:`).
- [ ] Choose the message by the leading inline's kind.
- [ ] Skip a condition line, which `PeelCondition` handles first.
- [ ] Add the generated error-code entry and a writer-facing guide note.
- [ ] Correct `examples/visual-novel.dialogue.md:28` and `:76`.

## Ubiquitous language

| Term | Meaning |
| --- | --- |
| **Speaker prefix** | The `Name #tag @id:` that declares or references who speaks a line (parsed by `SpeakerPrefixParser`). |
| **Non-text inline** | A leading inline with no plain text — a code span, link, or image; the reachable inlines `StyledSpeakerPrefixDetector` bails on. |
| **Game call** | A code span the transpiler reads as a game call, such as `` `Wave()` ``. |
| **Unrecognized prefix** | A speaker-prefix shape after the leading non-text inline that the peel never reaches. |

## Writer-facing behavior

`DLG1115` — **Speaker prefix after a non-text inline**, `Syntax`, `Warning`. One
code carries two messages chosen by the leading inline's kind:

```text
warning DLG1115: a speaker prefix after a game call is not recognized, so the
line plays in the default voice. Put the speaker first, or move the call onto
its own line.
```

A link or image instead names escaping the colon, keeping the link in the speech.

## Where the knowledge lives

`StyledSpeakerPrefixDetector` is the place: its guard at
`StyledSpeakerPrefixDetector.cs:44-46` silences this case. The scan extends that
walk past a game call, link, or image, then probes the run that follows — a plain
prefix too, since `` `Wave()` Alice: Hi. `` carries no styling.

## Architecture

A transpiler recognition warning reported where the speaker peel fails, beside
`DLG1107`; `PeelCondition` runs first, so a condition line never reaches it.

## Interfaces and responsibilities

| Type | Responsibility | Collaborators |
| --- | --- | --- |
| `StyledSpeakerPrefixDetector` | Steps over a leading game call and reports `DLG1115` after a call, link, or image. | `SpeakerPrefixProbe` |
| `DiagnosticCatalog.SpeakerPrefixAfterNonTextInline` | The `DLG1115` descriptor (Syntax, Warning). | — |
| `LineBuilder` | Calls the detector when `PeelSpeaker` returns no speaker. | `StyledSpeakerPrefixDetector` |
| `SpeakerPrefixProbe` | Answers whether plain text begins with a speaker prefix. | `SpeakerPrefixParser` |

## Key design decisions

- **Report, never support.** Letting the prefix stand adds no power and costs a
  golden and a grammar change; the warning is the cheaper, honest fix.
- **Scope is the detector's reachable bail set:** a code span, link, or image.
- **Message chosen by kind.** A call's remedy and a link's do not overlap.
- **`Syntax` / `Warning`.** Valid Markdown that still compiles, and a malformed
  speaker-prefix surface — the `DLG11xx` family — not readability.

## Deliberately deferred

A leading game call could assert one of two meanings, which this diagnostic does
not settle: it reports the unrecognized prefix, not what the call is for.

**A hoisting — "row one" (rejected).** A pre-line effect adds nothing: the runner
emits a line's fragments in order with no hoisting — `Arrival.cs:104` writes
`new Said(context.SpeakerName(line.Speaker), line.Speech)` — so the two spellings
differ only by a space in a text fragment.

**A whole-line call (deferred).** Position cannot express "runs for the whole
line", since a call leading the speech already plays it before the line speaks;
it deserves its own construct, such as `` `PlayAnimation()` | Alice: Hello. ``.

## The example correction

`examples/visual-novel.dialogue.md:28` and `:76` become stage directions: the game
call on its own line, with the **full** declaration beneath it —
`Yuki @yuki #heroine:` on line 28, not a reduced `Yuki:` (line 76 keeps its
`Yuki:`). The speaker table therefore gains Yuki's id and tags. The two-line
spelling is semantically equivalent — every `LineNode` emits exactly one `Said` —
but the golden is regenerated deliberately as part of the correction.

## Integration

- Add `DLG1115` to `DiagnosticCatalog`, extend `StyledSpeakerPrefixDetector` to
  step over a leading non-text inline, and call it from `LineBuilder` where the
  peel fails.
- Add the generated **error-code reference** entry and a **writer-facing** guide
  note that a speaker prefix cannot follow a game call, link, or image.

## Testability

| Case | Expectation |
| --- | --- |
| `` `Wave()` Alice: Hi. `` | `DLG1115` — a plain name prefix after a call |
| `` `Wave()` *Alice*: Hi. `` | `DLG1115` — a styled prefix after a call |
| `` `Wave()` Hello there. `` | no report — a call with no prefix shape |
| `[x](url) Alice: Hi.` | `DLG1115` — a link followed by a prefix shape is ambiguous |
| `![x](url) Alice: Hi.` | `DLG1115` — an image does the same |
| `Alice: [x](url) Hi` | no report — the speaker is first and the link belongs to the speech |
| `[x](url) Alice\: Hi.` | no report — the escaped colon keeps the whole line as speech |
| `` `Alice.HasMap?` Alice: Hi. `` | no report — the condition is peeled first and parses |
| `Alice: Hi.` | unchanged |
| example lines 28 and 76 | after the correction, both bind to Yuki; no `DLG1115` |

## Alternatives not chosen

**Support the leading form.** Rejected: the runner cannot tell the two spellings
apart — `Arrival.cs:104` emits the line's fragments in order — so it buys a second
spelling for a meaning the language already has, at a cost the warning avoids: a
regenerated golden, new `DLG1101` / `DLG1107` interactions, a grammar change, and
five edited documents.

| Alternative | Why not |
| --- | --- |
| Make it an error | The line is valid Markdown that still compiles, so a warning is right. |
| Silently promote the prefix | Drops or moves the writer's leading inline without consent. |
| Treat the leading call as a pre-line effect | A hoisting the runner cannot tell from the call leading the speech. |

## Open questions

- **The leading form's meaning.** Whether a leading game call should be a pre-line
  effect; see [Deliberately deferred](#deliberately-deferred).

## Decisions

- **The name.** Renamed to **Speaker prefix after a non-text inline**; the
  diagnostic is `SpeakerPrefixAfterNonTextInline`.
- **The full declaration stays.** Line 28 keeps `Yuki @yuki #heroine:`, so the
  speaker table gains Yuki's id and tags.
- **One code, two messages.** `DLG1115` picks its message by kind.
