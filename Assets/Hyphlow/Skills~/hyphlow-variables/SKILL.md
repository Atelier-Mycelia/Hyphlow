---
name: hyphlow-variables
description: Create, scope, read, write and wire up Hyphlow variables (Muscariables) - on a Flowchart or in a shared VariableSet - including pointing commands like Set Variable, If and Wait at them, cross-Flowchart access, {$Var} text substitution, and start-value/reset behavior. Use whenever a task involves Hyphlow variables, "a variable that other Flowcharts/commands can use", global state, making a command read or write a variable from an Editor script, or fixing a variable that doesn't resolve. For defining a brand-new variable TYPE, use hyphlow-extend; for assembling whole Flowcharts, hyphlow-build-flowchart.
---

# Hyphlow variables

## The model in one paragraph

A variable is a **Muscariable** (plain class, `Muscariable<T>`), stored in a **variable source**:
a `Flowchart` (local game logic) or a `VariableSet` (a ScriptableObject asset, shareable across
scenes). Commands never hold a variable directly. They hold a **reference**: the source plus the
variable's byte `ItemId` (so renaming a key doesn't break anything, and deleting a variable leaves
a reference that no longer resolves). A command argument that can be "a typed-in value *or* a
variable" is a **VarData** (`IntegerData`, `FloatData`, `StringData`...). A command that edits or
compares an arbitrary variable (`SetVariable`, `If`) uses an **`AnyVariableAndDataPair`**: a left
hand variable plus a right hand value or variable.

`Muscariable`s are current. The `Variable` MonoBehaviours in `Variables/OldVariables` are Fungus-era
legacy: don't create them. (`OldVariables` also holds `VariableData`/`VariableReference`/
`AnyVariableAndDataPair`, which are current despite the folder name.)

## Where should a variable live?

| | Flowchart variable | `VariableSet` variable |
|---|---|---|
| Scope of use | One Flowchart's logic (and others, if Public) | Anywhere, any scene |
| Created by | `flowchart.AddNewVariable<T>(...)` | A `VariableSet` asset |
| Visibility | Its `AccessScope` | Always global |
| Saved | Up to the saving package | If **Include In Saves** is on |
| Appears in variable pickers | Private only for its own Flowchart | If **Include In Registry** is on |

Use a **Flowchart variable** for state of one sequence (a counter, a flag). Use a **VariableSet**
for state several Flowcharts or scenes share (player stats, settings). Prefer Public variables
for a couple of Flowcharts talking to each other; reach for a VariableSet once it's more than
that. Don't put game-wide state on a Flowchart that might not be loaded.

Things to know about sets: in the Editor, **changes made in Play Mode are undone when Play Mode
ends**. In a player build, a set is only available if it's in a `Resources` folder or referenced
by a scene. Game save/load of variables belongs to the saving package (Marasmius), not Hyphlow.

## Scope

`AccessScope` says who can see a variable, and mainly decides what other Flowcharts' pickers and
`{$Var}` lookups can find:

- **Private** (default): only its own Flowchart.
- **Public**, **ReadOnly**, **Global**: visible to other Flowcharts. Check with
  `AccessScopeDefaults.IsVisibleToOutsiders(scope)`. Don't mask scopes with bit operators; the
  enum isn't `[Flags]` (and the old mask constant is obsolete).
- **Global** is legacy for Flowchart variables (VariableSets are global by definition and
  ignore the scope you pass).
- **Protected** and **Null** currently do nothing special.
- **ReadOnly** means "visible, not meant to be written". I haven't found code that enforces it
  at runtime, so treat it as intent, not protection.

## Creating variables from code

```csharp
// On a Flowchart
IVariable<int> score = flowchart.AddNewVariable<int>("score", 0, AccessScope.Public);

// Or by runtime type when T isn't known at compile time
Muscariable v = flowchart.AddNewVariableOfContentType(typeof(float), "speed");
```

- **The key can change.** Keys are made unique within the source, so a second `"score"` becomes
  something else. Always read `variable.Key` back, or keep the returned object. Don't assume the
  key you asked for.
- The content type picks the variable type (`int` → `IntMuscariable`, `string` → String...). If no
  Muscariable exists for a type, it won't be created. Look in `Runtime/Variables/Muscariables`, or
  write one with the `hyphlow-extend` Skill.
- **Never assign `ItemId`s yourself.** The source's manager hands them out (bytes, 0 invalid,
  unique per source). A source holds at most ~255 variables; if a Flowchart is near ~50, split it.
- Variables added while the game is running take their *current* value as the value `OnReset`
  returns to.

### A VariableSet from code

```csharp
var set = ScriptableObject.CreateInstance<VariableSet>();
AssetDatabase.CreateAsset(set, "Assets/MyGame/PlayerStats.asset");
set.AddNewVariableOfContentType<int>("health", 100);   // scope is forced to global
set.Refresh();                                         // assigns its UniqueId, since it's an asset now
EditorUtility.SetDirty(set);
AssetDatabase.SaveAssetIfDirty(set);
```

The *Variable Sets* tab of the Hyphlow control panel (Myceliarium) does the same through a UI and
handles unique ids and duplicates; prefer telling the user to use it unless you're scripting
many sets. Never copy a set asset's file by hand: the copy shares the original's `UniqueId`.

## Reading and writing

```csharp
IVariable v = flowchart.GetVariable("score");               // by key (ordinal), or null
var typed = flowchart.GetVariableOfType<IntMuscariable>("score");
int n = ((IVariable<int>)v).Value;
v.BoxedValue = 5;                                           // untyped
v.Apply(SetOperator.Add, 3);                                // Assign/Negate/Add/Subtract/Multiply/Divide
bool big = v.Evaluate(CompareOperator.GreaterThan, 10);     // Equals/NotEquals/Less/Greater(OrEquals)
```

- `Muscariable ==` compares **values**. Use `ReferenceEquals` for identity.
- **Listening:** `muscariable.OnValueChanged` (per variable), or the static
  `VariableSignals.PostValueChange` / `VariableAdded` / `VariableRemoved`. Unsubscribe.
- **Resetting:** `variable.OnReset()` returns one to its start value;
  `flowchart.ResetFlowchart(resetCommands, resetVariables)` does the whole Flowchart.
- To read through a reference (the way commands do), `VariableReference.GetValue<T>()` /
  `SetValue<T>()` convert compatible types (a Number read as float, vectors...) and log an error
  instead of throwing.

## Making commands use variables (the Editor-script recipe)

Command fields are `protected`, so scripts set them by reflection (or `SerializedObject`). Use the
`SetField`/`GetField` helpers in the template. Three shapes cover almost everything:

**1. A VarData argument** (e.g. `Wait`'s duration): the VarData has a public `VarRef`.

```csharp
var wait = new Wait();
FloatData duration = (FloatData)GetField(wait, "_duration");
duration.VarRef = speedVariable;     // now reads the variable; null goes back to the literal
duration.Value = 2f;                 // only the literal (when VarRef is null)
block.Add(wait);
wait.Refresh();                      // gives the data an owner
```

`VarRef` throws `InvalidCastException` if the variable's content type doesn't fit. A VarData's
owner defaults to the command's own Flowchart; for a variable on **another** source, set
`data.VarOwner = thatSource` (or assign `VarRef` first, which also sets the owner).

**2. `SetVariable`** (left variable `op` right value or variable):

```csharp
var set = new SetVariable();
var pair = (AnyVariableAndDataPair)GetField(set, "_anyVar");
pair.LhsVariable = score;                    // also records the owner
pair.Data.SetFor(score.ContentType);         // choose the right-hand data kind
pair.Data.BoxedValue = 5;                    // literal; or pair.Data.VarRef = otherVariable
SetField(set, "_setOperator", SetOperator.Add);
block.Add(set);
```

**3. `If` / `While`** (a list of conditions):

```csharp
var cond = new AnyVariableAndDataPair { LhsVariable = score };
cond.Data.SetFor(score.ContentType);
cond.Data.BoxedValue = 10;
var ifCmd = new If();
SetField(ifCmd, "_conditions", new List<ConditionExpression>
{
    new ConditionExpression(CompareOperator.GreaterThanOrEquals, cond)
});
block.Add(ifCmd);
// ... body commands ...
block.Add(new End());                        // required, see hyphlow-build-flowchart
```

`templates/VariableLinkedCommandsExample.cs.txt` has these as a complete script. After
setting anything, call `cmd.Refresh()` and read `cmd.GetSummary()`: an unset variable shows
"Error: Variable not selected" or "Error: No variable selected", which is the quickest check.

## Text substitution: `{$Key}`

In string arguments, `{$score}` becomes the variable's `ToString()`. For code, call
`flowchart.SubstituteVariables(text)`. Lookup order:

1. The Flowchart's own variables.
2. Other Flowcharts **in the scene** whose variable is visible to outsiders (Public etc.).
3. Global VariableSets in the registry.

The first tier with a match wins, so a local variable shadows a same-keyed variable in another
Flowchart, which in turn shadows one in a VariableSet. Only the key is used, so **don't give
different variables the same key within one tier** (two other Flowcharts, or two sets) if you
rely on this: which one wins there isn't a rule you should lean on. An unknown key logs an error
and is left as `{$key}` in the text.

## Cross-Flowchart access

- Pickers in the Flowchart Window list: `This/{key}`, `[Others in Scene]/[{Flowchart}]/{key}` (only
  visible-to-outsiders variables) and `~Globals~/~{set}~/{key}`. Private variables of other
  Flowcharts are not offered.
- From code, get the other Flowchart (via `FlowchartRegistry`, which the scene Flowcharts are
  registered in, or a serialized reference) and use its `GetVariable`. In a command, assign
  that variable to a VarData's `VarRef` as above; the reference stores the other Flowchart as
  owner.
- A reference to a variable in a Flowchart that isn't loaded (another scene) doesn't resolve. Put
  state that has to be reachable across scenes in a **VariableSet**.

## Common mistakes

- Creating legacy `Variable` components. They're migrated away; use `AddNewVariable`.
- Assuming the key you asked for is the key you got (see above).
- Setting `Value` on a VarData that currently points at a variable. That writes **to the variable**.
  Set `VarRef = null` first if you mean the literal.
- Forgetting `cmd.Refresh()` after wiring, so VarData owners aren't set.
- Hand-editing YAML for `_itemId` / `_owningSource`. Use the API.

## Known gaps

Drafted from reading `Muscariable.cs`, `VariableManager.cs`, `VariableSet.cs`,
`VariableReference.cs`, `VariableData.cs`, `AnyVariableAndDataPair.cs`, `AnyVariableData.cs`,
`SetVariable.cs`, `VariableConditionHyphommand.cs`, `AccessScope*.cs` and the string-substitution
service. **Not compiled or run.** Unverified: that the three command recipes work end to end
(they reflect on `_anyVar`, `_setOperator`, `_duration` and `_conditions`, so a rename in
Hyphlow breaks them; the template fails loudly, not silently, if a field isn't found); that
`set.Refresh()` is enough to assign a new asset's `UniqueId`; and
that ReadOnly really isn't enforced anywhere. `Hyphlow` may also gain public setters for these
fields, which would make the reflection unnecessary.
