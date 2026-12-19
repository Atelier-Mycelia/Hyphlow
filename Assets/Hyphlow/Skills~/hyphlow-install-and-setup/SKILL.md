---
name: hyphlow-install-and-setup
description: Install Hyphlow (com.ateliermycelia.hyphlow) into a Unity project and get it working - the four Git packages it needs and their order, Unity version and input-system requirements, what Hyphlow creates on first run, how to confirm the install, and how to diagnose compile errors after installing or upgrading. Use whenever a task is to add Hyphlow to a project, upgrade it, find out why it won't compile or its windows/menus are missing, or check that a project is ready before building Flowcharts. Do this before the hyphlow-build-flowchart, hyphlow-variables and hyphlow-extend Skills if Hyphlow isn't installed yet.
---

# Installing and setting up Hyphlow

## Requirements

- **Unity 2022.3.30f1 or later**, including **Unity 6** (tested on 2022.3.30f1 and 6000.0.67f1).
  Hyphlow avoids APIs that 2022.3 lacks, so write any extension code the same way.
- **Git installed** and on the PATH. The packages come from Git URLs, and Unity can't fetch them
  without it.
- **Input System package** (`com.unity.inputsystem`, 1.7.0+) and **TextMeshPro**. Both are declared
  by Hyphlow's `package.json`, and Unity fetches them itself (they're registry packages). In Unity 6
  TextMeshPro lives in `com.unity.ugui` 2.0.
- **No particular render pipeline is required** by Hyphlow itself. (The sample scenes may need one;
  see "Where things are".)

## The four packages

Hyphlow depends on three other Atelier Mycelia packages. **Unity does not resolve Git-hosted
dependencies automatically**, so all four must be added by hand, and the dependencies first:

| Order | Package | Git URL (path part matters) | Version Hyphlow 0.8.1 declares |
|---|---|---|---|
| 1 | CommonLib | `https://github.com/Atelier-Mycelia/CommonLib.git?path=Assets/AtMyceliaCommonLib` | 1.4.1 |
| 2 | HyphaTween | `https://github.com/Atelier-Mycelia/HyphaTween.git?path=Assets/HyphaTween` | 1.2.0 |
| 3 | Myceliarium | `https://github.com/Atelier-Mycelia/Myceliarium.git?path=/Assets/Myceliarium` | 0.6.1 |
| 4 | Hyphlow | `https://github.com/Atelier-Mycelia/Hyphlow.git?path=Assets/Hyphlow` | (itself) |

*The repo's README lists only the first, second and fourth. Hyphlow also needs Myceliarium
(the control panel: global defaults, Variable Sets, Hyphration), so install it too.* Check the
versions in the table against `Packages/com.ateliermycelia.hyphlow/package.json`'s `dependencies`
in the target project; if the file says otherwise, it wins.

### Option A: Package Manager (the user, in the editor)

*Window > Package Manager > + > Add package from git URL*, once per row, in order.

### Option B: edit `Packages/manifest.json` (an agent, with or without the editor open)

`manifest.json` is plain JSON, so unlike scene YAML it is safe to edit directly. Add under
`"dependencies"`:

```json
"com.ateliermycelia.commonlib": "https://github.com/Atelier-Mycelia/CommonLib.git?path=Assets/AtMyceliaCommonLib",
"com.ateliermycelia.hyphatween": "https://github.com/Atelier-Mycelia/HyphaTween.git?path=Assets/HyphaTween",
"com.ateliermycelia.myceliarium": "https://github.com/Atelier-Mycelia/Myceliarium.git?path=/Assets/Myceliarium",
"com.ateliermycelia.hyphlow": "https://github.com/Atelier-Mycelia/Hyphlow.git?path=Assets/Hyphlow",
```

Then let Unity resolve it: focus the editor (or reopen the project). Headless:
`Unity -batchmode -quit -projectPath <project> -logFile -`. Don't edit `packages-lock.json`; Unity
rewrites it.

**Pinning:** append `#v{version}` to a URL to install that release, e.g. `...?path=Assets/Hyphlow#v0.8.0`.
Release tags are always `v` plus the version, with no suffix (a tag ending in `Dev` is a
development tag, not a release). Pinning all four packages to versions that go together is safer
than tracking the default branch, because an unpinned dependency may move ahead of what Hyphlow
expects.

### Option C: from disk (if Git URLs fail)

Download releases of all four, extract them somewhere, then *Package Manager > + > Add package from
disk* and pick each `package.json` (CommonLib first).

## Project settings

- **Active Input Handling** (*Project Settings > Player > Other Settings*) should be **Input System
  Package (New)** or **Both**. The Input Action handlers and commands are compiled out
  (`ENABLE_INPUT_SYSTEM`) otherwise.
- The **Key Pressed** event handler uses the *old* Input Manager and logs an error when it's
  disabled. Choose **Both** if the project uses it, or use Input Action handlers.
- Hyphlow ships `HyphlowStandard_IA.inputactions` among its resources.

## What Hyphlow does on its own

- **First editor start** creates **`Assets/Resources/Hyphlow/FcDefaultConfig.asset`** in the project
  (the global Flowchart defaults), if there isn't one. It must stay under a `Resources` folder or
  builds omit it. **Commit it.** It's the user's settings, not generated clutter.
- **Entering a scene at runtime** creates a `Hyphlow` manager object from the package's own prefab,
  parented under Atelier Mycelia's shared root. `HyphlowManager.S` is the singleton. There's nothing
  to place in a scene by hand.
- **Nothing migrates automatically.** Upgrading old Fungus/Amanita data is done on demand with
  Hyphration (see the migration notes below).

## Menus and windows

| What | Where |
|---|---|
| Flowchart Window (the graph editor) | *Window > Atelier Mycelia > Hyphlow > Flowchart Window* |
| Block Window | *Window > Atelier Mycelia > Hyphlow > Block Window* |
| Control panel (defaults, Variable Sets, Hyphration, editor preferences) | *Window > Atelier Mycelia > Control Panel* |
| New Flowchart in the scene | *Tools > Atelier Mycelia > Hyphlow > Create > Flowchart* |
| Export reference docs for commands and events | *Tools > Atelier Mycelia > Hyphlow > Utilities > Export Reference Docs* |

## Confirming the install worked

1. **Console is clean** after Unity finishes compiling. No `error CS` lines and no
   "Assembly ... has reference to ... which could not be found".
2. **The menus in the table exist.** If *Atelier Mycelia* is missing from *Window*, Hyphlow's editor
   code didn't compile.
3. **`Assets/Resources/Hyphlow/FcDefaultConfig.asset` exists.**
4. **A Flowchart can be created** (*Tools > ... > Create > Flowchart*), appears in the Flowchart
   Window, and survives saving and reopening the scene.
5. **Play mode:** a Block with a *Game Started* handler runs, and `HyphlowManager.S` isn't null. The
   `hyphlow-build-flowchart` Skill can build such a Flowchart.

## Diagnosing compile errors after an install or upgrade

- **"The type or namespace `AtMycelia`... / `Myceliarium`... could not be found"** or a missing
  assembly reference: a dependency isn't installed, was installed after Hyphlow, or is the wrong
  version. Check all four are in the manifest and each package's `package.json` version against the
  table. Then *Assets > Reimport All* if Unity still doesn't see them.
- **Errors in `Packages/...` files only**: the dependency versions don't go together. Pin all four
  to a matching set. Don't edit package files in `Library/PackageCache` (Unity overwrites them).
- **Errors in the user's own scripts** after an upgrade: read the new version's entries in
  `Documentation/Migration.md` (it ships inside the Hyphlow package, newest first, and says
  "Action needed", "Check" or "None" for each change). Read every section between the old and new
  versions.
- **Player builds fail with editor-only API errors**: Hyphlow's own runtime code is guarded with
  `#if UNITY_EDITOR`; if your code references `UnityEditor` from a runtime assembly, guard it too.

## Upgrading

1. Read `Documentation/Migration.md` from the *new* version, between the two versions.
2. Bump **all four** packages together (the versions in the table move with Hyphlow's
   `package.json`), in dependency order.
3. Let it compile, then run the checks above.
4. Old Fungus/Amanita or legacy Hyphlow data: use **Hyphration** in the control panel on demand.
   Don't hand-edit scene YAML.

## Where things are

- Package contents (**the shippable part**, `Assets/Hyphlow` in the repo): runtime code, editor
  code, `Resources` (UXML/USS, icons, the manager prefab), `Documentation/`.
- **Sample scenes** (`Assets/HyphlowSamples`) are in the repository, not the package, and are meant
  to become a separate package. They may need a particular render pipeline. To see them now, clone
  the repo and open it as a project, or ask the user.
- Package asmdefs: `AtMycelia.Hyphlow.Core` (runtime; auto-referenced, so scripts in
  `Assembly-CSharp` see it) and `AtMycelia.Hyphlow.Editor` (editor-only). A game asmdef needs to
  reference them by name to use Hyphlow types.

## Known gaps

Drafted from `package.json`, the repo's `Packages/manifest.json` and README, the default-asset
maintenance code, the runtime bootstrapper and the Myceliarium menu item. **Not tested on a clean
project.** Still open: whether TextMeshPro needs separate handling on Unity 6 (the requirements
section assumes it comes with `com.unity.ugui` 2.0), and what to do for a project that has neither
Input System setting enabled beyond the note above.
