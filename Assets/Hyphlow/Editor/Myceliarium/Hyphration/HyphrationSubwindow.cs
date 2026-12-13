using AtMycelia.Hyphlow.EditorExt;
using AtMycelia.Myceliarium;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UitkLabel = UnityEngine.UIElements.Label;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
    /// <summary>
    /// The Hyphration page. It has two views: an overview (what's in the project, the
    /// Migrate button and the log of past migrations) and the picker that Migrate opens,
    /// where the user chooses which scenes and Variable Sets to migrate.
    /// </summary>
    public sealed class HyphrationSubwindow : ControlPanelSubwindow
    {
        #region Configurables
        public override string PathToUxml => "Editor/Uxml/Myceliarium/HyphrationSubwindow";

        private const string TargetItemPath = "Editor/Uxml/Myceliarium/HyphrationTargetItem";
        private const string LogItemPath = "Editor/Uxml/Myceliarium/HyphrationLogItem";
        private const string MigrationItemPath = "Editor/Uxml/Myceliarium/HyphrationMigrationItem";
        private const float ListItemHeight = 48f;
        private const float MigrationItemHeight = 38f;
        #endregion

        #region Visual elements
        protected override void RegisterVisualElements()
        {
            _playModeBanner = Root.Q("PlayModeBanner");
            _overviewView = Root.Q("OverviewView");
            _selectionView = Root.Q("SelectionView");

            _scenesCountLabel = Root.Q<UitkLabel>("ScenesCountLabel");
            _setsCountLabel = Root.Q<UitkLabel>("SetsCountLabel");
            _needingMigrationLabel = Root.Q<UitkLabel>("NeedingMigrationLabel");
            _rescanButton = Root.Q<Button>("RescanButton");
            _openPickerButton = Root.Q<Button>("MigrateButton");

            _actionCard = Root.Q("ActionCard");
            _progressCard = Root.Q("ProgressCard");
            _progressLabel = Root.Q<UitkLabel>("ProgressLabel");
            _progressBar = Root.Q<ProgressBar>("ProgressBar");
            _cancelMigrationButton = Root.Q<Button>("CancelMigrationButton");

            _logSummaryLabel = Root.Q<UitkLabel>("LogSummaryLabel");
            _logEmptyLabel = Root.Q<UitkLabel>("LogEmptyLabel");
            _clearLogButton = Root.Q<Button>("ClearLogButton");
            _logList = Root.Q<ListView>("LogListView");
            _detailsTitleLabel = Root.Q<UitkLabel>("DetailsTitleLabel");
            _detailsEmptyLabel = Root.Q<UitkLabel>("DetailsEmptyLabel");
            _detailsList = Root.Q<ListView>("DetailsListView");

            _scenesList = Root.Q<ListView>("ScenesListView");
            _prefabsList = Root.Q<ListView>("PrefabsListView");
            _setsList = Root.Q<ListView>("SetsListView");
            _scenesEmptyLabel = Root.Q<UitkLabel>("ScenesEmptyLabel");
            _prefabsEmptyLabel = Root.Q<UitkLabel>("PrefabsEmptyLabel");
            _setsEmptyLabel = Root.Q<UitkLabel>("SetsEmptyLabel");
            _scenesAllButton = Root.Q<Button>("ScenesAllButton");
            _scenesNoneButton = Root.Q<Button>("ScenesNoneButton");
            _prefabsAllButton = Root.Q<Button>("PrefabsAllButton");
            _prefabsNoneButton = Root.Q<Button>("PrefabsNoneButton");
            _setsAllButton = Root.Q<Button>("SetsAllButton");
            _setsNoneButton = Root.Q<Button>("SetsNoneButton");
            _selectionSummaryLabel = Root.Q<UitkLabel>("SelectionSummaryLabel");
            _backButton = Root.Q<Button>("BackButton");
            _runButton = Root.Q<Button>("RunButton");

            _targetItemTemplate = Resources.Load<VisualTreeAsset>(TargetItemPath);
            _logItemTemplate = Resources.Load<VisualTreeAsset>(LogItemPath);
            _migrationItemTemplate = Resources.Load<VisualTreeAsset>(MigrationItemPath);
            if (_targetItemTemplate == null || _logItemTemplate == null ||
                _migrationItemTemplate == null)
            {
                Debug.LogError("Hyphration couldn't load its list item templates " +
                    $"('{TargetItemPath}', '{LogItemPath}' and '{MigrationItemPath}').");
            }
        }

        private VisualElement _playModeBanner;
        private VisualElement _overviewView;
        private VisualElement _selectionView;

        private UitkLabel _scenesCountLabel;
        private UitkLabel _setsCountLabel;
        private UitkLabel _needingMigrationLabel;
        private Button _rescanButton;
        private Button _openPickerButton;

        private VisualElement _actionCard;
        private VisualElement _progressCard;
        private UitkLabel _progressLabel;
        private ProgressBar _progressBar;
        private Button _cancelMigrationButton;

        private UitkLabel _logSummaryLabel;
        private UitkLabel _logEmptyLabel;
        private Button _clearLogButton;
        private ListView _logList;
        private UitkLabel _detailsTitleLabel;
        private UitkLabel _detailsEmptyLabel;
        private ListView _detailsList;

        private ListView _scenesList;
        private ListView _prefabsList;
        private ListView _setsList;
        private UitkLabel _scenesEmptyLabel;
        private UitkLabel _prefabsEmptyLabel;
        private UitkLabel _setsEmptyLabel;
        private Button _scenesAllButton;
        private Button _scenesNoneButton;
        private Button _prefabsAllButton;
        private Button _prefabsNoneButton;
        private Button _setsAllButton;
        private Button _setsNoneButton;
        private UitkLabel _selectionSummaryLabel;
        private Button _backButton;
        private Button _runButton;

        private VisualTreeAsset _targetItemTemplate;
        private VisualTreeAsset _logItemTemplate;
        private VisualTreeAsset _migrationItemTemplate;

        protected override void ConfigureVisualElements()
        {
            ConfigureList(_scenesList, MakeTargetItem,
                (element, index) => BindTargetItem(element, _shownScenes, index));
            _scenesList.itemsSource = _shownScenes;

            ConfigureList(_prefabsList, MakeTargetItem,
                (element, index) => BindTargetItem(element, _shownPrefabs, index));
            _prefabsList.itemsSource = _shownPrefabs;

            ConfigureList(_setsList, MakeTargetItem,
                (element, index) => BindTargetItem(element, _shownSets, index));
            _setsList.itemsSource = _shownSets;

            ConfigureList(_logList, MakeLogItem, BindLogItem);
            _logList.itemsSource = _shownLog;
            _logList.selectionType = SelectionType.Single; // Picks what the details pane shows

            ConfigureList(_detailsList, MakeMigrationItem, BindMigrationItem);
            _detailsList.fixedItemHeight = MigrationItemHeight;
            _detailsList.itemsSource = _noMigrations;

            ShowOverview();
        }

        private static readonly List<HyphrationMigration> _noMigrations =
            new List<HyphrationMigration>();

        private static void ConfigureList(ListView list, Func<VisualElement> makeItem,
            Action<VisualElement, int> bindItem)
        {
            list.makeItem = makeItem;
            list.bindItem = bindItem;
            list.fixedItemHeight = ListItemHeight;
            list.virtualizationMethod = CollectionVirtualizationMethod.FixedHeight;
            list.selectionType = SelectionType.None;
            list.showAlternatingRowBackgrounds = AlternatingRowBackground.None;
        }
        #endregion

        #region List items
        private VisualElement MakeTargetItem()
        {
            VisualElement root = _targetItemTemplate.CloneTree();
            var row = new TargetRow(root);
            root.userData = row;

            row.SelectToggle.RegisterValueChangedCallback(RaiseSelectionReqOnValidToggle);

            void RaiseSelectionReqOnValidToggle(ChangeEvent<bool> evt)
            {
                if (row.Target != null)
                {
                    SelectionRequested(row.Target, evt.newValue);
                }
            }

            // The whole row is a target, not just the checkbox
            root.RegisterCallback<ClickEvent>(RaiseSelectionReqOnValidRow);

            void RaiseSelectionReqOnValidRow(ClickEvent evt)
            {
                bool clickedToggle = evt.target is VisualElement clicked &&
                    (clicked == row.SelectToggle || row.SelectToggle.Contains(clicked));
                if (clickedToggle || row.Target == null || !row.Target.IsSelectable)
                {
                    return;
                }

                SelectionRequested(row.Target, !row.Target.IsSelected);
            }

            return root;
        }

        private sealed class TargetRow
        {
            public TargetRow(VisualElement root)
            {
                Root = root.Q("ItemRoot") ?? root;
                SelectToggle = root.Q<Toggle>("SelectToggle");
                _nameLabel = root.Q<UitkLabel>("NameLabel");
                _pathLabel = root.Q<UitkLabel>("PathLabel");
                _badge = root.Q<UitkLabel>("Badge");
            }

            public VisualElement Root { get; }
            public Toggle SelectToggle { get; }
            public HyphrationTarget Target { get; private set; }

            private readonly UitkLabel _nameLabel;
            private readonly UitkLabel _pathLabel;
            private readonly UitkLabel _badge;

            public void Bind(HyphrationTarget target)
            {
                Target = target;
                _nameLabel.text = target.DisplayName;
                _pathLabel.text = target.Path;
                _pathLabel.tooltip = target.Path;

                SelectToggle.SetValueWithoutNotify(target.IsSelected);
                SelectToggle.SetEnabled(target.IsSelectable);
                Root.EnableInClassList("hy-item--disabled", !target.IsSelectable);
                Root.EnableInClassList("hy-item--selected", target.IsSelected);

                _badge.text = BadgeText(target);
                _badge.EnableInClassList("hy-badge--ready", target.MigratableCount > 0);
                _badge.EnableInClassList("hy-badge--idle", target.MigratableCount == 0);
                _badge.EnableInClassList("hy-badge--unknown", !target.CountIsKnown);
            }

            private static string BadgeText(HyphrationTarget target)
            {
                if (!target.CountIsKnown)
                {
                    return "Checked when migrated";
                }

                if (target.MigratableCount == 0)
                {
                    return "Nothing to migrate";
                }

                return target.MigratableCount == 1 ?
                    "1 variable" :
                    $"{target.MigratableCount} variables";
            }
        }

        /// <summary>
        /// The user ticked or unticked one target.
        /// </summary>
        internal event Action<HyphrationTarget, bool> SelectionRequested = delegate { };

        private static void BindTargetItem(VisualElement element, List<HyphrationTarget> source,
            int index)
        {
            if (element.userData is not TargetRow row)
            {
                return;
            }

            if (index < 0 || index >= source.Count)
            {
                return;
            }

            HyphrationTarget toBind = source[index];
            row.Bind(toBind);
        }

        private VisualElement MakeLogItem()
        {
            VisualElement root = _logItemTemplate.CloneTree();
            root.userData = new LogRow(root);
            return root;
        }

        private sealed class LogRow
        {
            public LogRow(VisualElement root)
            {
                _root = root.Q("LogItemRoot") ?? root;
                RegisterVisualElements();
            }

            private readonly VisualElement _root;

            private void RegisterVisualElements()
            {
                _nameLabel = _root.Q<UitkLabel>("NameLabel");
                _detailLabel = _root.Q<UitkLabel>("DetailLabel");
                _countLabel = _root.Q<UitkLabel>("CountLabel");
            }

            private UitkLabel _nameLabel;
            private UitkLabel _detailLabel;
            private UitkLabel _countLabel;

            public void Bind(HyphrationLogEntry entry)
            {
                _currentEntry = entry;
                _nameLabel.text = entry.DisplayName;
                _kind = ObjectNames.NicifyVariableName(_currentEntry.Kind.ToString());
                UpdateRootClass();
                UpdateDetailLabel();
                UpdateCountLabel();
            }

            private HyphrationLogEntry _currentEntry;
            private string _kind;

            private void UpdateRootClass()
            {
                _root.EnableInClassList(ItemFailStyling, !_currentEntry.Succeeded);

                bool isItemDone = _currentEntry.Succeeded && _currentEntry.MigratedCount > 0;
                _root.EnableInClassList(ItemDoneStyling, isItemDone);

                bool cannotOpOnItem = _currentEntry.Succeeded && _currentEntry.MigratedCount == 0;
                _root.EnableInClassList(ItemNoOpStyling, cannotOpOnItem);
            }

            private const string ItemFailStyling = "hy-log-item--failed";
            private const string ItemDoneStyling = "hy-log-item--done";
            private const string ItemNoOpStyling = "hy-log-item--noop";

            private void UpdateDetailLabel()
            {
                _detailLabel.text = _currentEntry.Succeeded ?
                    $"{_kind}  •  {_currentEntry.Time:g}" :
                    $"{_kind}  •  {_currentEntry.Time:g}  •  {_currentEntry.FailureMessage}";
                _detailLabel.tooltip = _currentEntry.Path;
            }

            private void UpdateCountLabel()
            {
                bool nothingToMigrate = _currentEntry.MigratedCount == 0 &&
                _currentEntry.SkippedCount == 0;
                // ^Only applies when there's no registered failure
                if (!_currentEntry.Succeeded)
                {
                    _countLabel.text = "Failed";
                }
                else if (nothingToMigrate)
                {
                    _countLabel.text = "Nothing to migrate";
                }
                else
                {
                    string migrated =  $"{_currentEntry.MigratedCount} migrated";
                    _countLabel.text = _currentEntry.SkippedCount == 0 ?
                        migrated :
                        $"{migrated}, {_currentEntry.SkippedCount} skipped";
                }
            }
        }

        private void BindLogItem(VisualElement element, int index)
        {
            LogRow row = element.userData as LogRow;
            bool isValid = row != null && index >= 0 && index < _shownLog.Count;
            if (!isValid)
            {
                return;
            }

            HyphrationLogEntry toBind = _shownLog[index];
            row.Bind(toBind);
        }

        private VisualElement MakeMigrationItem()
        {
            VisualElement root = _migrationItemTemplate.CloneTree();
            root.userData = new MigrationRow(root);
            return root;
        }

        private sealed class MigrationRow
        {
            public MigrationRow(VisualElement root)
            {
                _keyLabel = root.Q<UitkLabel>("KeyLabel");
                _typesLabel = root.Q<UitkLabel>("TypesLabel");
            }

            private readonly UitkLabel _keyLabel;
            private readonly UitkLabel _typesLabel;

            public void Bind(HyphrationMigration migration)
            {
                string key = string.IsNullOrEmpty(migration.Kind) ?
                    migration.Key :
                    $"{migration.Kind} '{migration.Key}'";

                _keyLabel.text = string.IsNullOrEmpty(migration.Source) ?
                    key :
                    $"{key}  •  Flowchart '{migration.Source}'";

                _typesLabel.text = migration.WasSkipped ?
                    $"{migration.FromType}  •  Left alone: {migration.SkipReason}" :
                    $"{migration.FromType}  →  {migration.ToType}";
                _typesLabel.tooltip = _typesLabel.text;
            }
        }

        private void BindMigrationItem(VisualElement element, int index)
        {
            var shown = _detailsList.itemsSource as List<HyphrationMigration>;
            if (element.userData is not MigrationRow row || shown == null ||
                index < 0 || index >= shown.Count)
            {
                return;
            }

            row.Bind(shown[index]);
        }
        #endregion

        public void ShowOverview()
        {
            _overviewView.style.display = DisplayStyle.Flex;
            _selectionView.style.display = DisplayStyle.None;
        }

        #region Subscriptions
        protected override void SetSubs(bool wantsSubsActive)
        {
            base.SetSubs(wantsSubsActive);

            if (wantsSubsActive)
            {
                _rescanButton.clicked += RaiseRescanRequested;
                _openPickerButton.clicked += ShowSelection;
                _backButton.clicked += ShowOverview;
                _runButton.clicked += RaiseMigrateRequested;
                _clearLogButton.clicked += ClearLog;
                _cancelMigrationButton.clicked += RaiseCancelRequested;
                _scenesAllButton.clicked += SelectAllScenes;
                _scenesNoneButton.clicked += SelectNoScenes;
                _prefabsAllButton.clicked += SelectAllPrefabs;
                _prefabsNoneButton.clicked += SelectNoPrefabs;
                _setsAllButton.clicked += SelectAllSets;
                _setsNoneButton.clicked += SelectNoSets;
                _logList.selectionChanged += OnLogSelectionChanged;
                EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            }
            else
            {
                _rescanButton.clicked -= RaiseRescanRequested;
                _openPickerButton.clicked -= ShowSelection;
                _backButton.clicked -= ShowOverview;
                _runButton.clicked -= RaiseMigrateRequested;
                _clearLogButton.clicked -= ClearLog;
                _cancelMigrationButton.clicked -= RaiseCancelRequested;
                _scenesAllButton.clicked -= SelectAllScenes;
                _scenesNoneButton.clicked -= SelectNoScenes;
                _prefabsAllButton.clicked -= SelectAllPrefabs;
                _prefabsNoneButton.clicked -= SelectNoPrefabs;
                _setsAllButton.clicked -= SelectAllSets;
                _setsNoneButton.clicked -= SelectNoSets;
                _logList.selectionChanged -= OnLogSelectionChanged;
                EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            }
        }

        private void RaiseRescanRequested()
        {
            RescanRequested();
        }

        internal event Action RescanRequested = delegate { };

        private void ShowSelection()
        {
            _overviewView.style.display = DisplayStyle.None;
            _selectionView.style.display = DisplayStyle.Flex;
        }

        private void RaiseMigrateRequested()
        {
            MigrateRequested();
        }

        internal event Action MigrateRequested = delegate { };

        private void ClearLog()
        {
            ClearLogRequested();
        }

        internal event Action ClearLogRequested = delegate { };

        private void RaiseCancelRequested()
        {
            CancelRequested();
        }

        internal event Action CancelRequested = delegate { };

        private void SelectAllScenes()
        {
            KindSelectionRequested(HyphrationTargetKind.Scene, true);
        }

        /// <summary>
        /// The All or None button above one of the lists.
        /// </summary>
        internal event Action<HyphrationTargetKind, bool> KindSelectionRequested = delegate { };

        private void SelectNoScenes()
        {
            KindSelectionRequested(HyphrationTargetKind.Scene, false);
        }

        private void SelectAllPrefabs()
        {
            KindSelectionRequested(HyphrationTargetKind.Prefab, true);
        }

        private void SelectNoPrefabs()
        {
            KindSelectionRequested(HyphrationTargetKind.Prefab, false);
        }

        private void SelectAllSets()
        {
            KindSelectionRequested(HyphrationTargetKind.VariableSet, true);
        }

        private void SelectNoSets()
        {
            KindSelectionRequested(HyphrationTargetKind.VariableSet, false);
        }

        private void OnLogSelectionChanged(IEnumerable<object> selected)
        {
            _selectedLogEntry = null;
            foreach (object item in selected)
            {
                _selectedLogEntry = item as HyphrationLogEntry;
                break;
            }

            UpdateDetails();
        }

        private HyphrationLogEntry _selectedLogEntry;

        private void UpdateDetails()
        {
            HyphrationLogEntry entry = _selectedLogEntry;
            string emptyMessage = null;

            if (entry == null)
            {
                emptyMessage = "Select a log entry to see what it migrated.";
            }
            else if (!entry.Succeeded)
            {
                emptyMessage = $"This migration failed: {entry.FailureMessage}";
            }
            else if (entry.Migrations.Count == 0)
            {
                emptyMessage = "Nothing in this one needed migrating.";
            }

            _detailsTitleLabel.text = entry == null || entry.Migrations.Count == 0 ?
                "Migrated items" :
                $"Migrated items ({entry.MigratedCount})" +
                (entry.SkippedCount > 0 ? $", skipped ({entry.SkippedCount})" : string.Empty);
            _detailsEmptyLabel.text = emptyMessage ?? string.Empty;
            SetShown(_detailsEmptyLabel, emptyMessage != null);

            _detailsList.itemsSource = emptyMessage == null ?
                entry.Migrations :
                _noMigrations;
            _detailsList.RefreshItems();
        }

        private static void SetShown(VisualElement element, bool shown)
        {
            element.style.display = shown ? 
            DisplayStyle.Flex : 
            DisplayStyle.None;
        }

        private void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            Refresh();
        }
        #endregion

        #region Refreshing
        public override void Refresh()
        {
            _isPlaying = EditorApplication.isPlayingOrWillChangePlaymode;

            UpdatePlayModeBanner();
            CopyState();
            UpdateSelectionCounts();
            UpdateLabelText();
            UpdateLabelVisibility();
            
            _runButton.text = _lastTotalSelectionCount == 0 ? 
            "Migrate" : 
            $"Migrate ({_lastTotalSelectionCount})";

            UpdateButtonEnablement();

            _logSummaryLabel.text = LogSummary();

            RefreshLists();
            SyncLogSelection();
        }

        private bool _isPlaying;

        private void UpdatePlayModeBanner()
        {
            _playModeBanner.style.display = _isPlaying ? 
            DisplayStyle.Flex : 
            DisplayStyle.None;
        }

        private void UpdateSelectionCounts()
        {
            _sceneSelectionCount = HyphrationTarget.CountSelected(_shownScenes);
            _prefabSelectionCount = HyphrationTarget.CountSelected(_shownPrefabs);
            _setSelectionCount = HyphrationTarget.CountSelected(_shownSets);
            _lastTotalSelectionCount = _sceneSelectionCount + 
            _prefabSelectionCount + _setSelectionCount;
        }

        private void UpdateLabelText()
        {
            _scenesCountLabel.text = _shownScenes.Count.ToString();
            _setsCountLabel.text = _shownSets.Count.ToString();
            _needingMigrationLabel.text = HyphrationTarget.CountSelectable(_shownSets).ToString();

            _selectionSummaryLabel.text = _lastTotalSelectionCount == 0 ?
                "Nothing selected" :
                $"{_sceneSelectionCount} scene(s), {_prefabSelectionCount} " +
                $"prefab(s) and {_setSelectionCount} Variable Set(s) selected";

        }

        private int _sceneSelectionCount, _prefabSelectionCount, 
        _setSelectionCount, _lastTotalSelectionCount;

        private void UpdateLabelVisibility()
        {
            SetShown(_scenesEmptyLabel, _shownScenes.Count == 0);
            SetShown(_prefabsEmptyLabel, _shownPrefabs.Count == 0);
            SetShown(_setsEmptyLabel, _shownSets.Count == 0);
            SetShown(_logEmptyLabel, _shownLog.Count == 0);
        }

        private void UpdateButtonEnablement()
        {
            bool canStart = !_isPlaying && !_isMigrating;
            _runButton.SetEnabled(_lastTotalSelectionCount > 0 && canStart);
            _openPickerButton.SetEnabled(canStart);
            _rescanButton.SetEnabled(!_isMigrating);
            _clearLogButton.SetEnabled(_shownLog.Count > 0 && !_isMigrating);
        }

        private bool _isMigrating;

        private void RefreshLists()
        {
            _scenesList.RefreshItems();
            _prefabsList.RefreshItems();
            _setsList.RefreshItems();
            _logList.RefreshItems();
        }

        private void CopyState()
        {
            CopyInto(_shownScenes, _context.Scenes);
            CopyInto(_shownPrefabs, _context.Prefabs);
            CopyInto(_shownSets, _context.VariableSets);
            CopyInto(_shownLog, _context.Log);
        }

        private static void CopyInto<T>(List<T> shown, IReadOnlyList<T> source)
        {
            shown.Clear();
            for (int i = 0; i < source.Count; i++)
            {
                shown.Add(source[i]);
            }
        }

        private string LogSummary()
        {
            int total = 0;
            for (int i = 0; i < _shownLog.Count; i++)
            {
                total += _shownLog[i].MigratedCount;
            }

            return _shownLog.Count == 0 ?
                string.Empty :
                $"{total} thing(s) migrated across {_shownLog.Count} target(s)";
        }

        // New entries go in at the top, which shifts the list's selection (kept by index)
        // onto a different entry than the one the details pane is showing
        private void SyncLogSelection()
        {
            int index = _selectedLogEntry == null ? -1 : _shownLog.IndexOf(_selectedLogEntry);
            if (index < 0)
            {
                _selectedLogEntry = null;
                _logList.SetSelectionWithoutNotify(Array.Empty<int>());
            }
            else
            {
                _logList.SetSelectionWithoutNotify(new[] { index });
            }

            UpdateDetails();
        }
        #endregion

        // Toggles inside the lists aren't edits that the entry's undo history should hear about
        protected override IEnumerable<IFieldEditTracker> CreateEditTrackers()
        {
            yield break;
        }

        /// <summary>
        /// The context is read on each refresh, so whoever fills it can change what's in
        /// it and call <see cref="Refresh"/> rather than this again.
        /// </summary>
        internal void UseState(HyphrationSubwindowContext context)
        {
            _context = context ?? new HyphrationSubwindowContext();
            Refresh();
        }

        private HyphrationSubwindowContext _context = new HyphrationSubwindowContext();

        // What the list views show, copied from the context on each refresh
        private readonly List<HyphrationTarget> _shownScenes = new List<HyphrationTarget>();
        private readonly List<HyphrationTarget> _shownPrefabs = new List<HyphrationTarget>();
        private readonly List<HyphrationTarget> _shownSets = new List<HyphrationTarget>();
        private readonly List<HyphrationLogEntry> _shownLog = new List<HyphrationLogEntry>();

        public override void Show()
        {
            base.Show();
            Refresh();
        }

        /// <summary>
        /// Shows how far a running migration has got, in place of the card that starts one.
        /// </summary>
        internal void ShowProgress(int doneCount, int targetCount, string nextName)
        {
            _isMigrating = true;
            _actionCard.style.display = DisplayStyle.None;
            _progressCard.style.display = DisplayStyle.Flex;

            int shownNumber = Math.Min(doneCount + 1, targetCount);
            _progressLabel.text = $"Migrating {shownNumber} of {targetCount}: {nextName}";
            _progressBar.highValue = Math.Max(targetCount, 1);
            _progressBar.value = doneCount;
            _progressBar.title = $"{doneCount} / {targetCount}";
            Refresh();
        }

        internal void HideProgress()
        {
            _isMigrating = false;
            _progressCard.style.display = DisplayStyle.None;
            _actionCard.style.display = DisplayStyle.Flex;
            Refresh();
        }

        /// <summary>
        /// Selects the newest log entry, so that its items are what the details show.
        /// </summary>
        public void ShowLatestLogEntry()
        {
            if (_shownLog.Count > 0)
            {
                _logList.SetSelection(0);
            }
        }

        public override void Dispose()
        {
            SetSubs(false);
            base.Dispose();
        }
    }
}
