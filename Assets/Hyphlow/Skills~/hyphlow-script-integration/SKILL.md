---
name: hyphlow-script-integration
description: Drive Hyphlow Flowcharts from a game's own C# scripts at runtime - find a Flowchart, run and stop Blocks, wait for them to finish, pass data in and out through variables, send messages that Message Received handlers react to, hook Unity UI events, and listen to Hyphlow's signals. Use whenever a MonoBehaviour or other game code needs to trigger, observe or feed data to Hyphlow logic, or when a task says "call this Block from code", "run the Flowchart when X happens" or "get a result back from a Flowchart". For calling game code FROM a Flowchart, see the end of this Skill and hyphlow-extend.
---

# Using Hyphlow from game scripts

Game code never calls commands. It **starts Blocks**, **changes variables** the Block reads, and
**observes** when a Block ends. Everything runs on Unity's main thread: Blocks execute as
coroutines on their Flowchart.

Don't plan on assembling Flowcharts at runtime: `Flowchart.AddCommand` is editor-only, so a Block's
command list is built in the Editor (see `hyphlow-build-flowchart`) and driven from code.

## Getting hold of a Flowchart

```csharp
[SerializeField] private Flowchart _flowchart;      // best: assign in the inspector
```

- **Serialized reference** is the most robust, and it survives scene changes in the way Unity
  references usually do.
- `GetComponent<Flowchart>()` when the script is on the same object.
- `FindFirstObjectByType<Flowchart>()` (2022.3 and Unity 6) for a single Flowchart in the scene.
- `FlowchartRegistry.GetSceneFlowcharts()` lists every Flowchart currently enabled in the loaded
  scenes. A snapshot, so re-ask when scenes change.
- To refer to **one specific Block** from a script's inspector, a `BlockReference` field gives you
  a Block picker, and `.Block` resolves it. A plain `string` block name works too and is simpler.
  Names can change, ids can't. Renaming a Block in the editor breaks name-based code silently, so
  prefer `BlockReference` for anything important.

## Running a Block

```csharp
_flowchart.ExecuteBlock("Intro");                                  // by name, returns nothing

IBlock block = _flowchart.GetBlock("Intro");                       // null if there isn't one
bool started = _flowchart.ExecuteBlock(block, commandIndex: 0,     // from the start (or any command)
    onComplete: () => Debug.Log("Intro done"));
```

- **`ExecuteBlock(string)` logs a warning and does nothing** if the Block doesn't exist, is
  already running, or has no commands. It's the one to wire to UI events, because Unity's
  `UnityEvent` inspector can call it (one string argument).
- **`ExecuteBlock(IBlock, index, onComplete)` returns whether it started.** It returns false for a
  Block that's already executing, empty, or from another Flowchart.
- **A disabled Block** returns false *and invokes `onComplete` immediately*, as if it finished
  instantly. Don't read "onComplete ran" as "the Block did something".
- A Block **can't run twice at once**. A second `ExecuteBlock` while it runs is refused with a
  warning. Check `block.IsExecuting` first, or let the caller queue.
- The Flowchart's GameObject must be **active** (the coroutines live on it). Deactivating it stops
  its running Blocks.

## Waiting for a Block to finish

Prefer the callback:

```csharp
_flowchart.ExecuteBlock(block, 0, onComplete: OnIntroFinished);
```

Or in a coroutine, but only after you know it started:

```csharp
if (_flowchart.ExecuteBlock(block))
{
    yield return new WaitWhile(() => block.IsExecuting);
}
```

For observing without starting it yourself: `block.ExecStarted` / `block.ExecEnded` (per Block),
or the static `BlockSignals.BlockExecStarted` / `BlockExecEnded` (every Block, in every Flowchart).
Unsubscribe in `OnDisable`; statics outlive a script, and with *Enter Play Mode Options* set to skip
domain reload they outlive Play Mode too.

`flowchart.HasExecutingBlocks()` and `flowchart.GetExecutingBlocks()` say what's running now.

## Stopping

`flowchart.StopBlock("Intro")` (logs an error if the Block isn't found), `flowchart.StopAllBlocks()`,
or `block.Stop()`. The active command gets `OnStopExecuting`, so waits and tweens clean up.
`onComplete` **also runs when a Block is stopped**: it means "this run ended", not "it finished its
commands". If you need to tell the two apart, set a variable at the end of the Block, or keep your
own flag when you call `StopBlock`.

## Passing data in and out: variables

The clean interface between a game and a Flowchart is its variables (see `hyphlow-variables` for
the details):

```csharp
var score = (IVariable<int>)_flowchart.GetVariable("score");   // cache this; lookups are by name
score.Value = 10;                                              // before ExecuteBlock
_flowchart.ExecuteBlock(block, 0, () => Debug.Log(score.Value)); // read the result in onComplete
```

- A Block reads the variable's value *when its command runs*, so set inputs before starting it
  (or any time before that command).
- `GetVariable` returns null for a missing name, so check it. Null at game start usually means you
  asked before the Flowchart was ready.
- A **Public** variable can be read from a script holding any Flowchart reference; Private ones
  still can, since scope limits other *Flowcharts*, not code.
- `variable.OnValueChanged` tells game code when Hyphlow logic changed a variable (a score, a flag).
  That's often cleaner than polling.

## Messages

Message Received handlers react to a message with a matching name. From code, raise the signal
the Send Message command raises:

```csharp
FlowchartSignals.MessageSent(_flowchart, MessageTarget.AllFlowcharts, "PlayerDied");
```

`AllFlowcharts` reaches every Flowchart's matching handler. `SameFlowchart` only reaches handlers in
the Flowchart you pass as sender. This signal drives the current **Message Received** Hyphandler;
the old Message Received components aren't triggered by it. Use messages for loose events ("something
happened"), and `ExecuteBlock` when you mean one specific Block.

## UI and other Unity events

- A `Button.onClick` can call `Flowchart.ExecuteBlock(string)` straight from the inspector, no code.
- For new designs, prefer Hyphlow's own **Button Clicked** (and other UI) event handlers, so the
  wiring lives in the Flowchart, not a scene's UnityEvents.
- To react to Unity physics, input and lifecycle messages, use the matching Hyphandler (Collision,
  Trigger, Key Pressed, Input Action, Game Started...) instead of a script that calls
  `ExecuteBlock`.

## Game code called from a Flowchart

The reverse direction: the Scripting commands (Invoke Method, Call Method, Invoke Event...) call
into game code without you writing glue; check each one's source for what it supports. For anything
they don't cover, write a custom command (`hyphlow-extend`): a few lines, serialized properly, and it
shows up in the menu.

## Timing and lifecycle

- To run your own startup once Hyphlow is ready (to instantiate a prefab of Flowcharts before the
  first scene loads, say), derive from `AtMycelia.MaintenanceModule`, override `RunStartup`, and
  give it a `Priority` above `HyphlowOrder.EndPriority`. Don't use
  `[RuntimeInitializeOnLoadMethod]` for this, since Unity doesn't order it against Hyphlow's
  startup. Add `[Preserve]` so code stripping keeps the class, and don't yield before the work that
  has to beat the first scene load.
- A Flowchart makes its helper components when first touched or enabled. Call it in `Start` or
  later, and not in `Awake` of an unrelated script, to be safe.
- **Game Started** handlers run from the Flowchart's own `Start`, after a configurable number of
  frames. Don't assume your own `Start` runs before or after it.
- Destroying or disabling a Flowchart ends its Blocks. A reference you held may then be null (use
  Unity's `== null`, not `?.`).
- Hyphlow's signals are static: `-=` before `+=`, and unsubscribe in `OnDisable`/`OnDestroy`.

## Common mistakes

- Calling `ExecuteBlock` each frame. It's refused while the Block runs, and logs a warning each time.
- Treating `onComplete` as "succeeded". It also fires on stop.
- Waiting on `block.IsExecuting` without checking `ExecuteBlock` returned true. That loops forever
  or returns at once, depending on the timing.
- Hard-coding Block names that designers may rename.
- Referencing `UnityEditor` or Hyphlow's Editor assembly from runtime scripts.
- Trying to add commands to a Block from a runtime script. Build them in the editor.

## Known gaps

Drafted from `Flowchart.cs`, `BlockExecutionManager.cs`, `Block.cs`, `BlockReference.cs`,
`FlowchartSignals`, `MessageReceived.cs`, `SendMessage.cs` and `FlowchartRegistry`. **Not compiled or
run.** Unverified: the `Start`/`Awake` ordering advice; that `MessageSent` accepts a null sender from outside
a Flowchart (the Hyphandler handles `AllFlowcharts` regardless, but I'd pass a real Flowchart);
and what the Scripting commands support, which I haven't checked individually.
