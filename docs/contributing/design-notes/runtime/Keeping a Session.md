# Keeping a session

> [!NOTE]
> Status: **approved; not implemented**. How a run is kept between one command and
> the next: a `PlaySession` holds the runner's state, the step a driver is still working
> through, and a log of every command sent, and reads and writes the protocol's
> messages as JSON. It assumes the [Runner](./Runner.md) note, whose step it
> calls, and applies the
> [Dialogue Runtime Architecture](./Dialogue%20Runtime%20Architecture.md)'s
> functional core and imperative shell. Driving a Session, the next note, builds a
> loop over it that answers each request through ports a host supplies.

## Table of contents

- [Goal and scope](#goal-and-scope)
- [Vocabulary](#vocabulary)
- [The session and the loop](#the-session-and-the-loop)
- [Functionality checklist](#functionality-checklist)
- [Interfaces and abstractions](#interfaces-and-abstractions)
- [Key design decisions](#key-design-decisions)
- [What a driver relies on](#what-a-driver-relies-on)
- [Error and boundary cases](#error-and-boundary-cases)
- [Integration](#integration)
- [Testability](#testability)
- [Open questions and deferred work](#open-questions-and-deferred-work)

## Goal and scope

`Runner.Step` is pure: it takes a state and a command and returns the next state
and what happened. Something has to hold the state between steps, and every host
would otherwise write that holder itself: the terminal player, the web report's
Play tab, a Godot scene, the conformance harness. Each would also need its own way
to resume after a failed effect, its own record of what was sent, and its own
reading of the messages a remote client sends.

A **session** is that holder, written once in the runtime:

```csharp
var session = new PlaySession(PlayContext.Of(playbook));

session.Send(new Start());                                    // [Resolve text: ["playerName"]]
session.Send(Supply.Empty.WithText("playerName", "Robin"));   // [Said Alice "Hello, Robin."]
session.Send(new Next());                                     // [Offer "Go east", "Go west"]
```

In scope:

- `PlaySession`: the state, the active step, and the log, behind one synchronous
  `Send`;
- which of the active step's events a driver has handled, so it can pick up again
  after a failed effect, a refused answer, or a cancelled wait without showing or
  performing anything twice;
- `PlayLog`, and replaying a log into a fresh session;
- the wire format: reading and writing every command and event as JSON, in the
  conformance corpus's own words, moved from the test harness into the runtime;
- `Supply.Empty` with `WithBoolean`, `WithText`, and `WithNumber`, which build a
  supply one answer at a time, as
  [Asking the World](./Asking%20the%20World.md)'s A3 describes;
- the conformance corpus played through a session.

Out of scope: the loop that answers requests through ports, and the ports
themselves, which Driving a Session covers; a file format for a recorded log, which
arrives with `ddown play --record`; the `stdio` REPL and its capability handshake;
`Describe`; saves, with their version, playbook fingerprint, and effect ordinal; and
a transcript of what was shown.

## Vocabulary

| Term | Meaning |
| --- | --- |
| **Session** | A `PlaySession`: one run of one playbook, kept between commands. A driver sends it a command and reads the events back. Synchronous, because the runner never waits |
| **Loop** | Runs above a session: turns each request into a call to a port the host supplies, and each reply into a command. Driving a Session designs it |
| **Active step** | The events of the step that brought the run to where it stands. A step that leaves the run where it was, such as a refused answer, keeps it |
| **Handled** | Dealt with by the driver: a `Said`, `Continued`, or `Ended` shown, a `Perform` performed |
| **Pending events** | The active step's events the driver has not handled yet, in order, listed by `PendingEvents` |
| **Pending request** | A request in `PendingEvents`, which the run waits on: a `Resolve`, `Offer`, or `Draw`, or at `AwaitingDone` a `Perform` not yet performed |
| **Log** | Every command sent to a session, in order, accepted or refused |
| **Replay** | Sending a log's commands to a fresh session, which reaches the same state and says the same things |
| **Wire format** | The JSON a command or an event is written as when it crosses a process, or a log is saved |

## The session and the loop

A host can play a run in one of two ways. With the **session**, the host sends
commands one at a time and gets back the events. The session never waits and never
calls the host, so the host decides when each step happens. That suits a host in
another process, a game engine that updates once per frame, and a test that checks
after each command. With the **loop**, it works the other way round: the loop runs
on top of the session and calls the host's ports whenever the run needs something.
The loop is designed in the next note; this one designs the session.

The web report's Play tab shows both. The page runs the loop in TypeScript, and the
session sits behind the live server:

```markdown
Alice: Hello, `"playerName"`.

- Go east
- Go west
```

```mermaid
sequenceDiagram
    actor Player
    box Browser - TypeScript
        participant P as Presenter port
        participant W as World port
        participant L as Loop
    end
    box Live server - C#
        participant S as PlaySession
        participant R as Runner
    end

    L->>+S: POST start
    S->>R: Step(state, Start)
    R-->>S: new state, Resolve(text: playerName)
    Note over S: keeps the state, the active step, and the log
    S-->>-L: resolve text: playerName
    L->>+W: resolve(text: playerName)
    W-->>-L: Robin
    L->>+S: POST supply playerName = Robin
    S->>R: Step(state, Supply)
    R-->>S: new state, Said(Alice, Hello, Robin.)
    S-->>-L: said Alice: Hello, Robin.
    L->>+P: say(Alice, Hello, Robin.)
    P-->>-L: shown
    L->>+P: advance()
    P->>Player: Continue button
    Player->>P: click
    P-->>-L: go on
    L->>+S: POST next
    S->>R: Step(state, Next)
    R-->>S: new state, Offer(Go east, Go west)
    S-->>-L: offer Go east, Go west
    L->>+P: choose(offer)
    P->>Player: menu
    Player->>P: click Go east
    P-->>-L: 0
    L->>+S: POST choose 0
    S->>R: Step(state, Choose(0))
    R-->>S: new state, Said(Go east)
    S-->>-L: said Go east
    Note over P,L: say, then advance, as above
    L->>+S: POST next
    S->>R: Step(state, Next)
    R-->>S: new state, Ended
    S-->>-L: ended
    L->>P: end()
```

The loop waits only where the run waits on someone: for the presenter between
lines and at a menu, and for the world, the host, or chance at a request. The
session never waits. Each host places the loop and the session differently:

| Role | Web Play tab (served report) | Web, exported report | `ddown play` | Godot (C#) |
| --- | --- | --- | --- | --- |
| Loop | The page, in TypeScript | The page, in TypeScript | The C# loop | The C# loop |
| Session | C#, behind a POST | A TypeScript runner's session, in the page | C# | C# |
| Between loop and session | HTTP | A call | A call | A call |

The web Play tab and the exported report's TypeScript runner are not built yet.
Where the Play tab keeps each run's session is decided with it. When the loop and
the session are in different processes, as in the Play tab, the loop keeps its own
count of what it has handled: marking an event handled is bookkeeping inside one
process, and nothing crosses the wire for it.

## Functionality checklist

- [ ] `Send` steps the runner once with the session's state, keeps the new state,
      and returns that step's events in order.
- [ ] The session keeps the active step and which of its events the driver has
      handled; `PendingEvents` lists the rest in order.
- [ ] A step that leaves the run where it was, such as a refused answer or
      `Failed`, keeps the active step, so the driver can answer the same request
      again or retry the effect that failed. Every other step replaces it.
- [ ] `MarkHandled` takes the next pending event and refuses any other, and refuses
      a `Resolve`, `Offer`, or `Draw`, which only an answer settles.
- [ ] The log records every command sent, accepted or refused, in order.
- [ ] Replaying a log into a fresh session reaches the same state, returns each
      command's events, and leaves pending only what the run still waits on.
- [ ] Every command reads from and writes to the JSON a fixture's `send` uses,
      including a bare `"start"`.
- [ ] Every event writes as the JSON a fixture's `expect` uses to claim all of it,
      with a refusal's explanation beside its reason.
- [ ] Reading a message tells a command apart from one this runtime knows but does
      not play, such as `"describe"`, and from a message no command takes.
- [ ] `WithBoolean`, `WithText`, and `WithNumber` each return a new supply with one
      more answer of their kind; a key given twice keeps the last answer.
- [ ] Every playable conformance case conforms when played through a session.

## Interfaces and abstractions

| Type or member | Responsibility | Collaborators |
| --- | --- | --- |
| `PlaySession(context)` | One run of one playbook, not started, with an empty log | `PlayContext` |
| `Send(command)` | Steps the runner once, records the command, and returns the step's events | `Runner`, `PlayLog` |
| `State` | Where the run stands, after the last step | `PlayState` |
| `PendingEvents` | The active step's events the driver has not handled, in order | The loop |
| `MarkHandled(event)` | Records that the driver has handled the next pending event | The loop |
| `Log` | Every command sent, in order | `PlayLog` |
| `PlayLog` | An ordered, immutable list of commands, read and written as a JSON array of sends | The wire format |
| `PlaySession.Replay(context, log)` | A `ReplayResult` holding a fresh session sent every command in the log, with each command's events | `PlaySession` |
| `ProtocolJson` | Reads a command from JSON and writes one; writes an event; names a refusal's reason | `AnswerJsonConverter`, the playbook's JSON for speech |
| `Supply.Empty`, `WithBoolean`, `WithText`, `WithNumber` | Build a supply one answer at a time, for a host to send | `Supply`, `Answer` |

`ProtocolJson` is independent of session state: it reads and writes protocol values
without a `PlaySession` or `PlayLog`. The harness can use it while still stepping
the runner directly.

A sketch of the session's public surface:

```csharp
public sealed class PlaySession
{
    public PlaySession(PlayContext context);

    public PlayState State { get; }
    public PlayLog Log { get; }
    public ImmutableArray<Event> PendingEvents { get; }

    public ImmutableArray<Event> Send(Command command);
    public void MarkHandled(Event handled);

    public static ReplayResult Replay(PlayContext context, PlayLog log);
}

public sealed record ReplayResult(PlaySession Session, ImmutableArray<ImmutableArray<Event>> Steps);
```

`Send` is the only way to step a session. A method per command, such as
`session.Start()`, would save a few characters, but it would add seven methods that
must grow with every new command, and only a host written by hand would call them:
the loop, replay, and the harness each already hold a `Command`. `session.Start()`
would also read as a call made once, though a `Start` begins the run again whenever
it is sent.

## Key design decisions

### K1 — The session is synchronous, and a loop goes above it

`Send` returns at once, because `Runner.Step` is pure and never waits. All the
waiting a run does is on the host: for the world to answer, an effect to finish, the
player to choose. That waiting belongs to whoever calls the host, which is the
loop, not the session.

| Option | What it costs |
| --- | --- |
| **A synchronous session, with an async loop above it** (chosen) | A session and a loop to learn; the loop is a thin translation |
| One async session | `Send` would be async with nothing to await, and a host that must block on it, such as Godot's main thread, deadlocks once anything really awaits |
| A loop only | An engine that steps once per frame and the web Play tab's one-request-per-command server would each need a bridge that pauses a running task and resumes it; a session would be a paused task in memory |

The same split appears in ink, whose `Story.Continue()` is synchronous, and in Yarn
Spinner, whose `Yarn.Dialogue` core is synchronous under an async `DialogueRunner`.

One request is outstanding at a time, so the session takes no locks. It is not safe
to call from two threads at once, and says so.

### K2 — The session keeps the active step, and which of its events were handled

A step can hand the host several things at once. A line with a command in it opens
with a `Said`, asks for the command with a `Perform`, and goes on with a
`Continued`, and the run waits for one `Done` after the last effect. If the host
fails to perform the second of two effects, the driver sends `Failed` and the run
stands where it was, still waiting for `Done`. A retry must perform the second
effect, not the first one again, and must not show the line's words twice.

So the session keeps the **active step**, the events of the step that brought the
run to where it stands, and how many of them the driver has handled.
`PendingEvents` is the rest. A driver calls `MarkHandled` with each event once it has dealt with it:
shown a `Said`, a `Continued`, or an `Ended`, or performed a `Perform`. Picking up
again after a failure, a refusal, or a cancelled wait is then one rule: work
through `PendingEvents`.

```text
Active step:  Said "Then"   Perform Wave()   Continued "I will not argue."   Perform Polish()
Handled:      yes           yes              yes                              no — failed
Pending events:                                                               Perform Polish()
```

`MarkHandled` takes the event it marks and refuses any but the next pending one, so
a loop that lost track, such as one still holding an event from a step that `Send`
has since replaced, is told at once. It also refuses a `Resolve`, an `Offer`, or a
`Draw`: the run waits on those for an answer, and the step that answers one becomes
the active step.

| Option | What it costs |
| --- | --- |
| **The active step and how much of it was handled** (chosen) | The loop marks each event as it goes |
| Count only the effects performed, and pick up after the last one | The same bookkeeping for effects, but a retry shows again every word since the last effect performed: in the example, "I will not argue." twice |
| Keep the progress in the loop | Lost when the loop is rebuilt, and every loop, in every language, keeps it again |

The marks are bookkeeping, not commands: they are not logged and do not cross the
wire. A host that drives the session itself and handles a step's events as `Send`
returns them may ignore `PendingEvents` and `MarkHandled`, as the conformance harness
does.

### K3 — A step that leaves the run where it was keeps the active step

Most refused commands leave the run where it was, and so does `Failed`, which
reports nothing. In each case the request the driver was answering is still
pending, so the session keeps the active step and what was handled. A driver that
supplied an answer of the wrong kind can ask the world again; one whose effect
failed can retry it.

Every step that moves the run replaces the active step with its own events, none
of them handled, even when it reports nothing:

- **`Start`** begins the run again wherever it stands.
- **A `Done` that ends a line** with nothing more to say reports nothing and gives
  the player the turn, so the active step becomes empty.
- **A refusal that moves the run** becomes the active step on its own. The runner
  stands the run at a node when it refuses to go on from it, as for `leads-nowhere`,
  `endless-loop`, or `key-needed-both-ways` met after a `Next`, a `Done`, a
  `Supply`, a `Choose`, a `Drawn`, or a `Start`. The driver then reports the
  refusal, rather than asking again about a request the run has left.

The session tells the two apart by comparing the run's situation before and after
the step. The runner returns the situation it was given whenever it refuses in place
or takes `Failed`, and a test holds every such path to that.

| Option | What it costs |
| --- | --- |
| **Compare the situation before and after** (chosen) | Relies on the runner handing back the situation it was given; a test pins it |
| Look only at the events: keep the active step after a lone refusal or nothing | A `Done` that ends a line reports nothing yet moves the run, and a `leads-nowhere` refusal moves it too; both would leave a stale request pending |

### K4 — Every command goes in the log, and a replay needs nothing but the log

The log records each command `Send` receives, in order, whether the runner took it
or refused it. Because `Step` is deterministic and every answer from the world, the
host, and chance arrives as a command, sending the log to a fresh session reaches the
same state and says the same things.

- **No ports on replay.** A replay sends `Done` where the host once performed an
  effect, the recorded `Supply` where the world was read, and the recorded `Drawn`
  where chance was drawn. Nothing fires, nothing is read, and nothing is drawn.
- **Refusals are kept.** A refused command is part of what happened, and replaying
  it is refused again.
- **Always on.** A run that was not recording cannot be replayed, and recording is
  one list. A recorded run is a bug report and the start of a conformance case.
- **Each command's events come back.** A replay returns them beside the session, so
  a host can rebuild what was shown, or a test can compare two runs step by step.

The log holds commands, not marks, so a replay cannot know what the original driver
had handled when it stopped. It counts as handled everything before the last
step's first request, and leaves the rest pending: a trailing `Resolve`, `Offer`,
or `Draw`, or at `AwaitingDone` the last step from its first effect on. A host that
picks up after a replay therefore performs that step's effects at least once, and
may show again the words between them. Exactly once needs the effect ordinal that
saves bring.

### K5 — The wire format is the corpus's own words, kept in the runtime

A command crosses a process when the web Play tab posts it, when the `stdio` REPL
reads it, and when a log is saved. An event crosses back. The conformance corpus
already writes both, so the wire format reuses its words rather than inventing a
second set:

| Message | JSON |
| --- | --- |
| `Start`, `Next`, `Done` | `"start"`, `"next"`, `"done"` |
| `Failed`, `Supply`, `Choose`, `Drawn` | `{ "failed": "the door is jammed" }`, `{ "supply": { "Alice.HasKey": true } }`, `{ "choose": 0 }`, `{ "drawn": 0.42 }` |
| An event | `{ "said": { "speaker": "Alice", "speech": [ … ] } }`, `{ "resolve": { "text": ["playerName"] } }`, `{ "ended": {} }` |

- **An event is written as the claim that says all of it.** Speech is written as
  the playbook's fragments, never flattened to a string, and a speaker is named,
  never numbered. A fixture may claim less, such as speech as plain text; the
  harness's matchers still judge fixtures.
- **A refusal also carries its explanation.** `{ "refused": { "reason":
  "misplaced", "explanation": "…" } }`. The fixture schema leaves the explanation
  out, because a fixture claims a refusal's reason and never its wording. The
  reason's spelling, such as `misplaced`, moves into the runtime with the rest.
- **A bare `"start"` joins the sends.** A fixture's session starts on its own, so the
  corpus never needed to write one; a log does, because a run can be started again.
- **Reading has three outcomes.** `ProtocolJson.ReadCommand` returns a `Command`,
  throws `NotSupportedException` for a well-formed message this runtime knows but
  does not play, such as `"describe"` or `{ "start": "anchor" }`, or throws
  `JsonException` for malformed or unknown input, such as `{ "choose": "east" }`.
  The harness reports the second as a case not yet playable, and the third as a
  fixture bug. An unsupported or malformed message is neither sent nor logged.
- **Reading checks shape, not the run.** A `Choose` must carry a nonnegative
  integer, and a `Failed` must carry a nonempty string, as the fixture schema
  specifies. A bare command must be a string, not an object such as
  `{ "next": null }`. Whether an option exists, a draw is in range, or a supply
  answers what was asked remains the runner's decision.
- **One place reads commands.** The harness's per-command readers move into the
  runtime, and the harness reads every `send` through them. The answers in a
  `supply` keep the reading `AnswerJsonConverter` already gives them. A `failed`
  needs an explanation of at least one character, as the schema says.
- **A fixed registry selects the reader by command name.** `System.Text.Json`
  parses the message, and each registered reader owns its command's payload rules.
  The dispatch keeps the distinction between a bare string and an object, so
  `"next"` cannot be confused with `{ "next": null }`. This reuses the harness's
  keyed-reader pattern without a dependency injection container or another package.
  Built-in type discriminator configuration would require objects such as
  `{ "kind": "next" }`; changing the protocol to fit that configuration would not
  remove its payload checks or its distinction between unsupported and invalid
  messages.

JSON has no way to write a number that is not finite. A host in the same process can
still send one, such as `Drawn(double.NaN)`, which the runner refuses and the log
records; writing that log then fails, naming the command, as writing such an answer
already does.

The runtime gains no reference: `System.Text.Json` ships with .NET, and the
runtime already writes answers with it.

### K6 — The session holds no ports and no policy

The session never calls a host. It does not decide what to answer when a key is
unbound, whether an unbound effect fails or is simulated, or where a draw comes
from; those are the loop's ports and their defaults, which Driving a Session designs.
What the session does decide is bookkeeping that every driver needs alike: the
state, the active step, what was handled, and the log.

This keeps one rule of the split between session and loop: the loop only turns each
pending request into a port call and the port's reply into a command. Anything more
than that belongs in the session or in a helper both call, so a host that drives the
session itself and a host that uses the loop play a script the same way.

## What a driver relies on

Driving a Session builds its loop on these promises, and a host that drives the
session itself may rely on them too.

1. `Send` steps exactly once and returns that step's events in order. The session
   never steps on its own.
2. What to do next follows from `PendingEvents` and `State`:

   | `PendingEvents` holds first | Then |
   | --- | --- |
   | `Said`, `Continued`, `Ended` | show it, then `MarkHandled` |
   | `Perform` | perform it; on success `MarkHandled`, on failure send `Failed` |
   | `Resolve`, `Offer`, `Draw` | answer it with `Supply`, `Choose`, or `Drawn` |
   | `Refused` | stop, and report it: the run was moved somewhere it cannot go on from |
   | nothing, at `AtNode` | let the player go on, then send `Next` |
   | nothing, at `AwaitingDone` | send `Done` |
   | nothing, at `AtEnd` | the run is over |

3. A `Send` that returns a refusal has not moved the run, unless the refusal is now
   pending. Either way the driver stops and reports it; sending again is the host's
   call.
4. A refused answer, or `Failed`, leaves the same events pending, so asking or
   performing again needs nothing remembered outside the session.
5. The log holds every command, so a host that keeps the log can replay the run.

Effects are performed at least once: a host that performs an effect and then stops
before `MarkHandled` performs it again when it picks up. The session does not hold
`Done` back while an effect is unhandled, because a replay sends `Done` without
handling anything; the loop is what performs every effect before it sends `Done`.

## Error and boundary cases

| Case | Behavior |
| --- | --- |
| A command before `Start` | The runner refuses it as `not-started`; it is logged, and there is no active step |
| `Start` while events are pending | The run begins again, and the new step replaces the active step |
| `Failed` while the run waits for `Done` | The run stands still and reports nothing; the active step and what was handled stay |
| `Failed` anywhere else | Refused as `misplaced`, in place |
| A refused `Supply`, `Choose`, or `Drawn` | The request stays pending, so the driver can answer it again |
| A `Done` that ends a line with nothing more to say | Reports nothing but moves the run to `AtNode`, so the active step becomes empty |
| A refusal that moves the run | The refusal becomes the active step on its own |
| `MarkHandled` with nothing pending, or with an event other than the next pending one | Throws, naming what was pending |
| `MarkHandled` on a `Resolve`, `Offer`, or `Draw` | Throws: a request is settled by answering it |
| `Send` from two threads at once | Not supported; the session takes no locks |
| A log replayed against another playbook | Plays differently, without saying so, until saves bring a playbook fingerprint |
| A well-formed message the runtime knows but does not play | `ProtocolJson.ReadCommand` throws `NotSupportedException`, naming the message; not sent or logged |
| Malformed or unknown input, such as `{ "choose": "east" }` or `{ "failed": "" }` | `ProtocolJson.ReadCommand` throws `JsonException`, naming the expected shape; not sent or logged |
| A logged command with a number that is not finite | Writing the log fails, naming the command |

## Integration

| Part | Change |
| --- | --- |
| `DialogueDown.Runtime` | Gains `PlaySession`, `PlayLog`, the wire format with the spelling of each refusal reason, and the supply's `With…` methods; still depends only on the playbook |
| Fixture schema | The sends gain a bare `"start"` |
| Conformance harness | `SessionOperator` drives a `PlaySession` and reads each `send` through the runtime, reporting a known but unplayable message as not yet playable; a session whose first send is any `start` begins itself; the matchers stay, because a fixture's claim can say less than an event |
| Runner note | Its harness table names the session in place of stepping the runner directly |
| Architecture note | Marks `PlaySession` built; it already describes the session's log and how a replay needs no host |
| Asking the World note | Marks the supply's `With…` methods built |
| Design-note index | Lists this note after Drawing a Random Option |

## Testability

| Level | What it covers |
| --- | --- |
| Unit — the session | `Send` returns one step's events and keeps its state; `PendingEvents` after a step; `MarkHandled` in order, and refused out of order, with nothing pending, and on a request; `Failed` and each refusal in place keep the active step and what was handled; `Start`, a `Done` that reports nothing, and a refusal that moves the run replace it |
| Unit — the runner | Every refusal in place, and `Failed`, hand back the situation they were given, which the session's rule relies on |
| Unit — the log | Accepted and refused commands, in order; the JSON array of sends written and read back |
| Unit — replay | A log replayed reaches the same state and returns each command's events, refusals included; `PendingEvents` starts at the last step's first request |
| Unit — the wire format | Every command read and written back; every event written in the shape its claim takes, plus a refusal's explanation; each of the three reading outcomes; shaped bare commands and empty failure explanations rejected; out-of-range draws left for the runner |
| Unit — the supply | Each `With…` adds one answer of its kind and leaves the supply it was called on as it was; a key given twice keeps the last answer |
| Conformance | Every playable case through a session, reading each `send` with the runtime's reader |
| Conformance — a driver that follows the table | Over every playable case, a test driver follows [what a driver relies on](#what-a-driver-relies-on), answering each request with the case's next send. It fails each effect once, and stops before each event, then picks up again; what it showed and performed equals an uninterrupted run |
| Property | Every generated walk replayed from its log gives the same events; following the table from any generated playbook always stops, at the end or at a refusal |
| Architecture | The runtime still depends only on the playbook |

The conformance case that matters most here is `a-failed-command-in-a-line`: the
line says `Hello.` and asks for `Wave()`, the host answers `failed`, a `next` is
refused, and only then does `done` let the player go on. The test driver that follows
the table must retry `Wave()` without saying `Hello.` again, and the refused `next`
must leave the active step as it was.

## Open questions and deferred work

- **The loop and its ports.** Driving a Session designs the loop: the presenter,
  world, effects, and chance ports, their defaults, how a refusal stops the loop, and
  cancellation. It may adjust `PendingEvents` and `MarkHandled` if the loop needs something
  this note did not foresee.
- **Progress across a process.** A loop in another process keeps its own count of
  what it handled, because marks do not cross the wire. If a reconnecting client
  needs the server to remember, the `stdio` REPL or the web Play tab adds a message for
  it.
- **A recorded log's file.** `ddown play --record` decides what wraps the JSON array
  of sends in a file, such as which playbook it belongs to.
- **A message the wire cannot read.** Today reading fails with an error, and the
  host reports it however its transport does. The `stdio` REPL's handshake decides
  whether the protocol answers an unreadable message itself.
- **A schema for the wire.** The fixture schema describes every command and every
  event's claim, though not a refusal's explanation. A schema of the wire's own
  arrives with the REPL, the first host outside .NET to read it.
- **Effects exactly once across a restore.** A replay leaves the last step's effects
  pending, so a host that picks up performs them at least once. Exactly once needs
  the effect ordinal, which arrives with saves.
