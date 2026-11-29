# Quoted Speech

> [!NOTE]
> Status: **proposed** — the rule is designed here and not yet built. It gives a
> line's **speech** a quoting rule: an enclosing `"` pair bounds what is said, the
> game shows what a Markdown preview shows between the marks, and a literal quote is
> escaped.

## Table of contents

- [Quoted Speech](#quoted-speech)
  - [Table of contents](#table-of-contents)
  - [Goal and scope](#goal-and-scope)
  - [Functionality checklist](#functionality-checklist)
  - [Ubiquitous language](#ubiquitous-language)
  - [Writer-facing behavior](#writer-facing-behavior)
  - [Grammar](#grammar)
  - [Prior art](#prior-art)
  - [Architecture](#architecture)
  - [Key design decisions](#key-design-decisions)
    - [D1 — The pair is a delimiter, recognized early and removed last](#d1--the-pair-is-a-delimiter-recognized-early-and-removed-last)
    - [D2 — The pair must enclose all the visible speech](#d2--the-pair-must-enclose-all-the-visible-speech)
    - [D3 — Prose is the speech's top-level text](#d3--prose-is-the-speechs-top-level-text)
    - [D4 — Recognition runs in LineBuilder, after the inline walk](#d4--recognition-runs-in-linebuilder-after-the-inline-walk)
    - [D5 — The marks come off after spacing](#d5--the-marks-come-off-after-spacing)
    - [D6 — No verbatim mode](#d6--no-verbatim-mode)
    - [D7 — One table holds the delimiter pairs](#d7--one-table-holds-the-delimiter-pairs)
  - [Markdown interaction](#markdown-interaction)
  - [Diagnostics](#diagnostics)
  - [Error and boundary cases](#error-and-boundary-cases)
  - [Integration](#integration)
  - [Testability](#testability)
  - [Open questions and deferred work](#open-questions-and-deferred-work)

## Goal and scope

A speech whose first and last visible characters are an unescaped `"` — and whose
prose holds no other unescaped `"` — **is quoted**. The pair is a **delimiter**: it
bounds what is said and is not part of it. The transpiler recognizes the pair and
marks the line quoted; emission removes the two marks after
[Speech Whitespace](Speech%20Whitespace.md) has normalized the speech. A writer can
check the result in any preview:

> A quoted speech says what a Markdown preview shows between its marks, with
> commands and tags taken out.

Whether quotation marks appear in a game is a presentation choice the host makes,
uniformly or not at all.

Quoting is also how a writer *says* a speech begins or ends with a space. Spacing
removes a collapsible space before a speech's first visible piece and after its last,
and the speaker-prefix match consumes the whitespace after the colon. Inside the
pair, a space stands between a mark and a word, so spacing keeps it, and it outlives
the marks.

**In scope:** what makes a speech quoted, where the pair is recognized and where it
is removed, and the writer-facing rule.

**Out of scope:** spacing itself (Speech Whitespace owns it; quoting changes only
where a speech's edges are), displaying quotation marks (a host choice), and the
unclosed-quote warning (a follow-up rule, below).

## Functionality checklist

- [ ] A speech whose first and last visible characters are an unescaped pair, with
      no other unescaped delimiter in its prose, is marked quoted, and its marks
      reach emission as typed.
- [ ] Emission removes a quoted speech's two marks after spacing, so one space just
      inside either mark is kept.
- [ ] Commands and tags may stand outside the pair, and a jump arrow ends what the
      pair must enclose.
- [ ] A speech whose prose holds any other unescaped `"` keeps its quotes as
      ordinary punctuation.
- [ ] `\"` and `&quot;` are literal quotes at any position, including either edge.
- [ ] `Alice: ""` is an empty speech, the same Speech as `Alice:`.
- [ ] A lone `"` is never quoted.
- [ ] The guide's quoting section describes this rule, writes tags after the pair,
      and states the leading-space idiom for the reason it works.

## Ubiquitous language

| Term                | Meaning                                                                                                                |
| ------------------- | ---------------------------------------------------------------------------------------------------------------------- |
| **Quoted speech**   | a speech whose first and last visible characters are an unescaped pair (D2)                                            |
| **Pair**            | one entry in the delimiter table: an opening and a closing character (D7)                                              |
| **Delimiter table** | the one place the pairs are declared (D7)                                                                              |
| **Delimiter**       | punctuation that bounds a construct and is not part of it                                                              |
| **Mark**            | one of the pair's characters as it stands in a speech: the opening mark or the closing mark                            |
| **Prose**           | the speech's top-level text fragments, up to a jump arrow — where the marks must sit (D3)                              |
| **Visible piece**   | as in Speech Whitespace: text, an image, or a query; a command or a tag is an **unseen fragment**                      |
| **Escape flag**     | the front end's record that an inline's first character was escaped ([front-end D6](../core/Markdown%20Front-End.md))  |

## Writer-facing behavior

`␣` marks a space the speech keeps.

````markdown
Alice: "Hello, Bob!"          →  Hello, Bob!            the pair is removed
Alice: " Hello, Bob!"         →  ␣Hello, Bob!           a space inside a mark is kept
Alice: "Hello, Bob! "         →  Hello, Bob!␣           at either end
Alice: "Hello" #mood=happy    →  Hello, tagged          tags and commands go outside
Alice: `Wave()` "Hello"       →  Hello, after a wave
Alice: "Yes," he said, "no."  →  "Yes," he said, "no."  not enclosed: quotes kept
Alice: He is 5\" tall.        →  He is 5" tall.         an escaped quote is literal
Alice: ""                     →  (nothing)              an empty speech, as `Alice:`
````

Tags, commands, and jumps are written outside the pair. Inside it they still work,
because quoting never neutralizes a sigil, but a space beside one then stands beside
a mark, where the speech keeps it: `Alice: "Hello #mood=happy"` says `Hello␣`.

The guide's quoting section is the writer's home for this rule; this note records
the engineering behind it.

## Grammar

The rule is a **shape test on the speech**, not a grammar: there is nothing to
parse, because the pair is recognized by where it sits rather than by what it means.
Recognizing it sets a flag on the line instead of producing a node, which is why
this note has no EBNF and the other language notes do.

A speech is quoted when all three hold:

1. Its first visible piece is a top-level text whose first character opens a pair,
   and its last visible piece is a top-level text whose last character closes that
   pair. Commands, tags, and collapsible spaces are passed over, and a jump arrow
   ends the search (D2, D3, D7).
2. Both marks are unescaped, and they are two distinct characters.
3. No other unescaped character of that pair appears in the prose.

Everything else keeps its quotes. The test is deliberately narrow: removing the
first and last quote of a speech that holds others would corrupt it —
`"Yes," he said, "no."` would become `Yes," he said, "no.`.

A quote is **literal** when the writer escaped it or wrote it as an entity: it is
the first character of a text inline the front end marked escaped, or it is an
entity's text. That makes `\"` and `&quot;` literal wherever they stand, including
at either edge, and makes a quote later inside a flagged inline ordinary — so
`"a\"b"` still has an enclosing pair: its closing quote is unescaped, and the
escaped one is interior.

A lone `"` is one character and cannot be both marks. `"Hello"` written as one text
holds both.

## Prior art

| Language            | Quoting                                            | Lesson                                                    |
| ------------------- | -------------------------------------------------- | --------------------------------------------------------- |
| Ren'Py              | every `say` statement is quoted; quotes never show | a delimiter is proven and readers never see it            |
| Ink                 | no delimiter; a line's extent is its container     | quotes as content is the default in script languages      |
| Markdown prose      | no delimiter; a quotation mark is a character      | the same                                                  |

The design takes **Ren'Py minus the requirement**: quoting is available as a
delimiter when a writer wants one, and absent otherwise. Neither model asks the
host to strip anything, because a delimiter never reaches the playbook.

**Why a delimiter, not an entity.** Spacing decodes an entity before it applies, so
`&#32;Hello` begins with an ordinary space and loses it like any other. `&nbsp;Hello`
keeps a space, but a non-breaking one: a different character, which a host may draw
differently. The pair writes an ordinary space, and `" Hello"` reads as the speech it
is, where an entity is an encoded character a writer has to look up.

## Architecture

```mermaid
flowchart TD
    Source["Alice: &quot; Hello&quot; #mood=happy"] --> Split["LineBuilder: split off the condition, then the speaker"]
    Split --> Walk["inline walk: text, tags, and commands as fragments"]
    Walk --> Test{"first and last visible characters an unescaped pair?"}
    Test -->|yes| Flag["the line is marked quoted; the marks stay"]
    Test -->|no| Plain["the quotes stay as ordinary punctuation"]
    Flag --> Carry["desugar and the graph carry the flag to the line node"]
    Plain --> Carry
    Carry --> Spacing["emission: SpeechSpacing.Normalize, marks in place"]
    Spacing --> Quoted{"quoted?"}
    Quoted -->|yes| Remove["remove the first and last character of the speech's text"]
    Quoted -->|no| Speech["playbook speech"]
    Remove --> Speech
```

| Type                     | Responsibility                                               | Change                                                                  |
| ------------------------ | ------------------------------------------------------------ | ----------------------------------------------------------------------- |
| `SpeechQuoting`          | recognizes a quoted speech                                   | new: reads the fragments and the inlines they came from (D4)            |
| `LineBuilder`            | splits the condition and speaker off, then builds the line   | asks `SpeechQuoting` after the inline walk and sets the flag (D4)       |
| `Line`, graph `LineNode` | a line's speaker, speech, and condition                      | gain `IsQuoted`, carried through desugar and node creation (D5)         |
| `SpeechMapping`          | writes a speech list and normalizes its spacing              | removes a quoted line's marks after `SpeechSpacing.Normalize` (D5)      |
| `SpeechDelimiters`       | the delimiter table                                          | new (D7)                                                                |

**Why recognition is in the transpiler.** Only there is the evidence. The front
end's inlines know which characters were escaped, the inline walk's fragments know
which pieces are tags and commands, and `LineBuilder` holds both. Escape provenance
never reaches the AST, so a later stage cannot tell `\"Hi\"` from `"Hi"`.

**Why removal is in emission.** Spacing runs there, and the marks must stand while it
runs: a mark is a visible piece, so the space beside it stands between two and is
kept. Removed before spacing, that space would be the speech's first character, and
rule 3 of Speech Whitespace's D3 would remove it.

**Why not the front end.** The speech's boundary is not known when Markdown is
converted: a line's prefix and condition are still in the text, so the conversion
step cannot tell a speech's first character from a speaker's.

Recognition reads a line's speech and nothing else, so headings, labels, and alts are
never quoted. Styling may sit between the marks; it is never read (D3).

## Key design decisions

### D1 — The pair is a delimiter, recognized early and removed last

The quotes bound the speech; they are not words in it. Keeping them in the playbook
would put presentation there, and every host would have to strip them back out to
render a line without quotation marks. Removal keeps the choice per line: the writer
opts in with the pair, and a host renders quotation uniformly or not at all. A
speech that means a literal quote escapes it instead.

The preview is the reference. It draws the marks, so a space beside one shows, and
the playbook reads as the preview does between the marks. The stages before emission
keep the marks as typed, as they keep spacing as typed; the report's playbook view is
the first to show a quoted speech without them.

### D2 — The pair must enclose all the visible speech

A **speech is a paragraph**, not a line: soft-wrapped lines belong to the same
speech, while a hard break ends it. The marks must be its first and last visible
characters, which has these visible consequences:

- Commands and tags may stand outside the marks, because the player never sees them
  (Speech Whitespace D3), and so may the spaces beside them:
  `Alice: "Hello" #mood=happy` and ``Alice: `Wave()` "Hello"`` are quoted.
- A jump arrow ends what the pair must enclose: `Alice: "Hi" => [Leave](#end)` is
  quoted. A closing mark written after the arrow stands where `DLG1003` reports
  content that can never play.
- An image, a link, or a query outside the marks is a visible piece, so
  `"Hi!" ![wave](wave.png)` is not quoted, with a space before the image or without.
- A pair may span a soft wrap (`"Hello,` … `Bob!"` is quoted), but a continuation
  line that never closes defeats it — the speech ends in words, not in a mark.
- A hard break always defeats it, so a pair can never span one.

Quoting only when the pair encloses everything a player sees is the conservative
reading, and the only one that cannot corrupt a speech.

### D3 — Prose is the speech's top-level text

Recognition and the interior count read the speech's **top-level text fragments**,
up to a jump arrow, and nothing else. Emphasis children, link labels, image alts,
code spans, tags, and breaks are opaque to both. The consequences are stated rather
than discovered:

- `"**Bold**"` is quoted, because the marks sit at the top level.
- `**"Bold"**` is not, because the marks sit inside the emphasis.
- A speech whose interior quotes all sit inside a game call is still quoted: a
  call's quotes are the call's punctuation, not the writer's.
- A tag's quotes are the tag's: `Alice: "Hello" #mood="x"` is quoted.
- A speech that is *only* a game call has no prose and cannot be quoted.
- Quoting never neutralizes a sigil: a tag or a command inside the pair still works,
  and the spaces around it follow spacing with the marks in place.
  `Alice: "Hello #mood=happy"` says `Hello␣`, because the preview shows that space
  before the closing mark.

Keeping the marks at the top level keeps both halves simple. Reading into styled
text would let a mark sit inside an emphasis, and emission would then remove a
character from inside a nested list.

An entity is literal, as it is for every sigil: the inline walk turns it into one
text and never tokenizes it ([Symbol Escape](Symbol%20Escape.md)). A quote written as
`&quot;` is therefore never a mark, so `&quot;Hello&quot;` says its quotes. It is the
second way to write a literal quote, beside `\"`.

### D4 — Recognition runs in LineBuilder, after the inline walk

Recognition reads the fragments that the inline walk builds from the inlines left
after the leading readers: in `Assembler.Build()`, on the result of
`inlineBuilder.Build(_remaining, diagnostics)`. Two inputs meet there and nowhere
else:

- the fragments, which say which pieces are tags, commands, and jump arrows;
- the inlines, which carry the escape flag and the entity marker that the fragments
  drop.

A text fragment keeps its inline's source positions, so recognition finds the
inline a mark came from by its span.

Recognition reads and never rewrites. The leading readers therefore see exactly
what they see without quoting: a pair spanning the whole line (`Alice: " Hello"`) is
only visible once the prefix is gone, a code span at the head of the speech stays
the line's guard, and `StyledSpeakerPrefixDetector` stays silent on
`"*Alice*: Hi"`, whose head is the quote and not the styling.

The glyph already opens a quoted **speaker name** (`"@alice": Hi`) and a quoted key
inside a code span; a prefix wins, and only what remains after a prefix can be
quoted.

### D5 — The marks come off after spacing

`SpeechMapping` writes a quoted line's speech and normalizes it, then removes the
first character of its first top-level text and the last character of its last, and
drops a text the removal empties. Spacing guarantees that those characters are the
marks: a mark is a visible piece, so no space stands before the opening mark or after
the closing one, and a command or a tag beside a mark is not text. Emission still
checks each character against the delimiter table; a mismatch is a compiler bug and
throws, never a silent edit of a writer's words.

Nothing upstream is rebuilt. The AST keeps every inline's spans and escape flag as
built, and a playbook's fragments carry no spans, so the removal has none to narrow.

The flag sits beside the speech, on `Line` and on the graph's `LineNode`. Desugar
copies a line with `with`, so the flag survives it, and node creation passes it on.
A flag rather than a fragment kind for the marks, because every switch over
fragments would otherwise learn a kind that exists for one rule.

### D6 — No verbatim mode

Quoted speech is not an escape hatch for spacing. Spacing applies inside the pair as
anywhere: `"a   b"` says `a b`, and `"   Hello"` says `␣Hello` with one space while
`DLG1116` reports the extra width. The pair changes only where the speech's edges
are, which is why a single space just inside either mark survives: it stands between
the mark and a word. Writers coming from other tools may expect quotes to mean
verbatim; the language's answer is that a sequence of spaces is never a way to say
anything a reader cannot see.

### D7 — One table holds the delimiter pairs

The rule reads its delimiter pairs from one table instead of writing `"` into
recognition, the interior count, and emission's check. Today the table holds a single
symmetric pair (`"`/`"`); a later language variant adds a pair there — Chinese `“…”`,
or corner brackets — and recognition and removal follow without change, because each
works from the pair's two characters rather than a literal. That a pair may open and
close with different characters is why recognition reads an opening character at the
speech's start and a closing one at its end, instead of comparing one character
twice, and why the interior count looks for the matched pair's two characters alone.
Escaping stays per pair: the straight pair escapes with a backslash, and a pair that
needs a different spelling brings it when it is added.

This is a seam, not a plan: no second pair is designed here, and nothing in the rule
depends on there ever being one.

## Markdown interaction

| Markdown piece                        | Interaction                                                                                   |
| ------------------------------------- | --------------------------------------------------------------------------------------------- |
| Emphasis at the edge (`"**Bold**"`)   | the marks are top-level → quoted; inside the emphasis (`**"Bold"**`) → not quoted (D3)        |
| Soft break inside the pair            | part of the same speech → the pair still encloses it (D2)                                     |
| Hard break                            | ends the speech → a pair can never span one (D2)                                              |
| Code span                             | inside the pair, the call's quotes are not prose (D3); outside, a command is passed over (D2) |
| Tag                                   | written after the pair; inside, it still works and the space before it is kept (D2, D3)       |
| Image or link                         | inside the pair, interior; outside, a visible piece, so the speech is not quoted (D2)         |
| Entity quote (`&quot;`)               | literal, never a mark (D3)                                                                    |
| A quote in a heading, label, or alt   | never a speech → untouched                                                                    |
| Ignored Markdown (fence, table, HTML) | never reaches `LineBuilder` → nothing to decide                                               |

## Diagnostics

None. A pair that does not enclose the whole speech is not a mistake: the writer
gets the quotes as punctuation, which is exactly what a speech quoting another
speaker needs. Spacing's `DLG1116` reports extra spaces inside the pair as it does
anywhere, with the marks in place. The one shape a writer almost never means — an
odd number of quotes — is a separate rule, still to be written (see Open questions).

## Error and boundary cases

| Case                                                | Behavior                                                                                         |
| --------------------------------------------------- | ------------------------------------------------------------------------------------------------ |
| Fully quoted speech (`"Hi"`)                        | quoted: the speech is `Hi`; one text holds both marks (D5)                                       |
| A space inside a mark (`" Hi"`, `"Hi "`)            | kept at either end: `␣Hi`, `Hi␣` (D5, D6)                                                        |
| Extra spaces inside a mark (`"   Hi"`)              | spacing keeps one and `DLG1116` reports the rest: `␣Hi` (D6)                                     |
| Interior quotes (`"Yes," he said, "no."`)           | not enclosed → the quotes stay as written (Grammar)                                              |
| Escaped edge quotes (`\"Hi\"`)                      | not marks → the speech is `"Hi"`, quotes spoken (Grammar)                                        |
| Escaped quote before the close (`"a\"b"`)           | the close is unescaped and the interior one is not → quoted: `a"b` (Grammar)                     |
| Escaped sigil after the open (`"\#tag"`)            | quoted: `#tag`, literal, because no inline is rebuilt and the escape flag is untouched (D5)      |
| Entity quotes (`&quot;Hello&quot;`)                 | literal → the speech is `"Hello"` (D3)                                                           |
| Empty quoted speech (`Alice: ""`)                   | the removal empties its one text: an empty speech, the same Speech as `Alice:` (D5)              |
| Lone quote (`Alice: "`)                             | one character cannot be both marks → not quoted; the speech is `"` (Grammar)                     |
| Soft-wrapped pair (`"Hello,` then `Bob!"`)          | one speech, the pair encloses it → quoted; a continuation that never closes defeats it (D2)      |
| Quote inside a game call (`f("x")`)                 | the call's quotes are not prose → the pair still delimits (D3)                                   |
| Styling at the pair (`"**Bold**"`)                  | quoted (marks top-level); `**"Bold"**` is not (marks inside the emphasis) (D3)                   |
| Tag after the pair (`"Hello" #mood=happy`)          | quoted: `Hello` and the tag (D2)                                                                 |
| Valued tag after the pair (`"Hello" #mood="x"`)     | quoted: the tag's quotes are the tag's (D3)                                                      |
| Tag inside the pair (`"Hello #mood=happy"`)         | quoted: `Hello␣` and the tag; the space stands before the closing mark (D3)                      |
| Tag just inside the open (`"#mood=happy Hello"`)    | quoted: the tag and `␣Hello`, a space the preview shows too (Open questions)                     |
| Command before the pair (`` `Wave()` "Hi" ``)       | quoted: the command and `Hi` (D2)                                                                |
| Jump after the pair (`"Hi" => [Leave](#end)`)       | quoted: the arrow ends what the pair must enclose (D2)                                           |
| Jump inside the pair (`"Hi => [Leave](#end)"`)      | not quoted: the closing mark follows the arrow, where `DLG1003` reports it (D2)                  |
| Image or link after the pair                        | not quoted, with or without a space before it: it is a visible piece (D2)                        |
| Weight before the pair                              | the weight is split off by the choice reader before recognition → quoted (D4)                    |
| Weight inside the pair                              | the code span is not split off as a weight, so it reads as a game call → `DLG1102` (D3, D4)      |
| Condition before the pair                           | the condition is read first → quoted (D4)                                                        |
| Quoted speech in a choice item (`- "Hi"`)           | the choice body runs the same build → quoted there too                                           |

## Integration

- **Upstream:** the Markdown front end, whose `TextInline` carries the escape flag
  and the entity marker that recognition reads and never rebuilds (see
  [Markdown Front-End](../core/Markdown%20Front-End.md) D6).
- **The transpiler:** `LineBuilder` sets `Line.IsQuoted`. The
  [transpiler note](../core/Markdown%20to%20Dialogue%20AST%20Transpiler.md) carries the
  pointer and the boundary row for this rule.
- **Desugar and the graph:** the flag survives desugar's copies of a line, and
  `NodeCreationPass` passes it into the graph's `LineNode`.
- **Emission:** `SpeechMapping` removes the marks after `SpeechSpacing.Normalize`. A
  playbook carries no flag: a quoted line reads like any other.
- **Speech Whitespace:** its *Quoting speech* bullet points here. When this rule
  ships, its sentence naming the named spaces "the way to start a line with a space"
  also names quoting, the way to start or end one with an ordinary space.
- **The guide:** `speakers-and-lines.md` gains a *Quoting speech* section in the
  page's Written/Display/Interpreted table style. It states this rule, the
  leading-space idiom in words, and that tags, commands, and jumps go outside the
  pair, as in `Alice: "Hello" #mood=happy`. Its whitespace section keeps its pointer
  to quoting but stops calling it the "single, explicit way" to keep a leading space,
  and the syntax summary gains a quoting row.
- **No shipped script changes:** no compiled example or conformance source has a
  speech beginning with a quote, so no golden or corpus playbook moves.

## Testability

- **`SpeechQuoting` unit tests**, on fragments and the inlines the front end can
  produce for them: marks at both edges, commands and tags outside the pair, a jump
  arrow, interior quotes, escaped and entity marks, an empty quoted speech, a lone
  quote, a soft-wrapped pair, a quote inside a game call, styling at and inside the
  pair, and an image after it.
- **`LineBuilder` tests** for the wiring: a quoted line is flagged and its fragments
  are built as without quoting, marks included; a condition before the pair; a
  styled prefix staying silent.
- **`SpeechMapping` tests** for the removal: the marks come off after spacing, one
  space inside each mark is kept, extra spaces inside collapse to one, a command or a
  tag outside the pair stays, an empty quoted speech, an unquoted line untouched, and
  a character that is not a mark throws.
- **The headline behavior, end to end:** playbook-level tests show that
  `Alice: " Hello"` begins with one space, `Alice: "Hello "` ends with one, and
  `Alice: "Hello" #mood=happy` says `Hello` with its tag.
- **Spacing's properties:** Speech Whitespace's property that no space stands before
  the first visible piece or after the last holds for a quoted line with its marks in
  place. A generator that writes quoted speech checks it there.
- **The corpus** is the negative test: the existing goldens must not move, which the
  absence of speech beginning with a quote in every shipped source guarantees.

## Open questions and deferred work

- **The unclosed-quote warning** — a speech with an odd number of quotes is almost
  always a typo, and it will be diagnosed by its own rule, whose fix needs an
  unambiguous target. It is the next component on this branch: its own design note
  and its own review loop, after this rule ships.
- **A tag just inside a mark.** `Alice: "#mood=happy Hello"` begins with a space the
  writer likely did not mean. The preview shows the same gap, so the rule holds, and
  the guide's advice to write tags outside the pair avoids it. A diagnostic that
  points out a space between a mark and a tag is the likelier remedy than a special
  case in spacing. Tracked for a later pass.
- **Quoted phrasing in the playbook.** Whether a host ever wants the pair preserved
  for display is out of scope; a host that wants quotation adds it around the speech
  it renders.
