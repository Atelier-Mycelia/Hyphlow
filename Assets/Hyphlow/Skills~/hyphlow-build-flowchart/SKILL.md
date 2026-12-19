---
name: hyphlow-build-flowchart
description: Build or modify a Hyphlow Flowchart (Blocks, Hyphommands, Hyphandlers, Muscariables) in a Unity scene or prefab, using Hyphlow's C# API from an Editor script. Use whenever a task is to create, fill in, or edit a Flowchart in a project that has the com.ateliermycelia.hyphlow package installed, including "make a Flowchart that does X", "add a Block/command/variable", or "set up a game-start sequence with Hyphlow". Do not hand-edit scene or prefab YAML for Flowcharts.
---

# Building a Hyphlow Flowchart from code

A Flowchart is serialized Unity data, not code, and its pieces are linked by byte IDs and
`[SerializeReference]` lists. Hand-written scene/prefab YAML for it will look fine and load
broken. **Always build through the C# API in an Editor script**, then save the scene/prefab
through Unity.

## Vocabulary (what's what)

| Term | Is | Notes |
|---|---|---|
| `Flowchart` | MonoBehaviour | Owns Blocks and variables. Registry key is its `UniqueId`. |
| `Block` | MonoBehaviour on the same GameObject | A sequence of commands. Has a name, an optional event handler. |
| **Hyphommand** | plain `[Serializable]` C# class (`Hyphommand`) | The current command kind. Stored inside the Block. Examples: `Wait`, `SetVariable`, `If`, `Call`. |
| `Command` | MonoBehaviour | **Legacy** kind. Don't create new ones except perhaps for testing in the Hyphlow repo or a fork thereof. |
| **Hyphandler** | plain `[Serializable]` C# class (`Hyphandler`) | The current event-handler kind. Example: `GameStarted`. |
| `EventHandler` | MonoBehaviour | **Legacy** kind. Don't create new ones except perhaps for testing in the Hyphlow repo or a fork thereof. |
| **Muscariable** | plain class (`Muscariable<T>`) | The current variable kind, stored in the Flowchart's `VariableManager`. |
| `Variable` | MonoBehaviour | **Legacy**. Auto-migrated; don't create. |
| VarData (`FloatData`, `StringData`, ...) | plain class | How a command takes an argument that is either a literal or a variable. |

Types in `AtMycelia.Hyphlow.Legacy` are legacy twins of current types with the same short name
(`Legacy.Wait` vs `Wait`). Use the ones in `AtMycelia.Hyphlow`, and watch your `using`s.

## Rules that prevent corrupt Flowcharts

1. **Use `block.Add(new SomeHyphommand())`, not `Flowchart.AddCommand<T>()`.** The latter only
   handles legacy MonoBehaviour commands.
2. **Assign handlers with `block.EventHandler = new GameStarted();`.** The setter sets the
   handler's `ParentBlock` and clears any previous handler. One handler per Block.
3. **IDs are bytes, 0 is invalid, unique per owner**: Block ids per Flowchart, command ids per
   Block, variable ids per Flowchart. Never assign IDs yourself; `Add` and `AddNewVariable` do.
   (Exception: tests in the Hyphlow repo or a fork thereof.) A container can technically hold
   255 items, but getting anywhere near that means the design should be split up, not packed
   into one container. As a rule of thumb, keep a Flowchart under ~50 Blocks and variables and
   a Block under ~50 commands, and split larger designs across Flowcharts.
4. **Structured commands must be closed.** `If`, `While`, `LoopRange` need a matching `End`
   added after their body. `Else`/`ElseIf` go between an `If` and its `End`. Indentation is
   derived from this.
5. **Every async command must eventually call `Continue()`.** Built-in ones do. This matters
   only when you also write custom commands (see the `hyphlow-extend` Skill).
6. **Block names must be unique within a Flowchart** and are how `ExecuteBlock("Name")` and
   `Call` find them. `CreateBlock` suggests a unique name; set `BlockName` right after creating.
7. **Keep the Flowchart's own GameObject for everything.** Blocks, legacy components and the
   manager components are all on the Flowchart's GameObject. Don't spread them out.
8. **Save through Unity** (scene or `PrefabUtility`), after `EditorUtility.SetDirty`.
   Never write the asset file yourself.

## Recipe

```csharp
// Editor-only script, in an Editor asmdef or an Editor folder. References AtMycelia.Hyphlow.Core.
var go = new GameObject("Intro Flowchart");
var flowchart = go.AddComponent<Flowchart>();

// Variables (Muscariables). Content type picks the variable type.
flowchart.AddNewVariable<int>("score", 0, AccessScope.Private);

// A Block with a Hyphandler
var block = flowchart.CreateBlock(new Vector2(0, 0)) as Block;
block.BlockName = "Intro";
block.EventHandler = new GameStarted();

// Commands, in order
block.Add(new Wait());
// ... configure fields: see "Setting command fields"

flowchart.Refresh();
EditorUtility.SetDirty(go);
EditorSceneManager.MarkSceneDirty(go.scene);
EditorSceneManager.SaveScene(go.scene);   // or PrefabUtility.SaveAsPrefabAsset(go, path)
```

`templates/BuildFlowchartExample.cs.txt` is a complete, runnable starting point. Copy it into
an Editor folder as a `.cs` file and edit.

### Setting command fields

Hyphommand fields are `protected [SerializeField]`, so there is often no public setter. In
order of preference:

1. **A public property or constructor**, if the command has one. Check the command's source
   in the package (`Runtime/Commands/...`). VarDatas have constructors (`new FloatData(2f)`).
2. **Reflection on the field** (the template has a `SetField` helper). Then call
   `cmd.Refresh()` so VarData caches and owners are rebuilt.
3. **`SerializedObject` on the Block**, editing `_hyphommands.Array.data[i].<field>`. Use this
   when you need Undo or prefab-override-aware edits. Note `i` is the index among Hyphommands
   only, not the full command order.

**Commands that point at a variable** (`If`, `SetVariable`, `While`, or any VarData argument bound
to a variable) have recipes in the `hyphlow-variables` Skill: a VarData takes `data.VarRef =
variable`, `SetVariable` and the conditions use an `AnyVariableAndDataPair` (`LhsVariable` plus
`Data.SetFor(...)`). They go through the same reflection helper as above. Call `cmd.Refresh()` and
check `cmd.GetSummary()`; an unset variable shows an "Error: ..." summary. Do not fabricate
`_itemId`/owner values by hand.

## Choosing what to use

- **Commands**: browse `Runtime/Commands/` in the package by category folder (Flow, Variable,
  Property, Math, Physics, Scene, Input, Animation, Audio, Sprite, UI, Vector3...). Skip
  `Commands/Legacy` (except for testing in the Hyphlow repo or a fork thereof). Each has a
  `[CommandInfo(category, name, help)]`. A generated reference is in the `hyphlow-command-reference` Skill when available.
- **Event handlers**: `Runtime/EventHandlers/` (GameStarted, KeyPressed, Collision,
  ButtonClicked, InputActionEventHandler, MessageReceived, UpdateTick...). Skip `Legacy`
  (same testing exception).
- **Variable types**: `[VariableInfo]` types in `Runtime/Variables/Muscariables`. `AddNewVariable<T>`
  finds the right one by content type.
- **Fungus users**: names are kept, so "Fungus `Set Variable`" is `SetVariable`.

## Running and verifying

- **Play mode**: a `GameStarted` Block runs on its own. Otherwise call
  `flowchart.ExecuteBlock("Name")` from a script.
- **Check the console.** Failed `Add`s, unregistered commands and handler problems are logged
  as errors/warnings, not thrown.
- **Re-read your result.** After saving, reload the scene and confirm the Block count, command
  order and variable list. A command that silently didn't register is the usual failure.
- A Block with no commands, a disabled Block, or one already executing, won't run again.

## Doing this without Unity MCP

The recipe doesn't need MCP; it needs *something that runs C# inside the Unity Editor*.

1. **Unity MCP available** → write the script, let Unity compile it (check the console for
   compile errors), then run it via its menu item or `execute_menu_item`.
2. **Editor is open, no MCP** → write the script with a `[MenuItem]`, tell the user to focus
   Unity, wait for compile, and click the menu item. Ask them to paste the console output.
3. **Editor is closed** → run it headless:
   `Unity -batchmode -quit -projectPath <project> -executeMethod MyBuilder.Build -logFile -`
   (Unity must not have the project open elsewhere. Put the entry point in an Editor
   script as `public static void Build()`.) The script should call
   `EditorSceneManager.OpenScene(...)` first, since a batch run starts with no scene loaded.
4. In every case the script is a **throwaway**: tell the user where it is, and delete it after
   it has run unless they want to keep it.

## Known gaps

This Skill was drafted from reading the source and has **not been run end to end**.
Unverified: the template compiling as written; the variable-linked recipes in
`hyphlow-variables` (themselves untested); and whether `Add(cmd)` with default `triggerSignals: true`
is right outside the Flowchart Window for every command (the tests use `false`, the
editor menu uses `true`). Re-verify those against `Block.cs` / `Hyphommand.cs` before
trusting them in a release.
