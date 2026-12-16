using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UitkLabel = UnityEngine.UIElements.Label;
using HandlerEntry = AtMycelia.Hyphlow.EditorExt.EventSelectorPopupWindowContent.HandlerEntry;

namespace AtMycelia.Hyphlow.EditorExt
{
    /// <summary>
    /// The BlockWindow's searchable dropdown for picking what starts a Block: a Hyphandler, a
    /// legacy EventHandler, or nothing. Arrow keys move, Enter picks, Escape closes.
    /// </summary>
    public class EventHandlerDropdown : PopupWindowContent
    {
        /// <summary>
        /// A line of the list: a category heading, or something that can be picked.
        /// </summary>
        internal class Row
        {
            public string Text;
            public string Tooltip;
            // Null for headings, and for the "None" choice
            public Type Type;
            public bool IsHeading;
        }

        private const string _uxmlPath = "Editor/Uxml/BlockWindow/EventHandlerDropdown";
        private const float _minWidth = 260f;
        private const float _height = 320f;
        internal const string NoneText = "<None>";

        private readonly Type _current;
        private readonly float _width;
        private readonly Action<Type> _onPicked;

        private readonly List<Row> _rows = new List<Row>();
        private TextField _searchField;
        private ListView _list;

        public EventHandlerDropdown(Type current, float width, Action<Type> onPicked)
        {
            _current = current;
            _width = Mathf.Max(width, _minWidth);
            _onPicked = onPicked;
        }

        public override Vector2 GetWindowSize()
        {
            return new Vector2(_width, _height);
        }

        // Everything is UI Toolkit, but the base class insists on this
        public override void OnGUI(Rect rect)
        {
        }

        public override void OnOpen()
        {
            VisualElement root = editorWindow.rootVisualElement;
            VisualTreeAsset layout = Resources.Load<VisualTreeAsset>(_uxmlPath);
            if (layout == null)
            {
                root.Add(new UitkLabel($"No UXML found at Resources/{_uxmlPath}."));
                return;
            }

            layout.CloneTree(root);
            _searchField = root.Q<TextField>("SearchField");
            _list = root.Q<ListView>("HandlerList");

            _list.itemsSource = _rows;
            _list.makeItem = MakeRow;
            _list.bindItem = BindRow;

            _searchField.RegisterValueChangedCallback(evt => ShowMatches(evt.newValue));
            // Trickling down, so the search field doesn't swallow the keys
            root.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);

            ShowMatches("");
            _searchField.schedule.Execute(() => _searchField.Q("unity-text-input").Focus());
        }

        private void ShowMatches(string search)
        {
            _rows.Clear();
            _rows.AddRange(BuildRows(EventSelectorPopupWindowContent.Entries, search));
            _list.Rebuild();

            bool searching = !string.IsNullOrWhiteSpace(search);
            int toSelect = searching ?
                _rows.FindIndex(row => !row.IsHeading) :
                _rows.FindIndex(row => !row.IsHeading && row.Type == _current);
            Select(toSelect);
        }

        /// <summary>
        /// The lines to show for a search: "None" (only when not searching), then the handlers
        /// whose name or category contains it, under a heading for each category.
        /// </summary>
        internal static List<Row> BuildRows(IReadOnlyList<HandlerEntry> entries, string search)
        {
            var rows = new List<Row>();
            string wanted = search?.Trim() ?? "";
            if (wanted.Length == 0)
            {
                rows.Add(new Row { Text = NoneText, Tooltip = "Nothing starts the Block by itself" });
            }

            // Entries come sorted by their own order, which can split a category up
            var categories = new List<string> { "" };
            var byCategory = new Dictionary<string, List<HandlerEntry>>();
            foreach (HandlerEntry entry in entries)
            {
                if (!Matches(entry, wanted))
                {
                    continue;
                }

                if (!byCategory.TryGetValue(entry.Category, out List<HandlerEntry> inCategory))
                {
                    inCategory = new List<HandlerEntry>();
                    byCategory.Add(entry.Category, inCategory);
                    if (entry.Category.Length > 0)
                    {
                        categories.Add(entry.Category);
                    }
                }

                inCategory.Add(entry);
            }

            foreach (string category in categories)
            {
                if (!byCategory.TryGetValue(category, out List<HandlerEntry> inCategory))
                {
                    continue;
                }

                if (category.Length > 0)
                {
                    rows.Add(new Row { Text = category, IsHeading = true });
                }

                foreach (HandlerEntry entry in inCategory)
                {
                    rows.Add(new Row
                    {
                        Text = entry.IsObsolete ? $"{entry.Name} (deprecated)" : entry.Name,
                        Tooltip = entry.HelpText,
                        Type = entry.Type
                    });
                }
            }

            return rows;
        }

        private static bool Matches(HandlerEntry entry, string wanted)
        {
            return entry.MenuPath.IndexOf(wanted, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private VisualElement MakeRow()
        {
            var label = new UitkLabel();
            label.AddToClassList("handler-dropdown__row");
            label.RegisterCallback<ClickEvent>(_ => Pick(label.userData as Row));
            return label;
        }

        private void BindRow(VisualElement element, int index)
        {
            Row row = _rows[index];
            var label = (UitkLabel)element;
            label.userData = row;
            label.text = row.Text;
            label.tooltip = row.Tooltip;
            label.EnableInClassList("handler-dropdown__row--heading", row.IsHeading);
            label.EnableInClassList("handler-dropdown__row--current",
                !row.IsHeading && row.Type == _current);
        }

        private void Pick(Row row)
        {
            if (row == null || row.IsHeading)
            {
                return;
            }

            editorWindow.Close();
            _onPicked?.Invoke(row.Type);
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            switch (evt.keyCode)
            {
                case KeyCode.DownArrow:
                    MoveSelection(1);
                    break;
                case KeyCode.UpArrow:
                    MoveSelection(-1);
                    break;
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    int selected = _list.selectedIndex;
                    Pick(selected >= 0 && selected < _rows.Count ? _rows[selected] : null);
                    break;
                case KeyCode.Escape:
                    editorWindow.Close();
                    break;
                default:
                    return;
            }

            evt.StopPropagation();
        }

        private void MoveSelection(int step)
        {
            for (int i = _list.selectedIndex + step; i >= 0 && i < _rows.Count; i += step)
            {
                if (!_rows[i].IsHeading)
                {
                    Select(i);
                    return;
                }
            }
        }

        private void Select(int index)
        {
            if (index < 0)
            {
                _list.ClearSelection();
                return;
            }

            _list.SetSelection(index);
            _list.ScrollToItem(index);
        }
    }
}
