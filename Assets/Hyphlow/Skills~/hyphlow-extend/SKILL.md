---
name: hyphlow-extend
description: Write custom Hyphlow building blocks in a Unity project - a new Hyphommand (command), Hyphandler (event handler), Muscariable (variable type) or VarData (literal-or-variable argument type), plus the row UI that lets a custom variable be edited in the Flowchart Window's variables panel (UXML, USS, RowVisualHandler) - so they show up in the Flowchart menus, run correctly and keep loading after refactors. Use whenever a task is to add a command, event handler or variable type to Hyphlow, "make a custom Hyphlow command/trigger", or to fix one that hangs, doesn't appear in the menu or loses its data. For assembling Flowcharts from existing parts, use hyphlow-build-flowchart instead.
---

# Extending Hyphlow

Hyphommands, Hyphandlers and Muscariables are plain C# classes stored in `[SerializeReference]`
lists. That gives three failure modes that compile fine and break later:

1. **A command that never calls `Continue()`** hangs its Block forever, silently.
2. **A type that is renamed, moved or re-namespaced without `[MovedFrom]`** loads as null; the
   data in every scene and prefab that used it is lost.
3. **A type missing `[Serializable]`, its info attribute, or reachable only from an assembly
   that Hyphlow can't see** doesn't show up in the menus.

Always write the **current** kinds. Don't subclass the legacy MonoBehaviour bases (`Command`,
`EventHandler`, `Variable`) unless you're working inside the Hyphlow repo itself.

## Where the code goes

- **Game code** can go in `Assembly-CSharp` (the Core asmdef is auto-referenced) or in your own
  asmdef that references `AtMycelia.Hyphlow.Core`.
- **Runtime asmdef must not use `UnityEditor`** outside `#if UNITY_EDITOR`. Editor-only code goes
  in an Editor-only asmdef/folder. Editor code that extends Hyphlow's UI (like variable row
  handlers) references `AtMycelia.Hyphlow.Editor` as well.
- Namespace is up to you. Hyphlow finds types through their attributes, not their namespace.
- Menu text comes from the attribute, so `Name`/class name can differ from the menu name.

## Hyphommand (a command)

Subclass `Hyphommand`. Template: `templates/CustomCommandAndHandlerExample.cs.txt`.

```csharp
[Serializable]                                   // not inherited; required on every subclass
[CommandInfo("My Game", "Heal Player", "Restores health to the player.")]
public class HealPlayer : Hyphommand
{
    [SerializeField] protected IntegerData _amount = new IntegerData(10);

    protected override void RefreshVariableDataCache()
    {
        base.RefreshVariableDataCache();
        _variableDataCache.Add(_amount);          // every VarData field goes here
    }

    public override void OnEnter()
    {
        base.OnEnter();                           // raises the exec-started signals
        PlayerHealth.Heal(_amount.Value);
        Continue();                               // ALWAYS, on every path
    }

    public override string GetSummary() => $"+{_amount.Value}";
}
```

### Rules

- **`OnEnter` does the work and then calls `Continue()`** (go to the next command) or
  `Continue(index)` (jump). Every code path must end in one, including error paths: if you
  `return` early on bad input, call `Continue()` first. Calling it when the Block has been
  stopped is a harmless no-op.
- **Async work** uses `StartCoroutine(...)` (a protected helper that runs on the Flowchart;
  **returns null** if the Flowchart's GameObject is inactive, so handle that by calling
  `Continue()`). Call `Continue()` when the work finishes. Override `OnStopExecuting()` to
  cancel it, since the Block can be stopped mid-command. See `Runtime/Commands/Flow/Wait.cs`
  for the pattern. Mark runtime-only fields `[NonSerialized]`.
- **Arguments that can be a literal *or* a variable use a VarData type** (`IntegerData`,
  `FloatData`, `StringData`...; see `Runtime/Variables/VariableDatas`), not a bare
  `int`/`float`. Use a plain field only for things that never come from variables (enums,
  flags). Read with `.Value`. **A VarData field must be added to `_variableDataCache` in
  `RefreshVariableDataCache()`**, or its variable reference never gets an owner and silently
  resolves to nothing.
- **Use `[SerializeField] protected`** for serialized fields, with `new XData(default)`
  initializers so they're never null. Fields are `protected`, not `private`, by Hyphlow's
  convention.
- **`[CommandInfo(category, name, help, priority, visibleToUser)]`**: category is the menu
  folder. A negative `priority` hides a command; two commands with the same name list only the
  higher-priority one. Don't reuse a built-in's category+name.
- **`GetSummary()`** is the text shown on the command's row. Return an error string when
  required fields are unset, like `"Error: Variable not selected"`.
- **`HasReference(IVariable)`** should return true if the command reads or writes that variable
  (lets the editor find uses). Override it when you have variable-bound fields.
- **Structured commands** (opening a scope like `If`) override `OpenBlock()` to return true and
  need a matching closer that overrides `CloseBlock()`. Subclass `ConditionHyphommand` /
  `VariableConditionHyphommand` instead of doing this by hand if you can.
- **No constructors with required arguments.** Hyphlow instantiates with `Activator`.
- **`Hyphommand` can't use MonoBehaviour messages** (`Update`, `OnDestroy`...). Use
  `TickSignals.Updated` (namespace `AtMycelia`, from CommonLib) for per-frame work and unsubscribe
  in `OnStopExecuting`.

## Hyphandler (an event handler)

Subclass `Hyphandler`. It fires its Block by calling `ExecuteBlock()`.

```csharp
[Serializable]
[EventHandlerInfo("My Game", "Player Died", "Runs when the player dies.")]
public class PlayerDied : Hyphandler
{
    protected override void SetSubs(bool on)
    {
        base.SetSubs(on);
        PlayerHealth.Died -= OnDied;              // always unsubscribe first: SetSubs can repeat
        if (on)
        {
            PlayerHealth.Died += OnDied;
        }
    }

    protected virtual void OnDied()
    {
        if (CanRespond)                           // false while disabled or its Flowchart is off
        {
            ExecuteBlock();
        }
    }
}
```

- **Subscribe and unsubscribe only in `SetSubs(bool)`.** The Block calls it on enable/disable.
  Never subscribe in a constructor.
- **A Hyphandler isn't a component**, so no `Update`, `OnMouseDown`, `OnTriggerEnter`. For
  per-frame, use `TickSignals.Updated/FixedUpdated/LateUpdated` (see `KeyPressed.cs`). For
  physics/mouse messages, look at how `PhysicsHyphandler` uses a notifier component.
- **Use `CanRespond`** before `ExecuteBlock()` in events that can arrive often or after disable.
- `SetSubsOnlyInRuntime` is true by default, so the handler doesn't react in edit mode. Override
  it to return false only if edit-mode response is the point.
- `ParentBlock`/`ParentFlowchart`/`HostGameObject` are available but **aren't set during
  deserialization**, so don't touch them in constructors or field initializers.
- One handler per Block. Several triggers for one sequence means several Blocks that `Call` it.
- Raise the events you subscribe to from Unity's main thread, since `ExecuteBlock()` uses the Unity API.

## Muscariable (a variable type)

```csharp
[Serializable]
[VariableInfo("My Game", "Inventory Slot", typeof(InventorySlot))]
public class InventorySlotMuscariable : Muscariable<InventorySlot>
{
    public InventorySlotMuscariable() : base() { }
}
```

- Subclass `Muscariable<T>`; the base provides value, start value, `Apply` and `Evaluate`.
  Override `IsArithmeticSupported`/`Apply` only for custom arithmetic. Numeric types should
  derive `NumericMuscariable<T>`.
- **The content type `T` must itself be serializable** (a `[Serializable]` struct/class, or a
  UnityEngine.Object reference).
- `[VariableInfo(category, display name, contentType)]` registers it. **One Muscariable per
  content type**; when two claim the same one, the menu-visible one wins.
- **Pair it with a VarData** or commands can't take it as an argument:

```csharp
[Serializable]
[VariableData(typeof(InventorySlot), typeof(IVariable<InventorySlot>))]
public class InventorySlotData : VariableData<InventorySlot>
{
    public InventorySlotData() : base(default) { }
    public InventorySlotData(InventorySlot start) : base(start) { }
}
```

  Built-in VarDatas also carry old `xxxRef`/`xxxVal` fields for Fungus migration; a **new**
  type has no legacy data, so it doesn't need them. Copy the shape of a small one in
  `Runtime/Variables/VariableDatas/UnityGeneralVarDatas.cs` if you need more.
- Operator `==` on Muscariables compares **values**, not identity. Use `ReferenceEquals` for
  identity.

### Showing it in the Variables panel

The Flowchart Window's variables panel builds each row from a UXML template plus a
`RowVisualHandler`. **A new Muscariable works at runtime with no editor code**, but what the
panel shows depends on what exists for its content type. Hyphlow resolves a handler by exact
content type, then by the closest base type, then falls back to a generic row:

| Your content type | You get | Do you need a handler? |
|---|---|---|
| Derives from `UnityEngine.Object` | The `UnityObject` row (an object picker) | Only for a more specific picker. |
| Anything else (enum, struct, plain class) | The generic row: **key and scope only, no value field**. The value can't be edited in the panel. | **Yes**, to edit it there. |

If the user wants to edit the value in the panel, write a handler. Editor-only code, in an
Editor-only asmdef that references `AtMycelia.Hyphlow.Core` **and** `AtMycelia.Hyphlow.Editor`.
Full example: `templates/CustomVariableRowExample.cs.txt` with `MoodVariableRow.uxml` and
`moodRowStyle.uss` (a custom enum, which is the common case).

1. **Handler class**: subclass `RowVisualHandler<TContent>` and add
   `[RowVisualHandler(menuName, contentType, typeDisplayName, pathToTemplate)]`. All four
   arguments must be non-empty or the attribute logs an error and the handler is skipped.
   `menuName` and `typeDisplayName` are informational only. `pathToTemplate` is relative to a
   `Resources` folder, with no extension. Handlers are found
   automatically; **one handler per content type** (a later one replaces an earlier one).
2. **Empty body is enough** when the template's `ValueField` is an `INotifyValueChanged<TContent>`
   (`FloatField`, `IntegerField`, `TextField`, `Toggle`, `ColorField`, `Vector3Field`...) or an
   `ObjectField` for a `UnityEngine.Object` type. `FloatRowVisualHandler` is literally an
   attribute on an empty class.
3. **Otherwise override two methods** (enums, structs, composite UI):
   - `BuildValueEditor(VisualElement valueField)`: runs once. Set up the field, register its
     change callback and call `ReportValueEdited(newValue)` from it, and assign `_applyToField`
     (what pushes a model value into the field).
   - `BindValue(IVariable)`: runs on every bind and model change; only needed if you're not using
     `_applyToField`. **Never raise edit events here** (use `SetValueWithoutNotify`).
   - For edits to something other than the value (like a toggle on the variable itself), call
     `ReportPropertyEdited(description, v => ...)` so undo and dirty-marking work. See
     `NumberRowVisualHandler`.
   - Rows are **pooled and reused**, so null any element references in `Dispose()`.
4. **UXML template contract.** Copy `MoodVariableRow.uxml` or a built-in one in
   `Resources/Editor/Uxml/VarRows/`. Required element names: `KeyInput` (TextField), `Scope`
   (EnumField), `RemoveButton` (Button), and `ValueField` (inside `ValueFieldHolder`). Missing ones
   log warnings, not exceptions, so check the console. `TypeLabel` is the type's text. Keep the
   `VarRowRoot` wrapper and the class names (`varRowTypeLabel`, `keyInput`, `scopeRoot`,
   `removeButton`, `varRowInputField`) so the shared stylesheet applies.
5. **Style sheet.** Link Hyphlow's `_variableRowStyle.uss` first (rows are
   `--default-row-width` = 435px wide, 30px tall; the type label, key field, scope and remove
   button take about half that, so size the value field to fit what's left), then your own USS
   for anything row-specific. Prefer a handful of classes to editing the shared sheet.
6. **Where the template lives.** `RowTemplates` loads with `Resources.Load`, so the UXML and
   USS go under a `Resources/Editor/` folder, the same way Hyphlow's own do
   (`Assets/MyGame/Resources/Editor/Row/`), and `pathToTemplate` is then `"Editor/Row/MoodVariableRow"`.
   Verified with a custom and a built-in Muscariable in a project that has Hyphlow installed as a
   UPM package. If you'd rather not use Resources, override `LoadTemplate()` in the handler and
   return a `VisualTreeAsset` loaded with `AssetDatabase`.
7. **Check it.** Open a Flowchart's variables panel, add a variable of your type, edit the value,
   then undo and confirm the value reverts and the Flowchart shows as modified. Also select a
   second Flowchart and back, since that's what re-binds pooled rows.

**Restyling a built-in row** (rarely worth it): `RowTemplates.Override(contentType, path)`, called
from an `[InitializeOnLoadMethod]`, makes rows for that content type use your UXML without
subclassing the handler. Overrides don't survive a domain reload, and your template won't track
changes Hyphlow makes to its own rows, so it can drift after a Hyphlow update. Prefer building
a handler for your *own* types over overriding built-in ones.

**Upgrading a custom legacy `Variable` subclass** (a MonoBehaviour from the Fungus-era model) to a
Muscariable: create the Muscariable, its VarData, and its row (handler + UXML + USS) as above, then
migrate existing data. Hyphlow's own conversion for built-in types is done by Hyphration migrators
(`Editor/Myceliarium/Hyphration/Migrators`, e.g. `LegacyVariableMigrator`). The migrator
interfaces (`IFlowchartMigrator`, `IVariableSetMigrator`, both deriving `IHyphrationMigrator`)
are public, so a game project can implement one in its own Editor assembly. Give it a
parameterless constructor and Hyphration finds it automatically and runs it in `Priority` order
(lower first). Record what it did by adding `HyphrationMigration`s to the `HyphrationLogEntry`
it's handed. `CountMigratable` says how many items are left to convert, and `Migrate` converts
them on the Flowchart or set without saving (the caller saves). Model it on
`LegacyVariableMigrator`, replacing each legacy variable with the new Muscariable and keeping its
key, id, scope and value. Don't hand-edit scene YAML for this.

## Serialization safety (the part that bites later)

- **Never rename, move or change the namespace of a `[Serializable]` Hyphlow type without
  `[MovedFrom]`** (`UnityEngine.Scripting.APIUpdating`):
  ```csharp
  [MovedFrom(true, sourceNamespace: "OldNs", sourceAssembly: "OldAsmdef", sourceClassName: "OldName")]
  ```
  `[SerializeReference]` stores the full type name, so without this every existing instance
  loads as null. The same applies to **moving the type to a different assembly/asmdef**.
- **Rename fields with `[FormerlySerializedAs("oldName")]`**, but note it only works for
  Unity's serializer. JSON-based copy/paste ignores it, and **two fields claiming the same former
  name load nothing**.
- **Serialized enums are stored by number.** Only append new values to the end, and never
  reorder or insert. (`AnimatorProperty.Property` documents this in its own source.)
- **Don't delete a shipped type** that users may have in scenes. Mark it `[Obsolete]`, give
  `[CommandInfo]` a negative `priority` (or `visibleToUser: false`) to hide it from menus, and
  keep it loading.
- **Don't remove or change the meaning of serialized fields** on a shipped type; add new ones
  with defaults that preserve old behaviour.

## Testing what you wrote

Build a throwaway Flowchart through the `hyphlow-build-flowchart` Skill, with a Block that
uses your command (`block.Add(new HealPlayer())`) or handler
(`block.EventHandler = new PlayerDied()`), then:

1. **It appears.** Open the Flowchart Window's add-command / event menu and find your entry
   under its category. Absent means a missing `[Serializable]`/info attribute or assembly problem.
2. **It runs to the end.** Add a `Wait`, or a Log, *after* your command and confirm it still
   executes. If not, your command isn't calling `Continue()` on some path.
3. **It survives a reload.** Save, reopen the scene, and check the fields are still set.
4. **It stops cleanly.** For async commands, `StopBlock` while it's mid-run and confirm nothing
   fires afterwards.
5. **It copies.** Copy-paste the command in the window. If its state doesn't come along, check
   for `NonStandardPaste` (override it to return true when you hold state the standard copier
   can't handle).

## Known gaps

Drafted from reading the source (`Hyphommand.cs`, `Hyphandler.cs`, `Wait.cs`, `SetVariable.cs`,
`KeyPressed.cs`, the Muscariable and VarData sources). **Not compiled or run end to end.**
Unverified: that the template compiles; the exact abstract members a `VariableData<T>` subclass
must supply; how physics/mouse notifier components are wired (the Skill only points at
`PhysicsHyphandler`); and `NumericMuscariable<T>`'s requirements. Customizing Hyphommand
inspector UI isn't covered, since that part of Hyphlow is still in progress.

Also unverified for the Variables-panel section: that the template and handler compile and
render (the UXML's `project://` style paths especially). The Resources placement and the
informational status of `menuName`/`typeDisplayName` are confirmed by the maintainer. The
legacy-variable upgrade advice is a pointer, not a tested procedure.
