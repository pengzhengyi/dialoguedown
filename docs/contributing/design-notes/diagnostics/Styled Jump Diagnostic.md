# Styled Jump Diagnostic

> [!IMPORTANT]
> Status: **approved**. `DLG1115` reports styling written around a jump
> (`**=> [Go to the market](#market)**`) or around its link
> (`=> **[Go to the market](#market)**`) as an error, with a fix that moves the styling
> into the label where that changes nothing else. A compile then fails with a located
> diagnostic, instead of throwing while it writes the playbook or degrading the jump
> to text.

## Contents

- [Styled Jump Diagnostic](#styled-jump-diagnostic)
  - [Contents](#contents)
  - [Ubiquitous language](#ubiquitous-language)
  - [Writer-facing behavior](#writer-facing-behavior)
  - [Why it happens](#why-it-happens)
  - [Where it is reported](#where-it-is-reported)
  - [Key design decisions](#key-design-decisions)
    - [D1 — Report each shape where it is still recognizable](#d1--report-each-shape-where-it-is-still-recognizable)
    - [D2 — `Syntax` / `Error`](#d2--syntax--error)
    - [D3 — Point at the jump](#d3--point-at-the-jump)
    - [D4 — A fix moves the styling and nothing else](#d4--a-fix-moves-the-styling-and-nothing-else)
    - [D5 — The jump keeps its label's span](#d5--the-jump-keeps-its-labels-span)
    - [D6 — Rules can report a fix](#d6--rules-can-report-a-fix)
    - [D7 — Two generative tests guard the invariant and the fix](#d7--two-generative-tests-guard-the-invariant-and-the-fix)
    - [D8 — The emission check stays](#d8--the-emission-check-stays)
  - [Error and boundary cases](#error-and-boundary-cases)
  - [Testability](#testability)
  - [Functionality checklist](#functionality-checklist)
  - [Out of scope](#out-of-scope)

## Ubiquitous language

| Term | Meaning |
| --- | --- |
| **Emphasis** | Markdown styling around inline content: `*italic*`, `**bold**`, `~~strikethrough~~`. In the dialogue AST it is a `StyledText` holding its children. |
| **Jump** | `=> [label](#target)`, with an optional leading condition. Desugar folds the arrow, the condition, and the link into one `Jump`, which the graph turns into an edge. |
| **Label** | The words in a jump's brackets. A choice option that is a jump shows its label in the menu. |
| **Styled jump** | Styling written around a jump instead of inside its label, in either of two shapes: emphasis around the whole jump (`**=> [x](#y)**`), or emphasis around its link after the arrow (`=> **[x](#y)**`). |
| **Styling chain** | The emphasis layers around a styled jump, from the innermost out. The chain is **sole** when every layer holds nothing else that is not blank: `***=> [x](#y)***` is sole, `**Go: => [x](#y)**` is not. |

## Writer-facing behavior

| Script | Result |
| --- | --- |
| `- **=> [Go to the market](#market)**` | `DLG1115`, fix: `- => [**Go to the market**](#market)` |
| `- => **[Go to the market](#market)**` | `DLG1115`, fix: `- => [**Go to the market**](#market)` |
| `Alice: *=> [the market](#market)*` | `DLG1115`, fix: `Alice: => [*the market*](#market)` |
| `***=> [Go](#market)***` | `DLG1115`, fix: `=> [***Go***](#market)` |
| ``Alice: **`"Met"?` => [Go](#market)**`` | `DLG1115`, fix: ``Alice: `"Met"?` => [**Go**](#market)`` |
| ``- **`"Met"?` => [Go](#market)**`` | `DLG1115`, no fix: outside the emphasis the condition would guard the whole option |
| `Alice: **Let's go. => [the market](#market)**` | `DLG1115`, no fix: the emphasis also holds words |
| `- *=> [*Go*](#market)*` | `DLG1115`, no fix: the label is already styled |
| `- => [**Go to the market**](#market)` | No diagnostic: the label is styled, not the jump |
| `Alice: **Follow me.** => [the market](#market)` | No diagnostic: the emphasis ends before the jump |

> **DLG1115** — A jump cannot be styled. To show its words styled, put the styling
> inside the brackets: `=> [**The market**](#the-market)`.

The proposed entry for the error-code reference, which is generated from the catalog
and `DiagnosticDocs`:

- **Title:** Styled jump.
- **Explanation:** Emphasis styles words, and a jump is not words: it is where the
  dialogue goes next, so styling around `=>` or around the link after it has nothing to
  apply to. To make a choice option or a jump's words bold or italic, put the styling
  inside the brackets, around the label.
- **Triggering example** and **fix**:

  ```markdown
  # Gate
  Alice: Where to?

  - **=> [Go to the market](#market)**
  - => [Stay](#gate)

  # Market
  Bob: Welcome.
  ```

  ```markdown
  - => [**Go to the market**](#market)
  ```

## Why it happens

**Emphasis around the whole jump.** Emphasis children are built under the speech
policy, which admits everything, so `**=> [x](#y)**` builds a `StyledText` holding a
`JumpIndicator` and a `Link`. Desugar pairs them into a `Jump` where they stand, inside
the emphasis. Every reader of a line's flow looks only at its top level: `Spoken()`
drops top-level jumps from what is said, and `Jumps()` collects top-level jumps as the
line's ways out. The styled jump is neither dropped nor collected, stays in the speech,
and `SpeechMapping` throws when it reaches it while writing the playbook.

**Emphasis around the link.** In `=> **[x](#y)**` the arrow is followed by a
`StyledText`, not a `Link`, so `JumpAssembler` treats the arrow as dangling and reports
`DLG1113`, whose fix escapes the arrow. Applying it turns the jump the writer meant into
the characters `=>` beside an ordinary link.

## Where it is reported

Each shape is reported where it is still recognizable:

- **Emphasis around the jump:** `StyledJumpRule`, a structural validation rule beside
  `CommandInLabelRule` and `OrphanConditionRule`. It walks every `Jump` in the
  desugared tree and reports one with a `StyledText` among its ancestors.
- **Emphasis around the link:** `JumpAssembler`, at the point where it would report the
  arrow as dangling. When the arrow is followed by emphasis whose styling chain is sole
  and ends at a `Link`, it reports `DLG1115` instead of `DLG1113`.

```mermaid
flowchart LR
    D["Desugar: JumpAssembler"] -. "DLG1115 (styled link)" .-> S["Diagnostic sink"]
    D --> V["Structural validation"]
    V --> R["StyledJumpRule"]
    R -. "DLG1115 (styled jump)" .-> S
    V --> A["Semantic analysis"]
    A --> H{"any error?"}
    H -->|yes| F["Compilation failure:<br/>no graph, no playbook"]
    H -->|no| G["Graph, then playbook"]
```

See the [compiler pipeline](../README.md#core-the-compiler-pipeline) for where desugar
and validation sit among the stages.

## Key design decisions

### D1 — Report each shape where it is still recognizable

The emphasis-around-jump shape becomes a `Jump` in desugar and is still in the tree
afterward, so a validation rule reports it by walking ancestors, the approach labels
already use: build what the writer wrote, then report what is out of place. The
emphasis-around-link shape never becomes a `Jump`; only `JumpAssembler`, at the
moment it gives up on the arrow, still knows an arrow stood before a styled link, as
the [Dangling Arrow Diagnostic](./Dangling%20Arrow%20Diagnostic.md) reports there for
the same reason. The transpiler is unchanged.

### D2 — `Syntax` / `Error`

The surface is malformed, so `Syntax`, beside `DLG1113`. It must be an error: a
validation error stops every compile before the graph is built, in every mode, so a
styled jump never reaches the playbook writer. A warning would let the compile go on
to the crash.

### D3 — Point at the jump

The diagnostic's span runs from the jump's first character to its last, including any
styling between them. Emphasis around the whole jump is outside it: the span runs from
the jump's condition (if any) to the end of its link, since that emphasis can hold other
words, and marking those would suggest they are the problem. Emphasis around the link
is inside it: the span runs from the arrow through the closing delimiters, and that
emphasis holds nothing but the link.

### D4 — A fix moves the styling and nothing else

An in-place fix fires only when there is exactly one plausible intent — when every
reasonable reader would make the same edit. Emphasis that also holds words has two
readings (style the label, or style the whole sentence), and a conditional option
inside emphasis would need its condition hoisted out of the styling, a wider change
than moving delimiters; both are reported without a fix. What remains is the case
where moving the styling into the label changes nothing else:

| Condition | Why it is required |
| --- | --- |
| The styling chain is sole | Otherwise the emphasis would have to be split around the jump, which guesses at what the writer wanted |
| The label does not already carry a style the chain would add | `*=> [*Go*](#m)*` would become `[**Go**]`, which is bold, not italic |
| A conditional jump is not the start of a choice option | Outside the emphasis, a leading condition guards the whole option instead of only the jump, which changes what the menu offers |

The fix is four edits: delete the chain's opening delimiters, from the outermost
layer's start to the jump's start, and its closing delimiters, from the jump's end to
the outermost layer's end; then insert the chain's delimiters, outermost first, once
at the start of the label's content and once at its end. One insertion per side keeps
the result independent of the order edits are applied in. Insertions go inside any
whitespace at the label's edges, since `[** Go **]` is not emphasis.

The fix writes the canonical delimiters: `*` for italic, `**` for bold, `~~` for
strikethrough. Emphasis written with `_` comes back as `*`, which renders the same.

### D5 — The jump keeps its label's span

The insertions need the span of the label's text between its brackets, and nothing a
`Jump` holds marks it: a fragment's span can start after an escaping backslash
(`[\#1 pick]`), an empty label (`[]`) has no fragments, and the link's own span also
covers its target. So the Markdown parser records a label span on each link, and
`JumpAssembler` carries it onto the `Jump` it folds.

The label runs from the start of the link's first Markdig inline to the end of its
last, which holds for labels with brackets or code spans, as in ``[a `]` b](#m)``.
Markdig's own `LinkInline.LabelSpan` does not: it comes from the reference-label
parser, so it stops at the first `]` and is empty for a label with nested brackets or
one over 999 characters. The span is trimmed of whitespace at its edges, which places
D4's insertions inside it, and an empty label gets an empty span just after `[`. A
reference link, `[Go][ref]`, has its target in a separate definition, so it has no
label span, and a styled jump over one is reported without a fix.

### D6 — Rules can report a fix

`DiagnosticRule`'s reporter gains an optional list of fixes, so this rule, and any
later rule with a repair, stays a `DiagnosticRule` instead of building its own
`Diagnostic`.

### D7 — Two generative tests guard the invariant and the fix

- **No throw.** `ScriptGen` gains an opt-in setting that wraps any piece of speech in
  emphasis, nested or not: words, jumps, conditions, commands, arrows, links, and line
  breaks. The property compiles each script and writes its playbook when the compile
  succeeds, and asserts that nothing throws. That checks the real invariant behind
  D8, that every nested flow form is reported, rather than the shapes already covered by
  examples. The setting is off by default, so existing properties keep their
  distribution and the pinned-seed coverage guard.
- **The fix converges.** For generated styled jumps that carry a fix, applying the fix
  and compiling again reports no `DLG1115` and no new error, and writes the same
  playbook as the same script written with the styling inside the label.

### D8 — The emission check stays

`SpeechMapping` keeps its check that no flow fragment reaches speech. With every
nested flow form reported (`DLG1106` for a condition, `DLG1113` for a bare arrow,
`DLG1115` for a styled jump), the check guards an invariant rather than a reachable
path, and its message says so.

## Error and boundary cases

| Case | Behavior |
| --- | --- |
| Two layers, sole chain | One diagnostic for the jump; the fix moves both layers |
| Inner layer sole, outer layer holding words, `**_=> [x](#y)_ and more**` | Reported, no fix: moving the inner layer would leave the jump styled |
| Two styled jumps in one line | One diagnostic each. Once both are fixed, the second is unreachable and `DLG1003` reports it |
| A top-level condition before a styled jump, ``Alice: `"Met"?` **=> [Go](#m)**`` | `DLG1106` as well, since the condition guards nothing it can see. After the fix the condition folds into the jump and both errors clear |
| An empty label, `**=> [](#m)**` | Reported; the fix removes the emphasis and has no label to style |
| A label starting with an escape, `**=> [\#1 pick](#m)**` | The insertion goes after the opening bracket, before the backslash |
| A reference link, `**=> [Go][ref]**` | Reported, no fix: the link has no label span |
| Emphasis around the arrow only, `**=>** [x](#y)` | Not a styled jump: the arrow dangles, `DLG1113` |
| Emphasis inside the label | Valid; no diagnostic |
| Styled jump in a heading or a label | Cannot occur: those policies read `=>` as text |

## Testability

- **A compile-level test first reproduces the crash.** Compiling and writing
  `- **=> [Go to the market](#market)**` throws today, and reports `DLG1115` once the
  rule exists.
- **`StyledJumpRuleTests` and `JumpAssemblerTests`** build trees and check each row of
  [Writer-facing behavior](#writer-facing-behavior): the code, the span, and, where
  there is a fix, the source after its edits are applied.
- **Delimiter spans are pinned.** The fix depends on where a `StyledText` starts and
  ends relative to its delimiters, which no test checks today. Tests pin them for `*`,
  `_`, `***`, and `~~`.
- **`DiagnosticDocs`** gains the entry above. A new test applies the rule's own fix to
  the triggering example and compares the result with the documented fix, and the
  error-code page is regenerated from the catalog.
- **The two properties** of D7. The no-throw property is written before the rule, so
  it first fails on the crash.

## Functionality checklist

- [ ] `DLG1115` in the catalog: `Syntax`, `Error`, the message above.
- [ ] `StyledJumpRule`, registered with the structural validator.
- [ ] `JumpAssembler` reports `DLG1115` instead of `DLG1113` for a styled link.
- [ ] `Jump` keeps its label span.
- [ ] `DiagnosticRule`'s reporter takes optional fixes.
- [ ] The fix, under D4's conditions, with canonical delimiters.
- [ ] The `DiagnosticDocs` entry, the fix-application test, and the regenerated
      error-code page.
- [ ] The opt-in styling in `ScriptGen`, the no-throw property, and the
      fix-convergence property.
- [ ] `SpeechMapping`'s check message names the guarantee.
- [ ] The writer's guide: where it teaches jump options, a line on styling the label.
- [ ] The Fix Mode note no longer says `DLG1113` is the only fix producer or that
      edits cannot overlap.
- [ ] The reading guide's diagnostics table and the umbrella note's rule list.

## Out of scope

- **Styled commands.** `` **`Give("x")`** `` alone on a line is read as speech rather
  than a control line, so it gets the default speaker. It does not crash. Commands are
  recognized in control-line handling, not jump assembly or structural validation, so
  this is its own change — tracked in
  [#583](https://github.com/pengzhengyi/dialoguedown/issues/583).
