---
name: hyphlow-run-tests
description: Run Hyphlow's EditMode/PlayMode tests through Unity MCP safely, while developing Hyphlow itself. Use whenever the user asks to run tests, verify a change in Unity, re-run a failing test, or when you finish a code change and want to check it. Handles the instance hash, dirty-scene check, disk space check, and cleanup verification afterwards.
---

# Run Hyphlow tests through Unity MCP

Test runs in this repo have two known ways of causing damage: they once saved test Flowcharts into `preTitleScreen.unity`, and they grow `Library/Artifacts` on a nearly full E: drive. The steps below exist to prevent both.

## Before the run

1. **Instance.** Read `mcpforunity://instances` (server `unityMCP`) first. Other Unity projects can share the MCP server, so pass `unity_instance=Hyphlow@d90dd8ed154f8a25` on every Unity tool call that accepts it. Some tool schemas don't expose that parameter; when `Hyphlow@d90dd8ed154f8a25` is the only instance listed, routing is unambiguous and you can proceed. If several instances are listed and a tool can't take the parameter, stop and ask. Never call `set_active_instance`. If the hash isn't listed, stop and tell the user.
2. **Connection.** If the unityMCP server is down (ECONNREFUSED), say so. The editor may be closed or the bridge not started. Don't try to run tests another way.
3. **Scenes.** Call `manage_scene get_loaded_scenes`. If a real scene is dirty (unsaved changes), do not run. Ask the user first. Note which scene is open and its root-object count so you can compare afterwards.
4. **Disk.** Run `df -h /e`. E: is nearly full and uses 1 MB clusters. If under about 2 GB is free, warn the user and prefer a targeted test group over a full run. Never delete parts of `Library` by hand.
5. **Scope.** Prefer the test group or fixture relevant to the change (EditMode assemblies: `HyphlowTests`, `HyphlowEditorTests`; PlayMode: `Assets/Tests/PlayMode`). Run everything only when asked or when a change is broad.

## During

- Use the `unity-mcp-skill` for the tool details. `execute_code` doesn't work in the Unity 6 editor (no Roslyn); use a temporary editor script and delete it (and its `.meta`) afterwards.
- Watch the Editor log for compile errors first. A failed compile looks like "0 tests ran".

## After the run

1. `git status` for changed `.unity`, `.prefab` or asset files that the tests shouldn't have touched. Test objects can come back into the open scene when the runner rolls back Undo steps (a test that used `Flowchart.AddCommand` instead of `AddComponent` is the usual cause). Compare the scene's root count to the one from before.
2. If a scene was polluted, report it and offer to discard the change. Don't discard the user's files without asking.
3. Report failures with the test name and message verbatim. Don't summarise a failure as a pass, and say plainly if you skipped part of a suite.
4. Mention the free-space number again if it dropped noticeably.
