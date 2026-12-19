using System;
using System.Collections.Generic;

namespace AtMycelia.Hyphlow.RuntimeTesting
{
    // Runtime (non-Editor) test support commands.
    // IMPORTANT: This file must NOT be inside an Editor folder. That way, these
    // MonoBehaviours can be attached via AddComponent in EditMode tests.

    // Command WITH CommandInfo and a reorderable array.
    [CommandInfo("Test", "Dummy Array Cmd", "Dummy command with reorderable list", VisibleToUser = false)]
    public class DummyArrayCommand : Command
    {
        public List<string> names = new List<string> { "A", "B" };
        public int someValue = 10;

        public override bool IsReorderableArray(string propertyName) =>
            propertyName == nameof(names);
    }

    // Command WITHOUT CommandInfo (tests early-return path in CommandEditor).
    public class NoInfoCommand : Command
    {
        public int value = 1;
    }

    /// <summary>
    /// Plain C# Command that records the order commands ran in and continues right away, for
    /// testing how Blocks host and execute Hyphommands.
    /// </summary>
    [Serializable]
    [CommandInfo("Test", "Recording", "Notes that it ran, then continues", VisibleToUser = false)]
    public class RecordingHyphommand : Hyphommand
    {
        public string label = "";

        public override void OnEnter()
        {
            base.OnEnter();
            RecordingCommand.Log.Add(label);
            Continue();
        }

        public override string GetSummary()
        {
            return label;
        }
    }

    /// <summary>
    /// The MonoBehaviour counterpart of <see cref="RecordingHyphommand"/>, writing to the same log.
    /// </summary>
    [CommandInfo("Test", "Recording Legacy", "Notes that it ran, then continues", VisibleToUser = false)]
    public class RecordingCommand : Command
    {
        public string label = "";

        public static readonly List<string> Log = new List<string>();

        public override void OnEnter()
        {
            base.OnEnter();
            Log.Add(label);
            Continue();
        }

        public override string GetSummary()
        {
            return label;
        }
    }

    /// <summary>
    /// Stands in for a user's own subclass of a legacy If.
    /// </summary>
    [CommandInfo("Test", "Custom Legacy If", "A subclass of the old If", VisibleToUser = false)]
    public class CustomLegacyIf : Legacy.If
    {
    }

    /// <summary>
    /// Stands in for a user's own subclass of a legacy Command that passes the torch.
    /// </summary>
    [CommandInfo("Test", "Custom Legacy Abs", "A subclass of the old Abs", VisibleToUser = false)]
    public class CustomLegacyAbs : Legacy.Abs
    {
    }

    /// <summary>
    /// Stands in for a user's own subclass of a legacy event handler.
    /// </summary>
    public class CustomLegacyGameStarted : Legacy.GameStarted
    {
    }

    /// <summary>
    /// A command that still points straight at a legacy Variable component, as old commands
    /// without an upgrade path do.
    /// </summary>
    [CommandInfo("Test", "Legacy Direct Float User", "Holds a legacy variable directly", VisibleToUser = false)]
    public class LegacyDirectFloatUser : Command
    {
        [UnityEngine.SerializeField] protected FloatVariable output;
    }

    /// <summary>
    /// A conditional that answers with a set value, for testing If/Else/loop structure without variables.
    /// </summary>
    [Serializable]
    [CommandInfo("Test", "Scripted If", "Answers with a set value", VisibleToUser = false)]
    public class ScriptedIfHyphommand : ConditionHyphommand
    {
        public bool result;

        protected override bool EvaluateCondition()
        {
            return result;
        }
    }

    [Serializable]
    [CommandInfo("Test", "Scripted Else If", "Answers with a set value", VisibleToUser = false)]
    public class ScriptedElseIfHyphommand : ScriptedIfHyphommand
    {
        public override bool IsElseIf => true;

        public override bool CloseBlock()
        {
            return true;
        }
    }

    /// <summary>
    /// Loops the set number of times.
    /// </summary>
    [Serializable]
    [CommandInfo("Test", "Scripted While", "Loops a set number of times", VisibleToUser = false)]
    public class ScriptedWhileHyphommand : ConditionHyphommand
    {
        public int times = 1;
        [NonSerialized] private int _passes;

        public override bool IsLooping => true;

        protected override bool EvaluateCondition()
        {
            return _passes++ < times;
        }
    }
}
