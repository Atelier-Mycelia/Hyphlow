using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace AtMycelia.Hyphlow.EditorExt
{
    /// <summary>
    /// The Commands copied in the BlockWindow, legacy and Hyphommands alike. What's held are
    /// copies, so editing or deleting the originals doesn't change what gets pasted. Being a
    /// ScriptableSingleton, it lasts through domain reloads.
    /// </summary>
    internal sealed class BlockWindowClipboard : ScriptableSingleton<BlockWindowClipboard>
    {
        // Only one of the two is set
        [Serializable]
        private class Entry
        {
            public Command legacy;
            [SerializeReference] public Hyphommand hyphommand;

            public ICommand Command => hyphommand != null ?
                hyphommand :
                legacy;
        }

        [SerializeField] private List<Entry> _entries = new List<Entry>();

        // Legacy Commands are components, so their copies need a GameObject to sit on
        [SerializeField] private GameObject _legacyHolder;

        public bool HasCommands => _entries.Count > 0;

        public void Copy(IReadOnlyList<ICommand> commands)
        {
            Clear();
            for (int i = 0; i < commands.Count; i++)
            {
                if (commands[i] is Hyphommand hyphommand)
                {
                    _entries.Add(new Entry { hyphommand = DeepCopy(hyphommand) });
                }
                else if (commands[i] is Command legacy)
                {
                    var copy = (Command)LegacyHolder().AddComponent(legacy.GetType());
                    EditorUtility.CopySerialized(legacy, copy);
                    _entries.Add(new Entry { legacy = copy });
                }
            }
        }

        private GameObject LegacyHolder()
        {
            if (_legacyHolder == null)
            {
                _legacyHolder = EditorUtility.CreateGameObjectWithHideFlags(
                    "BlockWindowClipboard", HideFlags.HideAndDontSave);
            }

            return _legacyHolder;
        }

        public void Clear()
        {
            _entries.Clear();
            if (_legacyHolder != null)
            {
                DestroyImmediate(_legacyHolder);
            }
        }

        public IReadOnlyList<ICommand> Commands
        {
            get
            {
                var result = new List<ICommand>();
                foreach (Entry entry in _entries)
                {
                    if (!UnityNull.IsNullOrDestroyed(entry.Command))
                    {
                        result.Add(entry.Command);
                    }
                }

                return result;
            }
        }

        /// <summary>
        /// A new Command with the source's settings, ready to be inserted into a Block. Legacy
        /// ones are added to the host, recorded for Undo.
        /// </summary>
        public static ICommand Clone(ICommand source, GameObject host)
        {
            if (source is Hyphommand hyphommand)
            {
                Hyphommand clone = DeepCopy(hyphommand);
                // So the Block gives it an id of its own
                clone.ItemId = Block.InvalidId;
                return clone;
            }

            var legacy = (Command)source;
            var added = (Command)Undo.AddComponent(host, legacy.GetType());
            // The copy would otherwise take on the flags of the clipboard's hidden object
            HideFlags flags = added.hideFlags;
            EditorUtility.CopySerialized(legacy, added);
            added.hideFlags = flags;
            added.ItemId = Block.InvalidId;
            return added;
        }

        // Unity's own cloning, since JSON drops object references nested in [SerializeReference] data
        private static Hyphommand DeepCopy(Hyphommand toCopy)
        {
            var holder = CreateInstance<HyphommandHolder>();
            holder.hyphommand = toCopy;
            HyphommandHolder clonedHolder = Instantiate(holder);
            Hyphommand result = clonedHolder.hyphommand;
            DestroyImmediate(holder);
            DestroyImmediate(clonedHolder);
            return result;
        }

        private class HyphommandHolder : ScriptableObject
        {
            [SerializeReference] public Hyphommand hyphommand;
        }
    }
}
