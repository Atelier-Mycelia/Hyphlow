---
name: hyphlow-port-fungus-command
description: Port a Fungus command or event handler into the Hyphlow repo (development of Hyphlow itself, not use of it in a game). Use whenever the user wants to bring over, port, restore or add a Fungus command/event handler, says "port X from Fungus", names a Fungus command that Hyphlow lacks, or asks to recover something from AmanitaLegacyCollection. Covers where to look, naming, serialization compatibility, folder placement, and tests.
---

# Port a Fungus command / event handler into Hyphlow

Users migrate existing Fungus and Amanita projects, so a port has to be findable under its Fungus name and has to deserialize old data. Most of this skill is about those two things.

## 1. Find the source, in this order

1. **Hyphlow first.** Grep `Assets/Hyphlow/Runtime` for the name. Many legacy parts were already reintegrated, and the command may exist under a different folder or a `Fungus*`/`Legacy*` name.
2. **Fungus**: https://github.com/snozbot/fungus/ (`Assets/Fungus/Scripts/Commands/...`).
3. **`E:\Github\_AtelierMycelia\AmanitaLegacyCollection`**: only for what is still left there. Treat it as reference, not as a dependency.

Hyphlow is only the visual-scripting core, so check scope before porting. If the command belongs to another system, stop and say so instead of porting it here:

- **Dialogue** (Say, Menu, Portrait, SetSayDialog, ...): sibling `Amanita` repo.
- **Saving** (Delete Save Key, Save Variable, Load Variable, Save Point, ...): sibling `Marasmius` repo, the modular save system (`E:\Github\_AtelierMycelia\Marasmius`). Hyphlow's `SetSaveProfile` is a leftover from before that split; don't build on it.
- **Tweens** (Move/Rotate/Scale/Shake/Punch, StopTween, ...): HyphaTween, bridged in `Runtime/HyphaTweenInt`.
- **Collections**: already planned as a variable-based reintegration (based on Match3RPG's version), not a straight port.
- **Lua**: not part of Hyphlow.

When unsure whether something is core, ask the user before writing code.

## 2. Port it

- Keep the **Fungus class name and menu name** so users can find it. Hyphlow's `Command.Name` strips the "Command" suffix, so don't add one just for style.
- Namespace `AtMycelia.Hyphlow`, with `[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]` so existing scene/prefab references still resolve. Look at `Commands/Flow/Quit.cs` for the shape: `[CommandInfo(category, name, summary)]`, `[AddComponentMenu("")]`, `OnEnter`, and a `GetButtonColor` that returns the matching `CommandColors.*`.
- Put it in the category folder under `Assets/Hyphlow/Runtime/Commands/` (Animation, Audio, Flow, Input, Math, Physics, Property, Scene, Scripting, Sprite, UI, Variable, Vector3). Tween-based ones go in `Runtime/HyphaTweenInt/Commands`. Don't create a folder for a single script.
- Fungus serialized fields: keep the serialized name, and add `[FormerlySerializedAs]` for any field you rename. Fungus's old `Variable`/`VariableData` types are legacy here; use the new `Muscariable` / `*VarDatas` model for variable-typed fields, and check how a neighbouring ported command does it.
- Replace Fungus statics (`FungusManager`, LeanTween) with their Hyphlow equivalents (`HyphlowManager.S`, HyphaTween). Prefer the `Signals/` buses over direct coupling.
- Runtime code can't reference `UnityEditor` outside `#if UNITY_EDITOR`, and can't use APIs missing from Unity 2022.3 (Unity 6 is also supported).
- Code style: tabs are kept where the file uses them, `_camelCase` private/protected fields, lifecycle hooks/serialized fields `protected`, callees after their first caller, comments explain why. Match the file neighbours rather than reformatting them.

### Lessons from earlier ports

- **Sibling projects can hold a newer design than Fungus's.** Match3RPG (`E:\Github\_JamProjects\Match3RPGJamProject\Assets\Plugins\HyphlowExtensions`) has Hyphlow-native work that never moved into the core (Collections live there). Grep it for the command name before porting from Fungus, and keep the Fungus class names on top of that model.
- **Variable-typed fields**: use `VariableReference` with `[ContentTypeConstraint(...)]` for "pick a variable" fields, and `*Data` types (`IntegerData`, `BooleanData`, `StringData`) for "literal or variable" ones. Register the Data fields in `RefreshVariableDataCache()` and cover both in `HasReference`.
- **New UXML/USS**: a `<Style src>` needs the stylesheet's `fileID=...&guid=...` (take the guid from its `.meta` once Unity has made it). Without the guid it resolves in a package install but silently drops in this repo, where Hyphlow sits in `Assets/`. Test with `template.CloneTree().styleSheets.count`.
- **New variable types** are picked up by the existing row-handler coverage tests (`VariableRowHandlerCoverageTests`), so a missing handler or template fails there.
- **Loops/conditions** (subclasses of `Condition`) need a real Block run, so test them in PlayMode with a recorder command, not through `OnEnter`.

## 3. Keep Fungus's script GUID

This is what stops upgrading projects from getting missing-script components, so it matters more than the class name. Every ported script's `.meta` must carry the **same GUID as Fungus's** (AmanitaLegacyCollection's copies keep them too, so `grep guid <that>.cs.meta` is the quick source; confirm against `snozbot/fungus` for anything you're unsure of). Unity gives a new file a fresh GUID, so after it creates the `.meta`, overwrite the `guid:` line and refresh. Applies to the command and to any MonoBehaviour it relies on (collections, legacy variable types). A name clash with a new Hyphlow type means the new one gets renamed; the Fungus one never does.

Add the script to the GUID table in `Tests/Editor/Collections/FungusCollectionScriptGuidTests.cs` (or a table like it) so a drift fails a test.

## 4. Unity side effects

Unity generates the `.meta` files. Don't hand-write new GUIDs (the Fungus one above is the exception). If the editor is closed or disconnected, tell the user the new files need to be opened in Unity so `.meta` files exist before committing.

## 5. Tests

Add a test next to similar ones (`Assets/Tests/Editor/Commands/` for EditMode, `Assets/Tests/PlayMode/` when it needs frames). In tests, add commands with `AddComponent`, not `Flowchart.AddCommand`: `AddCommand` records Undo steps, and the test runner's rollback resurrects destroyed test objects into the open scene.

Run them with the `hyphlow-run-tests` skill, not directly.

## 6. Report

Say where the command landed, what Fungus source it came from, any behavior you changed on purpose, and anything dialogue-ish or editor-only you skipped.
