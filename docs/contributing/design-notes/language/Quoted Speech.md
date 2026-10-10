# Quoted Speech

> [!NOTE]
> Status: **proposed** — the rule is designed here and not yet built. It gives a
> line's **speech** a quoting rule: an enclosing `"` pair bounds what is said and is
> removed, and a literal quote is escaped.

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
    - [D1 — The pair is a delimiter, removed before fragments](#d1--the-pair-is-a-delimiter-removed-before-fragments)
    - [D2 — The pair must enclose the whole speech](#d2--the-pair-must-enclose-the-whole-speech)
    - [D3 — Prose is the speech's top-level text](#d3--prose-is-the-speechs-top-level-text)
    - [D4 — The strip runs in LineBuilder after the condition and speaker](#d4--the-strip-runs-in-linebuilder-after-the-leading-readers)
    - [D5 — The clip narrows spans and keeps the escape flag](#d5--the-clip-narrows-spans-and-keeps-the-escape-flag)
    - [D6 — No verbatim mode](#d6--no-verbatim-mode)
    - [D7 — One table holds the delimiter pairs](#d7--one-table-holds-the-delimiter-pairs)
  - [Markdown interaction](#markdown-interaction)
  - [Diagnostics](#diagnostics)
  - [Error and boundary cases](#error-and-boundary-cases)
  - [Integration](#integration)
  - [Testability](#testability)
  - [Open questions and deferred work](#open-questions-and-deferred-work)

## Goal and scope

A speech that begins and ends with an unescaped `"` — and holds no other unescaped
`"` — **is quoted**. The pair is a **delimiter**: it bounds what is said and is
removed before the fragments are built. Whether quotation marks appear in a game is
a presentation choice the host makes, uniformly or not at all.

Quoting is also the idiomatic way to *say* a speech begins with a space. The
speaker-prefix match consumes the colon and all whitespace after it, so a speech's
first character is normally a non-space; moving the words inside a pair puts a space
there on purpose and visibly.

**In scope:** the enclosure test, where and how the pair is removed, how spans and
escape provenance survive it, and the writer-facing rule.

**Out of scope:** interior spacing (quoting neither collapses nor protects a sequence of
spaces, and making that behavior explicit is separate work), displaying quotation
marks (a host choice), and the unclosed-quote warning (a follow-up rule, below).

## Functionality checklist

- [ ] A speech whose prose begins and ends with an unescaped `"` loses that pair
      before fragments are built.
- [ ] A speech whose prose holds any other unescaped `"` keeps its quotes as
      ordinary punctuation.
- [ ] `\"` is a literal quote at any position, including either edge.
- [ ] A sigil escaped after the opening quote stays literal text.
- [ ] Fragment spans and escape flags survive the strip.
- [ ] `Alice: ""` is an empty speech, the same Speech as `Alice:`.
- [ ] A lone `"` never strips itself.
- [ ] The guide's quoting section describes this rule, and its leading-space idiom
      is stated for the reason it works.

## Ubiquitous language

| Term                | Meaning                                                                                                                |
| ------------------- | ---------------------------------------------------------------------------------------------------------------------- |
| **Quoted speech**   | a speech whose prose begins and ends with an unescaped `"`                                                             |
| **Pair**            | one entry in the delimiter table: an opening and a closing character (D7)                                              |
| **Delimiter table** | the one place the pairs are declared (D7)                                                                              |
| **Delimiter**       | punctuation that bounds a construct and is not part of it                                                              |
| **Prose**           | the speech's top-level text inlines — where the pair must sit (D3)                                                     |
| **Edge text**       | the first and last text inline of the speech's prose, where the pair lives                                             |
| **Escape flag**     | the front end's record that an inline's first character was escaped ([front-end D6](../core/Markdown%20Front-End.md))  |

## Writer-facing behavior

````markdown
Alice: "Hello, Bob!"          →  Hello, Bob!            the pair is removed
Alice: " Hello, Bob!"         →   Hello, Bob!           one leading space is spoken
Alice: "Yes," he said, "no."  →  "Yes," he said, "no."  not enclosed: quotes kept
Alice: He is 5\" tall.        →  He is 5" tall.         an escaped quote is literal
Alice: ""                     →  (nothing)              an empty speech, as `Alice:`
````

The guide's quoting section is the writer's home for this rule; this note records
the engineering behind it.

## Grammar

The rule is a **shape test on the speech's prose**, not a grammar: there is nothing
to parse, because the pair is recognized by where it sits rather than by what it
means. Encountering it rebuilds two inlines (D5) instead of producing a node, which
is why this note has no EBNF and the other language notes do.

An enclosing pair is stripped only when both hold:

1. The speech's **prose** begins with the pair's opening character and ends
   with its closing one (D3, D7).
2. No other unescaped delimiter character appears in that prose.

Everything else keeps its quotes. The test is deliberately narrow: stripping the
first and last quote of a speech that holds others would corrupt it —
`"Yes," he said, "no."` would become `Yes," he said, "no.`.

A quote is **escaped** exactly when it is the first character of a text inline the
front end marked escaped. That makes `\"` literal wherever it stands, including at
either edge, and makes a quote later inside a flagged inline ordinary — so
`"a\"b"` still has an enclosing pair: its closing quote is unescaped, and the
escaped one is interior.

The strip needs **two distinct characters**, the first at the speech's start and
the last at its end. A lone `"` is a speech of one character and never strips
itself; `"Hello"` written as one text inline is clipped at both ends of that inline.

## Prior art

| Language            | Quoting                                            | Lesson                                                    |
| ------------------- | -------------------------------------------------- | --------------------------------------------------------- |
| Ren'Py              | every `say` statement is quoted; quotes never show | a delimiter is proven and readers never see it            |
| Ink                 | no delimiter; a line's extent is its container     | quotes as content is the default in script languages      |
| Markdown prose      | no delimiter; a quotation mark is a character      | the same                                                  |

The design takes **Ren'Py minus the requirement**: quoting is available as a
delimiter when a writer wants one, and absent otherwise. Neither model asks the
host to strip anything, because a delimiter never reaches the AST.

**Why a delimiter, not an entity.** `&#32;Hello` writes a leading space today, so
the pair buys a spelling rather than a capability. It earns that: `" Hello"` reads
as the speech it is, where an entity is an encoded character a writer has to look
up, and the host that renders the line decides what the space looks like. Interior
spacing stays outside this rule (D6), so the spacing work neither blocks it nor
changes it.

## Architecture

```mermaid
flowchart TD
    Source["Alice: &quot; Hello&quot;"] --> Split["split off the condition, then the speaker"]
    Split --> Prose["the speech's prose text inlines"]
    Prose --> Test{"enclosed in an unescaped pair?"}
    Test -->|yes| Clip["clip one character off each edge text inline"]
    Test -->|no| Keep["quotes stay as ordinary punctuation"]
    Clip --> Fragments["build fragments"]
    Keep --> Fragments
```

| Type                       | Responsibility                                                 | Change                                                       |
| -------------------------- | -------------------------------------------------------------- | ------------------------------------------------------------ |
| `LineBuilder`              | splits the condition and speaker off, then builds the line     | gains the enclosure test and the edge clip (D4, D5)          |
| `TextInline`               | text, parsed spans, and escape provenance                      | none: the clip rebuilds two instances in place               |
| `MarkdownInlineExtensions` | text-inline helpers (`TrimLeadingWhitespace`)                  | one shared rebuild, so the flag and both spans stay in step  |

The strip lives in **`LineBuilder.Assembler.Build()`**, on the inlines remaining
after the leading readers, immediately before the inline walk builds the fragments
(D4).

**Why not the front end.** The speech's boundary is not known when Markdown is
converted: a line's prefix and condition are still in the text, so the conversion
step cannot tell a speech's first character from a speaker's.

**Why not the fragment level.** Tokenization splits text at sigils and consumes the
characters that separate them, so by the time fragments exist, `"Hello" #tag` no
longer exposes the quote as its last character — the evidence the test needs is
already gone.

**Why `LineBuilder` is the right owner.** It sees the whole inline group, so it can
decide enclosure across soft-wrapped lines, and it leaves headings, labels, and
alts alone — quoting applies to speech, and to nothing else. Styling may sit between
the pair's edges; it is never read (D3).

## Key design decisions

### D1 — The pair is a delimiter, removed before fragments

The quotes bound the speech; they are not words in it. Keeping them would put
presentation into the AST, and every host would have to strip them back out to
render a line without quotation marks. Removal keeps the choice per line: the
writer opts in with the pair, and a host renders quotation uniformly or not at all.
A speech that means a literal quote escapes it instead.

### D2 — The pair must enclose the whole speech

A **speech is a paragraph**, not a line: soft-wrapped lines belong to the same
speech, while a hard break ends it. The enclosure test therefore runs over the whole
group, which has two visible consequences:

- A pair may span a soft wrap (`"Hello,` … `Bob!"` strips), but a continuation line
  that never closes defeats it — the speech ends in words, not in a quote.
- A hard break always defeats it, so a pair can never span one.

Strip only when the pair encloses everything is the conservative reading, and the
only one that cannot corrupt a speech.

### D3 — Prose is the speech's top-level text

The enclosure test and the interior count read the speech's **top-level text
inlines** and nothing else. Emphasis children, link labels, image alts, code spans,
and breaks are opaque to both. The consequences are stated rather than discovered:

- `"**Bold**"` is quoted, because the pair sits at the top level.
- `**"Bold"**` is not, because the pair sits inside the emphasis.
- A speech whose interior quotes all sit inside a game call is still quoted: a
  call's quotes are the call's punctuation, not the writer's.
- A speech that is *only* a game call has no prose and cannot be quoted.
- Tag syntax is prose at this point, because tags are tokenized after the strip.
  An unvalued tag belongs **inside** the pair (`"Hello #mood=happy"`): written after
  it, the speech no longer ends at the quote and nothing strips. A **valued** tag
  needs its own quotes (`#mood="happy"`) and those quotes count as interior, so
  inside the pair it must be escaped (`"Hello #mood=\"happy\""`) — which splits the
  tag across text inlines, an implementation question this note flags for a test
  rather than settles.
- Quoting never neutralizes sigils: a tag inside the pair is still a tag.

Reaching into nested inlines would mean rebuilding emphasis, labels, and alts with
their spans, a materially larger change for cases a writer can avoid by keeping the
pair at the edges. The front end's decoded-text projection is not usable here: it
returns nothing when any inline lacks plain text, which a soft break, a link, or a
code span all cause.

Entities decode before the front end sees them: Markdig resolves `&quot;` and the
front end projects it as a `TextInline` whose `Text` is `"` over the entity's raw
`Span`, so entities participate in both tests — `&quot;Hello&quot;` is quoted. An
entity writes a false friend too: `&#32;Hello` is a leading space without quoting,
which is why quoting is *how a writer says* the space is meant rather than the only
bytes that can produce one.

### D4 — The strip runs in LineBuilder, after the leading readers

The strip runs on the inlines that remain after the leading readers, immediately
before the inline walk builds the fragments: `Assembler.Build()`, on `_remaining`,
just before `inlineBuilder.Build(_remaining, diagnostics)`. "The speech" is not quite
the input, because `ReadCondition` leaves a condition that guards a jump in place and
`ReadSpeaker` does nothing when the head is not text; what arrives is the group minus
whatever the readers claimed, and the prose projection (D3) makes those leftovers
harmless.

Order matters for three reasons:

- A pair that spans the whole line (`Alice: " Hello"`) is only visible after the
  prefix is gone.
- Stripping first can expose a code span at the head of the speech, which
  `ReadCondition` would then read as the line's guard.
- Stripping before `StyledSpeakerPrefixDetector.Report` turns `"*Alice*: Hi"` —
  silent today, because its head is the quote and not the styling — into `DLG1107`.

The glyph already opens a quoted **speaker name** (`"@alice": Hi`) and a quoted key
inside a code span; a prefix wins, and only what remains after a prefix can be
quoted.

### D5 — The clip narrows spans and keeps the escape flag

The strip removes one character from the leading text inline and one from the
trailing one, counting characters of the inline's `Text`, not of its `Span` — an
entity-sourced edge quote is one text character over a six-character span, and the
clip empties that inline whole. Each remaining edge inline narrows its `Span` and
its `ContentSpan` so every fragment span still points at the characters the writer
wrote, and an inline the clip empties is dropped.

The trailing rebuild also carries the inline's escape flag: `Alice: "\#tag"` clips
the trailing `#tag"` to `#tag`, which stays literal text only while that flag
survives. The leading inline's flag is necessarily false whenever the test passes,
because its first character is the unescaped quote the test just matched — so the
leading rebuild has nothing to clear, and saying so is cheaper than a case that
cannot happen.

The clip is not the whitespace trimmer: `TrimLeadingWhitespace` removes every
leading space, and using it here would eat the one space this rule exists to keep.

`TextInline` keeps escape provenance in a field beside its spans, so a rebuilt
inline has three things to keep in step. Two sites rebuild text inlines today
(`LineBuilder.RemoveSpeakerPrefix`, `MarkdownInlineExtensions.TrimLeadingWhitespace`,
whose span and flag rules the [Symbol Escape](../language/Symbol%20Escape.md)
architecture paragraph records); the clip joins them, and the natural step is one
shared factory rather than a third site that must remember.

### D6 — No verbatim mode

Quoted speech is not an escape hatch for spacing. The pair moves its content out of
the colon rule's reach, so a single leading space survives because it is simply the
speech's first character. Spaces inside are ordinary speech text: quoting neither
collapses them nor protects them. Writers coming from other tools may expect quotes
to mean verbatim; the language's answer is that a sequence of spaces is never a way to
say anything a reader cannot see.

### D7 — One table holds the delimiter pairs

The rule reads its delimiter pairs from one table instead of writing `"` into the
test, the count, and the clip. Today the table holds a single symmetric pair
(`"`/`"`); a later language variant adds a pair there — Chinese `“…”`, or corner
brackets — and the enclosure test, the interior count, and the clip follow without
change, because each works from the pair's two characters rather than a literal.
That a pair may open and close with different characters is why the test reads an
opening character at the prose's start and a closing one at its end, instead of
comparing one character twice. Escaping stays per pair: the straight pair escapes
with a backslash, and a pair that needs its own spelling declares it there.

This is a seam, not a plan: no second pair is designed here, and nothing in the rule
depends on there ever being one.

## Markdown interaction

| Markdown piece                        | Interaction                                                                           |
| ------------------------------------- | ------------------------------------------------------------------------------------- |
| Emphasis at the edge (`"**Bold**"`)   | the pair is top-level → quoted; inside the emphasis (`**"Bold"**`) → not quoted (D3)  |
| Soft break inside the pair            | part of the same speech → the pair still encloses it (D2)                             |
| Hard break                            | ends the speech → a pair can never span one (D2)                                      |
| Code span inside the pair             | the call's quotes are not prose; excluded from both tests (D3)                        |
| Tag in the speech                     | prose for this rule; an unvalued tag belongs inside the pair (D3)                     |
| Image or link at the edge             | opaque: the pair must be top-level text (D3)                                          |
| Entity quote (`&quot;`)               | decodes before the front end → participates in the count (D3)                         |
| A quote in a heading, label, or alt   | never a speech → untouched                                                            |
| Ignored Markdown (fence, table, HTML) | never reaches `LineBuilder` → nothing to decide                                       |

## Diagnostics

None. A pair that does not enclose the whole speech is not a mistake: the writer
gets the quotes as punctuation, which is exactly what a speech quoting another
speaker needs. The one shape a writer almost never means — an odd number of quotes —
is a separate rule, still to be written (see Open questions).

## Error and boundary cases

| Case                                            | Behavior                                                                                                                      |
| ----------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------- |
| Fully quoted speech (`"Hi"`)                    | the pair is stripped: the speech is `Hi`; one text inline clips at both ends (D5)                                             |
| Interior quotes (`"Yes," he said, "no."`)       | not fully enclosed → quotes stay as written (D1)                                                                              |
| Escaped edge quotes (`\"Hi\"`)                  | not a delimiter → the speech is `"Hi"`, quotes spoken (D5)                                                                    |
| Escaped quote before the close (`"a\"b"`)       | the close is unescaped and the interior one is not → strips: the speech is `a"b` (D5)                                         |
| Escaped sigil after the open (`"\#tag"`)        | the clip keeps the escape flag on the trailing inline, so `#tag` stays literal (D5)                                           |
| Valued tag inside the pair (`"Hi #mood=\"x\""`) | the tag's escaped quotes split it across text inlines; whether the tag parser still accepts it is an implementation test (D3) |
| Empty quoted speech (`Alice: ""`)               | an empty speech, the same Speech as `Alice:` (D5)                                                                             |
| Lone quote (`Alice: "`)                         | one character cannot be both edges → nothing strips; the speech is `"` (D5)                                                   |
| Soft-wrapped pair (`"Hello,` then `Bob!"`)      | one speech, pair encloses it → stripped; a continuation that never closes defeats it (D2)                                     |
| Quote inside a game call (`f("x")`)             | the call's quotes are not prose → the pair still delimits (D3)                                                                |
| Styling at the pair (`"**Bold**"`)              | quoted (pair top-level); `**"Bold"**` is not (pair inside the emphasis) (D3)                                                  |
| Tag after the pair (`"Hello" #mood=happy`)      | the speech does not end at the quote → nothing strips (D3)                                                                    |
| Jump after the pair                             | the jump is part of the speech → nothing strips; the guide puts the jump inside the pair (D2)                                 |
| Jump inside the pair                            | strips; the arrow is still a jump, and a dangling one still warns `DLG1113` (D2)                                              |
| Image or link after the pair                    | strips: the closing quote is the prose's last character (D2)                                                                  |
| Image or link after a space                     | not stripped: the prose's last character is a space (Open questions)                                                          |
| Weight before the pair                          | the weight is split off by the choice reader before the strip → strips (D4)                                                   |
| Weight inside the pair                          | the code span is not split off as a weight, so it reads as a game call → `DLG1102` (D3, D4)                                   |
| Condition before the pair                       | the condition is read first, then the pair strips (D4)                                                                        |
| Entity quotes (`&quot;Hello&quot;`)             | entities participate: the pair strips, and the edge inlines empty whole (D3, D5)                                              |
| Quoted speech in a choice item (`- "Hi"`)       | the choice body runs the same build → quoted there too                                                                        |

## Integration

- **Upstream:** the Markdown front end, whose `TextInline` carries the text, the
  `ContentSpan` the spans anchor to, and the escape flag D5 preserves (see
  [Markdown Front-End](../core/Markdown%20Front-End.md) D6).
- **Downstream:** the [transpiler note](../core/Markdown%20to%20Dialogue%20AST%20Transpiler.md)'s
  inline walk (D7) builds speech fragments from the clipped inlines; Desugar and the playbook see
  a speech without the pair, exactly as if it had been written unquoted.
- **The transpiler note** carries the pointer and the boundary row for this rule; the
  implementation adds the strip and its tests there.
- **The guide:** `speakers-and-lines.md` gains a *Quoting speech* section in the
  page's Written/Display/Interpreted table style, stating this rule, the leading-space
  idiom in words, and the jump caveat; its whitespace section keeps its pointer to
  quoting but stops calling it the "single, explicit way" to keep a leading space;
  and the syntax summary gains a quoting row.
- **A drive-by correction:** the [Symbol Escape](../language/Symbol%20Escape.md)
  HTML-entity row said the front end keeps entities as source text. It now says what
  happens: an entity decodes to the character it names as its own text, so `&#35;`
  writes a lone `#` rather than an escape of the sigil.
- **No shipped script changes:** no compiled example or conformance source has a
  fully quoted speech, so no golden or corpus playbook moves.

## Testability

- **`LineBuilder` unit tests**, on inline groups built through the front-end parser:
  a stripped pair, a leading-space speech, interior quotes left alone, escaped
  edges and interior escape flags, an empty quoted speech, a lone quote, a
  soft-wrapped pair, a quote inside a game call, styling at and inside the pair, a
  tag after it, and a valued tag with escaped quotes inside it.
- **The headline behavior, end to end:** `Alice: " Hello"` reaches the playbook as
  a speech beginning with one space. A `LineBuilder` test asserts the fragment's text
  and both spans, and one playbook-level test walks the whole pipeline.
- **A `BlockBuilder` test** covers a quoted speech inside a choice item.
- **An escape-provenance test**: a rebuilt edge inline still carries
  `IsFirstCharacterEscaped`, with both spans consistent — the flag is the provenance,
  not the span delta, as the Symbol Escape note explains.
- **The corpus** is the negative test: the existing goldens must not move, which the
  absence of fully quoted speech in every shipped source guarantees.

## Open questions and deferred work

- **The unclosed-quote warning** — a speech with an odd number of quotes is almost
  always a typo, and it will be diagnosed by its own rule, whose fix needs an
  unambiguous target. It is the next component on this branch: its own design note
  and its own review loop, after this rule ships.
- **Trailing whitespace at the close.** The pair must end the prose, so
  `"Hi!"![x](y)` strips while `"Hi!" ![x](y)` — one space before the image — does not.
  That switch is invisible to a writer and is left standing deliberately: ignoring
  trailing whitespace would split the last text inline, and a diagnostic that points
  the space out is the likelier remedy. Tracked for a later pass.
- **Interior whitespace.** This rule deliberately inherits the language's current
  spacing behavior instead of defining it. When spacing is specified, a quoted
  speech inherits the answer unchanged.
- **Quoted phrasing in the playbook.** Whether a host ever wants the pair preserved
  for display is out of scope; a host that wants quotation adds it around the speech
  it renders.
- **Entity provenance.** An entity-sourced quote is indistinguishable from a typed
  one, so `&quot;` participates. A writer who means the entity literally escapes a
  quote instead.
