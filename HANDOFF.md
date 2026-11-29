# Handoff, 2026-11-29

Local work published for another agent to pick up. Nothing here was built or tested
during publishing. Local worktrees, indexes, and stashes were left as they were.

## Ground rules

- Commit only with the maintainer's approval. Never force-push, push to `main`, or merge locally.
- Core C# is reviewed one small commit at a time. Changes reach `main` through a squash-merged PR.
- `snapshot` commits below are unreviewed: re-apply them (`git cherry-pick -n <branch>`), do not merge them as commits.
- Run local checks focused on the change; the PR's CI runs the full gates (see `AGENTS.md`).

## To pick up

### 1. Runtime: keeping a session

- Branches: `feat/runtime-protocol` (40 commits ahead of its base, trial merge into `main` is clean), plus
  `handoff/runtime-protocol-wip` (one snapshot commit on top of it).
- Design: `docs/contributing/design-notes/runtime/Keeping a Session.md`, approved. All checklist boxes are still unticked.
- Done: command readers and event writers moved into the runtime behind `ProtocolJson`; command writers
  committed; conformance fixtures read commands through `ProtocolJson`.
- In the snapshot: `ProtocolJson.WriteCommand` and its tests.
- Next: review and commit `WriteCommand`; check the wire-format items on the note's checklist; then
  `PlaySession`, the handled-event tracking, `PlayLog` and replay, `Supply.Empty.With*`, and the
  conformance corpus played through a session. Tick the checklist and open the PR.
- The primary checkout still holds an older staged copy of the note's docs. This branch replaces it;
  clearing that checkout is the maintainer's call.

### 2. Linked images (issue #527)

- Branch: `handoff/linked-images-wip` (snapshot on `main` at 121de36a). Docs only.
- Done: a proposed design in `core/Markdown to Dialogue AST Transpiler.md#proposed-linked-images`,
  linked from `Game Calls in Labels.md`. No code.
- Next: maintainer reviews the design; then start with failing tests in `InlineBuilderTests` and
  `LabelInlinePolicyTests`, as the note's validation section describes.

### 3. Warning for a speaker prefix after a non-text inline (issue #485)

- Branch: `fix/speaker-prefix-after-game-call` (10 commits, last worked 2026-10-10).
- Done: design note, detector, tests, and error-code entry are in the branch. The note's status and
  checklist still say nothing is implemented, so crosscheck them against the code.
- Blocker: conflicts with `main` in `error-codes.md`, `DiagnosticCatalog.cs`, `DesignNoteCodeCitationsTests.cs`,
  `DiagnosticDocs.cs`, and `MarkdownAstFactory.cs`. It claims `DLG1115`, which `main` now uses for a
  styled jump, so it needs a free code (`DLG1116` is also taken).
- Related: `fix/leading-code-span-speaker` (PR #508, closed) took the other approach of recognising the
  prefix; its closing comment explains why it was set aside.

## Owned by other sessions (already on GitHub, leave to them)

| Work | Where |
| --- | --- |
| Quoted speech | draft PR #665 (its body is the handoff) |
| Styled jump emphasis | draft PR #666 |
| Disable diagnostics by code | PR #603, waiting on wireframe approval |
| Line debugger prototype | draft PR #628 |

## Parked stashes

Pushed to `refs/wip/handoff/stash-N`; fetch with `git fetch origin refs/wip/handoff/stash-N`.
Assessments come from file comparison and history, and are not verified line by line.

| N | Date | Content | Assessment |
| --- | --- | --- | --- |
| 0 | 11-22 | conformance `Commands` adapter | superseded: files identical on `feat/runtime-protocol` |
| 1 | 11-15 | `Commands` review draft | likely superseded by later commits there |
| 2 | 11-15 | protocol harness integration | likely superseded by later commits there |
| 3 | 11-14 | protocol JSON dispatch | likely superseded by later commits there |
| 4 | 10-22 | runtime design-note edits, autostash | likely stale |
| 5 | 10-13 | speech whitespace slice 2 | likely superseded by #594 |
| 6 | 08-03 | multi-pass dialogue graph draft | likely superseded; the graph has shipped |

## Not published

- `refs/wip/speech-quoting-2026-10-22` and `refs/wip/speech-whitespace/keep-the-width`: their owning session
  asked to keep them local (the first is superseded by #665; the second awaits the maintainer).
- Two trailing blank lines in `examples/line-debugger-prototype.dialogue.md` (debugger worktree): no content.
- `report.2026*.json` in the primary checkout: crash dumps that can contain environment variables. Never commit them.
