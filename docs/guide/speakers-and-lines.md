# Speakers and lines

Every line of speech in a DialogueDown script, and everything you can put on
one: who is speaking, how the text is styled, and the tags and images a line can
carry.

Part of the [script language specification](script-language.md).

## Table of contents

- [Speaker](#speaker)
  - [Inline speaker declaration](#inline-speaker-declaration)
  - [Speaker reference](#speaker-reference)
  - [Partial declaration](#partial-declaration)
  - [Default speaker](#default-speaker)
  - [Escaping a speaker prefix](#escaping-a-speaker-prefix)
- [Whitespace around the colon](#whitespace-around-the-colon)
- [Spacing in speech](#spacing-in-speech)
- [Styling](#styling)
- [Tags](#tags)
- [Images](#images)

A text line is the basic unit of spoken dialogue.

```ebnf
TextLine = [ Speaker , ":" ] , Speech ;
```

Canonical form:

```markdown
Alice: Hello, Bob!
```

## Speaker

A line may name who speaks before the colon. A speaker prefix is either a
**declaration** (which binds a name, an optional id, and tags) or a **reference**
(which only points at a known speaker); omitting the prefix uses the default
speaker.

> [!NOTE]
> A speaker's name must be **plain text**. If you style it — `*Alice*:`,
> `**Alice**:` — it is not read as a speaker prefix, so the line is left
> unattributed. Write the name unstyled (`Alice:`).

### Inline speaker declaration

Inline speaker declarations are a lightweight way to introduce or enrich
speakers directly in script.

```ebnf
SpeakerName          = Identifier | String ;
SpeakerId            = Identifier ;
SpeakerDeclaration   = SpeakerName , [ "@" , SpeakerId ] , Tags ;
```

Example:

```markdown
Alice @A #main: Hello, Bob!
Bob @B #npc: Hello, Alice!
Alice #avatar="alice.png": The weather is nice today!
```

Inline declarations may appear multiple times as long as they don't conflict with
existing speaker identity. Conflicting speaker metadata is a compile-time error.

A prefix counts as a *declaration* only when it binds metadata **with a name** — a
name plus an `@id` and/or tags. A prefix that is **only** a name (`Alice:`) or
**only** an `@id` (`@A:`) is a [speaker reference](#speaker-reference); an `@id`
**with** tags but no name is a [partial declaration](#partial-declaration).

> [!NOTE]
> Speaker tags apply globally to the speaker, not just to the single text line
> where the tag appears.

### Speaker reference

Speakers can be referenced by name or by stable ID.

```ebnf
SpeakerReference = SpeakerName | "@" , SpeakerId ;
```

Examples:

```markdown
Alice: Hello, Bob!

@A: Hello, Bob!
```

Stable IDs are useful when a character has nicknames, localized names, or
multiple display names.

For a long story, declare speakers once for the whole project in
`dialogue.toml`, so every script shares one source of truth:

```toml
[[speakers]]
name = "Alice"
id   = "A"
tags = ["main"]

[[speakers]]
name = "Bob"
id   = "B"
tags = ["npc"]
```

See [Project configuration](configuration.md#configuring-speakers).

### Partial declaration

An `@id` **with** tags but no name is a *partial declaration*: it references a
speaker by id and contributes extra tags to them.

```ebnf
PartialSpeakerDeclaration = "@" , SpeakerId , Tags ;
```

```markdown
@A #excited: I can't wait to see the festival!
```

The referenced speaker is resolved and the tags are merged into their metadata (a
no-conflict merge) during compilation. Tags with **neither** a name nor an `@id`
(`#tag:`) have no speaker to attach to and are a compile-time error.

### Default speaker

When a line omits `Speaker`, the compiler will use the default speaker. If no
default speaker exists, it will use the system speaker.

```markdown
The narrator speaks because no explicit speaker is provided.
```

Mark a speaker as the default speaker with the reserved `##default` tag:

```markdown
Narrator @narrator ##default: The story begins.

This line is also spoken by Narrator.
```

### Escaping a speaker prefix

An escape makes punctuation text, so an escaped prefix element breaks the prefix
and the line plays in the default voice:

| Written (source)     | Display (preview)   | Interpreted (runtime)                                |
| -------------------- | ------------------- | ---------------------------------------------------- |
| `Alice\: Hello`      | `Alice: Hello`      | Speaker: default speaker<br>Speech: Alice: Hello     |
| `\Alice: Hello`      | `\Alice: Hello`     | Speaker: default speaker<br>Speech: \Alice: Hello    |
| `\@alice: Hi`        | `@alice: Hi`        | Speaker: default speaker<br>Speech: @alice: Hi       |
| `\#tag: hi`          | `#tag: hi`          | Speaker: default speaker<br>Speech: #tag: hi         |
| `Alice \@alice: Hi`  | `Alice @alice: Hi`  | Speaker: default speaker<br>Speech: Alice @alice: Hi |
| `Alice: \@alice: Hi` | `Alice: @alice: Hi` | Speaker: Alice<br>Speech: @alice: Hi                 |
| `"@alice": Hi`       | `"@alice": Hi`      | Speaker: @alice<br>Speech: Hi                        |

To keep an escape inside speech, put the speaker's colon first — `Alice: \@alice: Hi`
is Alice saying "@alice: Hi". A name that is not a plain word is quoted
(`"@alice": Hi`), and a backslash before a letter escapes nothing, so
`\Alice: Hello` keeps its backslash. See
[Literal punctuation](script-language.md#literal-punctuation).

## Whitespace around the colon

Whitespace around the colon is flexible for author comfort. Whitespace before
the colon and *all* whitespace immediately after it is insignificant, so every
line below means the same thing — Alice saying `Hello, Bob!`:

```markdown
Alice:Hello, Bob!

Alice :Hello, Bob!

Alice: Hello, Bob!

Alice :   Hello, Bob!
```

The amount of spacing never changes the speech. This matters because a browser
shows Markdown as HTML, which collapses consecutive spaces, so relying on extra
spaces would be an invisible trap — the author could not see the difference in a
preview.

If speech must start with a space, name it with an entity, which shows in the
preview and in the game alike:

```markdown
Alice: &nbsp;Hello, Bob!
```

Quote marks do not keep a space: they are ordinary text, so the player sees them
too. See [Spacing in speech](#spacing-in-speech) for the other named spaces.

## Spacing in speech

Speech is spaced the way a Markdown preview shows it, so the game reads the same
as the preview:

- **Spaces typed together show as one.** A tab counts as a space, and so does a
  line break within a paragraph. `Alice: Welcome.  Sit anywhere.` says
  `Welcome. Sit anywhere.`
- **A command or a tag takes no room.** The preview draws a command as code, but
  the game shows nothing in its place, so the spaces on either side of it become
  one: ``- Say goodbye `Wave()` and leave`` offers `Say goodbye and leave`.
- **No space stands before the first word or after the last.**
  `Alice: Hello. #mood=happy` says `Hello.`

Where spaces typed together collapse, the compiler notes it with
[`DLG1116`](error-codes.md#dlg1116), an information note that never fails a
compile. `ddown compile --fix` leaves one space in each such place.

To widen spacing on purpose, name the space with an entity. A named space shows
in the source, in the preview, and in the game, and never collapses:

| Entity | Shows as |
| --- | --- |
| `&nbsp;` | a space the line never breaks at; repeat it to widen |
| `&ensp;` | a wider gap |
| `&emsp;` | a wide gap |
| `&thinsp;` | a narrow gap |

```markdown
Alice: Wait.&nbsp;&nbsp; Listen.
```

## Styling

Speech may use standard Markdown emphasis and strikethrough for **styling**:

```markdown
Alice: I *really* mean it.

Alice: This is **very** important.

Alice: That plan is ~~canceled~~.
```

- `*text*` or `_text_` is **italic**; `**text**` or `__text__` is **bold**;
  `~~text~~` is **strikethrough**. Combine emphasis (`***text***`) for bold italic.
- To type a **literal** asterisk, underscore, or tilde, escape it (`\*`, `\_`,
  `\~`) — and the same backslash writes a literal tag sigil (`\#word`) or arrow
  (`\=>`); see [Literal punctuation](script-language.md#literal-punctuation).
  Underscores inside a word (`snake_case_name`) are never emphasis, and a
  single `~` is not strikethrough — only `~~...~~` is.

Styling can wrap other speech constructs — a query inside bold still resolves:

```markdown
Bob: **Hello `"MainCharacter.Name"`!**
```

The result is a bold *Hello Alice!*.

> [!NOTE]
> This spec defines *what* styling an author can write. How a given style renders
> (color, bold weight, BBCode, plain text, …) is decided by the game's
> presentation layer, not by the compiler.

## Tags

Tags attach metadata that plugins, tools, or runtime systems can interpret.

```ebnf
TagName          = Identifier | String ;
TagGroupName     = Identifier | String ;
Tag              = "#" , TagName ;
TagGroup         = "#" , TagGroupName , "=" , TagName ;
ReservedTag      = "##" , TagName ;
ReservedTagGroup = "##" , TagGroupName , "=" , TagName ;
Tags             = { Tag | TagGroup | ReservedTag | ReservedTagGroup } ;
```

Examples:

```markdown
Alice @A #main: Hello, Bob!

Alice #mood=happy: What a beautiful day.

Alice #"speaker tone"="warm": I'm glad to see you.

Narrator @narrator ##default: The story begins.
```

**Custom tags** (`#...`) are project-defined, opaque metadata. **Reserved tags**
(`##...`) are built-in language tags owned by DialogueDown, drawn from a known
set. A tag that carries a value (`#name=value`) is a **tag group**.

Tags may appear wherever they attach to content: in a **speaker declaration**, in
a **link or image label**, and **anywhere within speech text**. A custom or
reserved tag must never start a line at block scope — a tag always stays with
the element it annotates, never standing alone as a line. A `#word` meant as
ordinary text is escaped (`\#word`); see
[Literal punctuation](script-language.md#literal-punctuation).

Currently, the only supported reserved tag is `##default`, which marks a speaker
as the default speaker.

## Images

Embed an image inline in speech with standard Markdown image syntax; it appears
at that position in the line:

```markdown
Alice: Here is the photo you wanted. ![sunset](sunset.png)
```

Presentation **tags** may be added inside the **alt** text to customize how the
image is shown (size, alignment, or any hint the game defines), using the same
`#tag` / `#group=value` form as speaker tags:

```markdown
Alice: ![Alice smiling #size=small #align=left](alice.png)
```

The compiler keeps the source path and the alt text (including any tags) as
written, spaced the way [speech is](#spacing-in-speech) on its own; the
presentation layer decides what the tags mean and how the image renders. Spaces
at the ends of the alt text are removed, so put the spaces that separate an image
from its words outside the brackets. A [query](game-state.md#a-query-in-a-label)
in the alt text is the one exception: it is filled like a query in speech, so a
portrait can name who it shows.

Put an image inside the brackets of a link to use it in a line or as a menu
option. A host that shows only text reads the image's alt text.

```markdown
# Hall

Alice: See [![map](map.png)](#gate).

- => [![The gate](gate.png)](#gate)

# Gate

Alice: Here we are.
```
