using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Bastion.Core.Grid;
using Bastion.Editor.Battle;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Levels;
using Bastion.Runtime.Levels;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bastion.Editor.Levels
{
    internal sealed class BastionLevelEditorWindow : EditorWindow
    {
        private const string BootstrapPath = "Assets/Bastion/Scenes/Bootstrap.unity";
        private const string UxmlPath =
            "Assets/Bastion/Editor/Levels/BastionLevelEditorWindow.uxml";
        private const string UssPath =
            "Assets/Bastion/Editor/Levels/BastionLevelEditorWindow.uss";
        private const int CellPixel = 42;
        private const int CellMargin = 2;
        private const int CellStep = CellPixel + CellMargin * 2;

        private static readonly Color GroundColor = new Color(0.16f, 0.2f, 0.24f, 1f);
        private static readonly Color HighGroundColor = new Color(0.16f, 0.3f, 0.26f, 1f);
        private static readonly Color BlockedColor = new Color(0.3f, 0.1f, 0.11f, 1f);
        private static readonly Color EntryColor = new Color(0.2f, 0.32f, 0.42f, 1f);
        private static readonly Color GoalColor = new Color(0.38f, 0.2f, 0.12f, 1f);

        // Test and product seams.
        internal static string CreationFolder = LevelDefinitionAssetFactory.DefaultFolder;
        internal static Func<string, string, string, string, int> DirtyPrompt =
            (title, message, ok, alternative) =>
                EditorUtility.DisplayDialogComplex(title, message, ok, alternative, "取消");
        internal static Func<LevelDefinitionAsset, BattleBuildResult> BuildExecutor =
            BattlePrototypeBuilder.RebuildLevel;
        internal static Action<string> SceneOpener =
            path => EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        internal static Action PlayStarter = () => EditorApplication.isPlaying = true;
        internal static Action<string, float> BuildProgressReporter =
            (message, progress) => EditorUtility.DisplayProgressBar(
                "Bastion 关卡编辑器", message, progress);
        internal static Action BuildProgressClearer = EditorUtility.ClearProgressBar;
        internal static Action<Action> DeferredExecutor =
            action => EditorApplication.delayCall += () => action();

        internal static void RestoreProductionServices()
        {
            CreationFolder = LevelDefinitionAssetFactory.DefaultFolder;
            DirtyPrompt = (title, message, ok, alternative) =>
                EditorUtility.DisplayDialogComplex(title, message, ok, alternative, "取消");
            BuildExecutor = BattlePrototypeBuilder.RebuildLevel;
            SceneOpener = path => EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            PlayStarter = () => EditorApplication.isPlaying = true;
            BuildProgressReporter = (message, progress) => EditorUtility.DisplayProgressBar(
                "Bastion 关卡编辑器", message, progress);
            BuildProgressClearer = EditorUtility.ClearProgressBar;
            DeferredExecutor = action => EditorApplication.delayCall += () => action();
        }

        private VisualElement _newLevelSection;
        private TextField _newIdField;
        private TextField _newNameField;
        private TextField _newWidthField;
        private TextField _newHeightField;
        private Label _assetNameLabel;
        private Label _sizeLabel;
        private Label _statusLabel;
        private Label _dirtyLabel;
        private VisualElement _gridCells;
        private VisualElement _waitOverlay;
        private Label _selectionLabel;
        private VisualElement _segmentPanel;
        private TextField _waitTicksField;
        private Label _waitSecondsLabel;
        private Label _emptyIssuesLabel;
        private ListView _issuesList;
        private Button _buildButton;
        private Button _routeModeButton;
        private Button _saveButton;
        private VisualElement _mapModeSection;
        private VisualElement _waveModeSection;
        private Button _mapModeButton;
        private Button _waveModeButton;
        private Label _waveSummaryLabel;
        private ListView _waveList;
        private TextField _waveDelaySecondsField;
        private Label _waveDelayTicksLabel;
        private TextField _waveEnemyCountField;
        private TextField _waveSpawnIntervalSecondsField;
        private Label _waveSpawnIntervalTicksLabel;
        private Button _waveAddButton;
        private Button _waveDeleteButton;
        private Button _waveUpButton;
        private Button _waveDownButton;
        private Button _waveFillDefaultButton;
        private ListView _spawnGroupList;
        private DropdownField _spawnGroupKindField;
        private TextField _spawnGroupCountField;
        private TextField _spawnGroupIntervalSecondsField;
        private Label _spawnGroupIntervalTicksLabel;
        private TextField _spawnGroupDelaySecondsField;
        private Label _spawnGroupDelayTicksLabel;
        private Button _spawnGroupAddButton;
        private Button _spawnGroupDeleteButton;
        private Button _spawnGroupUpButton;
        private Button _spawnGroupDownButton;

        private LevelDefinitionAsset _asset;
        private LevelValidationResult _validation;
        private bool _routeMode;
        private bool _waveMode;
        private GridCoord? _selectedCell;
        private int? _selectedSegment;
        private LevelTerrain? _brush;
        private int _selectedWaveIndex;
        private int _selectedSpawnGroupIndex;
        private bool _dirty;
        private bool _buildInProgress;
        private string _status = string.Empty;

        internal LevelDefinitionAsset Asset => _asset;
        internal bool HasDirtyChanges => _dirty;
        internal LevelValidationResult Validation => _validation;
        internal bool RouteModeActive => _routeMode;
        internal bool WaveModeActive => _waveMode;
        internal int SelectedWaveIndex => _selectedWaveIndex;
        internal int WaveCount => _asset != null ? _asset.ToData().Waves.Count : 0;
        internal GridCoord? SelectedCell => _selectedCell;
        internal int? SelectedSegment => _selectedSegment;
        internal bool NewLevelInputsVisible => _newLevelSection != null &&
            _newLevelSection.style.display != DisplayStyle.None;
        internal string StatusMessage => _status;
        internal int DefaultWidth => 8;
        internal int DefaultHeight => 6;
        internal string SizeLabelText => _sizeLabel != null ? _sizeLabel.text : string.Empty;
        internal string WaitTicksText => _waitTicksField != null ? _waitTicksField.value : string.Empty;
        internal string WaitSecondsText => _waitSecondsLabel != null ? _waitSecondsLabel.text : string.Empty;
        internal int RouteCount => _asset != null ? _asset.ToData().Route.Count : 0;
        internal bool CanBuildAndPlay => _asset != null && _validation != null &&
            !_validation.HasErrors;
        internal bool CanSaveDraft => _asset != null && _validation != null &&
            !_validation.HasWaveErrors;

        [MenuItem("Bastion/Level Editor")]
        internal static void OpenWindow()
        {
            GetWindow<BastionLevelEditorWindow>("Bastion Level Editor");
        }

        public void CreateGUI()
        {
            titleContent = new GUIContent("Bastion Level Editor");
            VisualTreeAsset tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            StyleSheet style = AssetDatabase.LoadAssetAtPath<StyleSheet>(UssPath);
            if (tree == null)
            {
                rootVisualElement.Add(new Label("Missing BastionLevelEditorWindow.uxml"));
                return;
            }

            tree.CloneTree(rootVisualElement);
            if (style != null)
                rootVisualElement.styleSheets.Add(style);

            _newLevelSection = rootVisualElement.Q("NewLevelSection");
            _newIdField = rootVisualElement.Q<TextField>("NewIdField");
            _newNameField = rootVisualElement.Q<TextField>("NewNameField");
            _newWidthField = rootVisualElement.Q<TextField>("NewWidthField");
            _newHeightField = rootVisualElement.Q<TextField>("NewHeightField");
            _assetNameLabel = rootVisualElement.Q<Label>("AssetNameLabel");
            _sizeLabel = rootVisualElement.Q<Label>("SizeLabel");
            _statusLabel = rootVisualElement.Q<Label>("StatusLabel");
            _dirtyLabel = rootVisualElement.Q<Label>("DirtyLabel");
            _gridCells = rootVisualElement.Q("GridCells");
            _waitOverlay = rootVisualElement.Q("WaitOverlay");
            _selectionLabel = rootVisualElement.Q<Label>("SelectionLabel");
            _segmentPanel = rootVisualElement.Q("SegmentPanel");
            _waitTicksField = rootVisualElement.Q<TextField>("WaitTicksField");
            _waitSecondsLabel = rootVisualElement.Q<Label>("WaitSecondsLabel");
            _emptyIssuesLabel = rootVisualElement.Q<Label>("EmptyIssuesLabel");
            _issuesList = rootVisualElement.Q<ListView>("IssuesList");
            _issuesList.virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;
            _waitOverlay.pickingMode = PickingMode.Ignore;
            _buildButton = rootVisualElement.Q<Button>("BuildButton");
            _routeModeButton = rootVisualElement.Q<Button>("RouteModeButton");
            _saveButton = rootVisualElement.Q<Button>("SaveButton");
            _mapModeSection = rootVisualElement.Q("MapModeSection");
            _waveModeSection = rootVisualElement.Q("WaveModeSection");
            _mapModeButton = rootVisualElement.Q<Button>("MapModeButton");
            _waveModeButton = rootVisualElement.Q<Button>("WaveModeButton");
            _waveSummaryLabel = rootVisualElement.Q<Label>("WaveSummaryLabel");
            _waveList = rootVisualElement.Q<ListView>("WaveList");
            _waveDelaySecondsField = rootVisualElement.Q<TextField>("WaveDelaySecondsField");
            _waveDelayTicksLabel = rootVisualElement.Q<Label>("WaveDelayTicksLabel");
            _waveEnemyCountField = rootVisualElement.Q<TextField>("WaveEnemyCountField");
            _waveSpawnIntervalSecondsField =
                rootVisualElement.Q<TextField>("WaveSpawnIntervalSecondsField");
            _waveSpawnIntervalTicksLabel = rootVisualElement.Q<Label>("WaveSpawnIntervalTicksLabel");
            _waveAddButton = rootVisualElement.Q<Button>("WaveAddButton");
            _waveDeleteButton = rootVisualElement.Q<Button>("WaveDeleteButton");
            _waveUpButton = rootVisualElement.Q<Button>("WaveUpButton");
            _waveDownButton = rootVisualElement.Q<Button>("WaveDownButton");
            _waveFillDefaultButton = rootVisualElement.Q<Button>("WaveFillDefaultButton");
            _spawnGroupList = rootVisualElement.Q<ListView>("SpawnGroupList");
            _spawnGroupKindField = rootVisualElement.Q<DropdownField>("SpawnGroupKindField");
            _spawnGroupCountField = rootVisualElement.Q<TextField>("SpawnGroupCountField");
            _spawnGroupIntervalSecondsField = rootVisualElement.Q<TextField>("SpawnGroupIntervalSecondsField");
            _spawnGroupIntervalTicksLabel = rootVisualElement.Q<Label>("SpawnGroupIntervalTicksLabel");
            _spawnGroupDelaySecondsField = rootVisualElement.Q<TextField>("SpawnGroupDelaySecondsField");
            _spawnGroupDelayTicksLabel = rootVisualElement.Q<Label>("SpawnGroupDelayTicksLabel");
            _spawnGroupAddButton = rootVisualElement.Q<Button>("SpawnGroupAddButton");
            _spawnGroupDeleteButton = rootVisualElement.Q<Button>("SpawnGroupDeleteButton");
            _spawnGroupUpButton = rootVisualElement.Q<Button>("SpawnGroupUpButton");
            _spawnGroupDownButton = rootVisualElement.Q<Button>("SpawnGroupDownButton");
            if (_spawnGroupKindField != null)
                _spawnGroupKindField.choices = new List<string> { "漂游者", "突进者" };
            if (_waveModeSection != null)
                _waveModeSection.style.display = DisplayStyle.None;

            _newIdField.value = "level-1";
            _newNameField.value = "新关卡";
            _newWidthField.value = DefaultWidth.ToString();
            _newHeightField.value = DefaultHeight.ToString();

            rootVisualElement.Q<Button>("CreateButton").clicked += InvokeCreate;
            rootVisualElement.Q<Button>("NewLevelButton").clicked += InvokeSwitchToNew;
            rootVisualElement.Q<Button>("OpenButton").clicked += ShowOpenMenu;
            rootVisualElement.Q<Button>("SaveButton").clicked += InvokeSave;
            rootVisualElement.Q<Button>("BrushGround").clicked += () => SetTerrainBrush(LevelTerrain.Ground);
            rootVisualElement.Q<Button>("BrushHighGround").clicked += () => SetTerrainBrush(LevelTerrain.HighGround);
            rootVisualElement.Q<Button>("BrushBlocked").clicked += () => SetTerrainBrush(LevelTerrain.Blocked);
            rootVisualElement.Q<Button>("BrushEntry").clicked += () => SetTerrainBrush(LevelTerrain.Entry);
            rootVisualElement.Q<Button>("BrushGoal").clicked += () => SetTerrainBrush(LevelTerrain.Goal);
            _routeModeButton.clicked += ToggleRouteMode;
            rootVisualElement.Q<Button>("UndoRouteButton").clicked += UndoLastRouteNode;
            rootVisualElement.Q<Button>("ValidateButton").clicked += InvokeValidate;
            _buildButton.clicked += InvokeBuildAndPlay;
            _waitTicksField.RegisterValueChangedCallback(_ => RefreshWaitSecondsLabel());
            _issuesList.selectionChanged += OnIssueSelected;
            _mapModeButton.clicked += EnterMapMode;
            _waveModeButton.clicked += EnterWaveMode;
            _waveAddButton.clicked += AddWave;
            _waveDeleteButton.clicked += DeleteSelectedWave;
            _waveUpButton.clicked += MoveSelectedWaveUp;
            _waveDownButton.clicked += MoveSelectedWaveDown;
            _waveFillDefaultButton.clicked += FillDefaultWaves;
            _waveDelaySecondsField.RegisterValueChangedCallback(evt =>
                ApplyWaveDelaySeconds(evt.newValue));
            _waveEnemyCountField.RegisterValueChangedCallback(evt =>
                ApplyWaveEnemyCount(evt.newValue));
            _waveSpawnIntervalSecondsField.RegisterValueChangedCallback(evt =>
                ApplyWaveSpawnIntervalSeconds(evt.newValue));
            if (_spawnGroupAddButton != null)
            {
                _spawnGroupAddButton.clicked += AddSpawnGroup;
                _spawnGroupDeleteButton.clicked += DeleteSelectedSpawnGroup;
                _spawnGroupUpButton.clicked += MoveSelectedSpawnGroupUp;
                _spawnGroupDownButton.clicked += MoveSelectedSpawnGroupDown;
                _spawnGroupList.selectionChanged += OnSpawnGroupListSelectionChanged;
                _spawnGroupKindField.RegisterValueChangedCallback(evt => ApplySpawnGroupKind(evt.newValue));
                _spawnGroupCountField.RegisterValueChangedCallback(evt => ApplySpawnGroupCount(evt.newValue));
                _spawnGroupIntervalSecondsField.RegisterValueChangedCallback(evt => ApplySpawnGroupIntervalSeconds(evt.newValue));
                _spawnGroupDelaySecondsField.RegisterValueChangedCallback(evt => ApplySpawnGroupDelaySeconds(evt.newValue));
            }

            Undo.undoRedoPerformed += RefreshFromAsset;
            RefreshAll();
        }

        private void OnDestroy()
        {
            Undo.undoRedoPerformed -= RefreshFromAsset;
        }

        internal void SetNewLevelInputs(string id, string name, int width, int height)
        {
            if (_newIdField == null) CreateGUI();
            _newIdField.value = id;
            _newNameField.value = name;
            _newWidthField.value = width.ToString();
            _newHeightField.value = height.ToString();
        }

        internal void InvokeCreate()
        {
            string id = _newIdField.value;
            string name = _newNameField.value;
            if (!int.TryParse(_newWidthField.value, out int width) ||
                !int.TryParse(_newHeightField.value, out int height))
            {
                SetStatus("宽度和高度必须是整数。");
                return;
            }

            if (width < BattleGridGeometry.MinimumWidth ||
                width > BattleGridGeometry.MaximumWidth ||
                height < BattleGridGeometry.MinimumHeight ||
                height > BattleGridGeometry.MaximumHeight)
            {
                SetStatus($"尺寸必须在 {BattleGridGeometry.MinimumWidth}-{BattleGridGeometry.MaximumWidth} × " +
                    $"{BattleGridGeometry.MinimumHeight}-{BattleGridGeometry.MaximumHeight} 范围内。");
                return;
            }

            if (!ConfirmDiscardDirty())
                return;

            if (LevelIdExists(id))
            {
                SetStatus($"关卡 ID “{id.Trim()}” 已存在，请修改 ID 后再创建。");
                return;
            }

            try
            {
                LevelDefinitionAsset created = LevelDefinitionAssetFactory.CreateNew(
                    id, name, width, height, CreationFolder);
                OpenAsset(created);
                SetStatus("已创建新关卡。");
            }
            catch (Exception exception)
            {
                SetStatus("创建失败：" + exception.Message);
            }
        }

        internal void InvokeSwitchToNew()
        {
            if (!ConfirmDiscardDirty())
                return;
            OpenAsset(null);
            _newLevelSection.style.display = DisplayStyle.Flex;
        }

        private void ShowOpenMenu()
        {
            if (!ConfirmDiscardDirty())
                return;

            var menu = new GenericMenu();
            foreach (string guid in AssetDatabase.FindAssets("t:LevelDefinitionAsset"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                LevelDefinitionAsset asset =
                    AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(path);
                if (asset != null)
                {
                    string label = $"{asset.DisplayName} ({asset.Width}x{asset.Height}) — {path}";
                    menu.AddItem(new GUIContent(label), false,
                        () => OpenAsset(asset));
                }
            }

            menu.ShowAsContext();
        }

        internal void InvokeOpen(LevelDefinitionAsset asset)
        {
            if (!ConfirmDiscardDirty())
                return;
            OpenAsset(asset);
        }

        private bool ConfirmDiscardDirty()
        {
            if (!_dirty)
                return true;

            int choice = DirtyPrompt("未保存的修改", "当前关卡有未保存的修改。", "保存", "放弃");
            switch (choice)
            {
                case 0:
                    InvokeSave();
                    return true;
                case 1:
                    _dirty = false;
                    return true;
                default:
                    return false;
            }
        }

        private void OpenAsset(LevelDefinitionAsset asset)
        {
            _asset = asset;
            _selectedCell = null;
            _selectedSegment = null;
            _selectedWaveIndex = 0;
            _routeMode = false;
            _waveMode = false;
            _brush = null;
            _dirty = false;
            _validation = _asset == null
                ? null
                : LevelDefinitionValidator.Validate(_asset.ToData(), CollectOtherLevelIds());
            RefreshAll();
        }

        internal void InvokeSave()
        {
            if (_asset == null)
            {
                SetStatus("没有打开的关卡。");
                return;
            }

            if (_validation != null && _validation.HasWaveErrors)
            {
                LevelIssue first = _validation.WaveErrors[0];
                SetStatus("无法保存：波次错误必须修复。 " + first.Message);
                RefreshAll();
                return;
            }

            EditorUtility.SetDirty(_asset);
            AssetDatabase.SaveAssets();
            _dirty = false;
            SetStatus("草稿已保存。");
            RefreshAll();
        }

        internal void SetTerrainBrush(LevelTerrain terrain)
        {
            _brush = terrain;
            _routeMode = false;
            _waveMode = false;
            RefreshAll();
        }

        internal void PaintCellForTests(GridCoord cell) => ApplyTerrainPaint(cell);

        private void ApplyTerrainPaint(GridCoord cell)
        {
            if (_asset == null)
            {
                SetStatus("请先新建或打开关卡。");
                return;
            }

            if (!_brush.HasValue)
            {
                SelectCell(cell);
                return;
            }

            LevelTerrain terrain = _brush.Value;

            Undo.RecordObject(_asset, "Paint terrain");
            var so = new SerializedObject(_asset);
            SerializedProperty cells = so.FindProperty("cells");
            int index = FindCellIndex(cells, cell);
            if (index < 0)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                return;
            }

            if (terrain == LevelTerrain.Entry || terrain == LevelTerrain.Goal)
                ClearPreviousSpecialTerrain(cells, terrain);
            cells.GetArrayElementAtIndex(index).FindPropertyRelative("terrain").intValue =
                (int)terrain;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(_asset);
            _selectedCell = cell;
            if (terrain == LevelTerrain.Entry || terrain == LevelTerrain.Goal)
                _brush = null;
            MarkDirtyAndRefresh();
        }

        private void SelectCell(GridCoord cell)
        {
            _selectedCell = cell;
            _selectedSegment = null;
            RefreshAll();
        }

        private void ClearPreviousSpecialTerrain(SerializedProperty cells, LevelTerrain terrain)
        {
            for (int i = 0; i < cells.arraySize; i++)
            {
                SerializedProperty element = cells.GetArrayElementAtIndex(i);
                if (element.FindPropertyRelative("terrain").intValue == (int)terrain)
                    element.FindPropertyRelative("terrain").intValue = (int)LevelTerrain.Ground;
            }
        }

        internal void EnterRouteMode()
        {
            _brush = null;
            _routeMode = true;
            _waveMode = false;
            RefreshAll();
        }
        internal void ExitRouteMode() { _routeMode = false; RefreshAll(); }

        private void ToggleRouteMode()
        {
            _routeMode = !_routeMode;
            _waveMode = false;
            if (_routeMode)
                _brush = null;
            RefreshAll();
        }

        internal void ClickCellForTests(GridCoord cell) => HandleGridClick(cell);

        private void HandleGridClick(GridCoord cell)
        {
            if (_routeMode)
            {
                ExtendRoute(cell);
                return;
            }

            ApplyTerrainPaint(cell);
        }

        private void ExtendRoute(GridCoord cell)
        {
            if (_asset == null)
                return;

            IReadOnlyList<GridCoord> route = _asset.ToData().Route;
            GridCoord entry = FindTerrainCell(LevelTerrain.Entry);
            if (route.Count == 0)
            {
                if (entry == cell)
                {
                    Undo.RecordObject(_asset, "Start route");
                    AppendRouteNode(cell);
                    MarkDirtyAndRefresh();
                }
                else
                {
                    SetStatus("路线必须从出生点格子开始。");
                }

                return;
            }

            GridCoord last = route[route.Count - 1];
            if (route.Count >= 2 && cell == route[route.Count - 2])
            {
                UndoLastRouteNode();
                return;
            }

            if (Math.Abs(cell.X - last.X) + Math.Abs(cell.Z - last.Z) != 1)
            {
                SetStatus("只能点击与上一个节点相邻的正交格子。");
                return;
            }

            if (route.Contains(cell))
            {
                SetStatus("该格子已在路线中。");
                return;
            }

            Undo.RecordObject(_asset, "Extend route");
            AppendRouteNode(cell);
            bool reachedGoal = cell == FindTerrainCell(LevelTerrain.Goal);
            if (reachedGoal)
            {
                _routeMode = false;
                _brush = null;
            }
            MarkDirtyAndRefresh();
            if (reachedGoal)
                SetStatus("路线已到达终点，已退出路线模式。");
        }

        internal void UndoLastRouteNode()
        {
            if (_asset == null)
                return;
            IReadOnlyList<GridCoord> route = _asset.ToData().Route;
            if (route.Count == 0)
                return;

            Undo.RecordObject(_asset, "Undo route node");
            var so = new SerializedObject(_asset);
            SerializedProperty routeProperty = so.FindProperty("route");
            routeProperty.arraySize--;
            SerializedProperty waits = so.FindProperty("waits");
            int segmentCount = routeProperty.arraySize - 1;
            for (int i = waits.arraySize - 1; i >= 0; i--)
            {
                if (waits.GetArrayElementAtIndex(i)
                    .FindPropertyRelative("segmentIndex").intValue >= Math.Max(0, segmentCount))
                    waits.DeleteArrayElementAtIndex(i);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(_asset);
            MarkDirtyAndRefresh();
        }

        internal void ClickSegmentForTests(int segmentIndex) => HandleSegmentClick(segmentIndex);

        private void HandleSegmentClick(int segmentIndex)
        {
            if (_asset == null)
                return;

            IReadOnlyList<LevelWaitData> waits = _asset.ToData().Waits;
            int existing = -1;
            for (int i = 0; i < waits.Count; i++)
            {
                if (waits[i].SegmentIndex == segmentIndex)
                {
                    existing = i;
                    break;
                }
            }

            if (existing >= 0)
            {
                _selectedSegment = segmentIndex;
            }
            else
            {
                Undo.RecordObject(_asset, "Add route wait");
                var so = new SerializedObject(_asset);
                SerializedProperty waitsProperty = so.FindProperty("waits");
                int index = waitsProperty.arraySize;
                waitsProperty.arraySize++;
                SerializedProperty element = waitsProperty.GetArrayElementAtIndex(index);
                element.FindPropertyRelative("segmentIndex").intValue = segmentIndex;
                element.FindPropertyRelative("waitTicks").intValue = 30;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(_asset);
                _selectedSegment = segmentIndex;
                MarkDirtyAndRefresh();
            }

            RefreshAll();
        }

        internal void SetWaitTicksText(string text)
        {
            _waitTicksField.value = text;
        }

        internal void ApplyWaitTicks()
        {
            if (_asset == null || !_selectedSegment.HasValue)
                return;

            if (!int.TryParse(_waitTicksField.value, out int ticks) || ticks <= 0)
            {
                SetStatus("等待时间必须是正整数 Tick。");
                return;
            }

            Undo.RecordObject(_asset, "Edit route wait");
            var so = new SerializedObject(_asset);
            SerializedProperty waits = so.FindProperty("waits");
            for (int i = 0; i < waits.arraySize; i++)
            {
                SerializedProperty element = waits.GetArrayElementAtIndex(i);
                if (element.FindPropertyRelative("segmentIndex").intValue ==
                    _selectedSegment.Value)
                {
                    element.FindPropertyRelative("waitTicks").intValue = ticks;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(_asset);
            MarkDirtyAndRefresh();
        }

        internal void InvokeValidate()
        {
            if (_asset == null)
            {
                SetStatus("没有打开的关卡。");
                return;
            }

            _validation = LevelDefinitionValidator.Validate(
                _asset.ToData(), CollectOtherLevelIds());
            RefreshAll();
            SetStatus(_validation.HasErrors
                ? $"验证完成：{_validation.Errors.Count} 个错误，{_validation.Warnings.Count} 个警告。"
                : $"验证通过：{_validation.Warnings.Count} 个警告（不阻止生成）。");
        }

        internal string[] IssueRows()
        {
            if (_validation == null)
                return Array.Empty<string>();

            return _validation.All
                .Select(issue => (issue.IsError ? "E" : "W") + " " + issue.Code + ": " + issue.Message)
                .ToArray();
        }

        internal void SelectIssue(int issueIndex)
        {
            if (_validation == null || issueIndex < 0 || issueIndex >= _validation.All.Count)
                return;
            _issuesList.selectedIndex = issueIndex;
        }

        private void OnIssueSelected(IEnumerable<object> selected)
        {
            if (_validation == null)
                return;
            object first = selected.FirstOrDefault();
            if (first == null)
                return;
            int index = _validation.All.ToList().IndexOf((LevelIssue)first);
            if (index < 0)
                return;

            LevelIssue issue = _validation.All[index];
            if (issue.WaveIndex.HasValue)
            {
                _waveMode = true;
                _selectedWaveIndex = issue.WaveIndex.Value;
                _selectedCell = null;
                _selectedSegment = null;
            }
            else if (issue.SegmentIndex.HasValue)
            {
                _selectedSegment = issue.SegmentIndex;
                _selectedCell = null;
            }
            else if (issue.CellX.HasValue && issue.CellZ.HasValue)
            {
                _selectedCell = new GridCoord(issue.CellX.Value, issue.CellZ.Value);
                _selectedSegment = null;
            }

            RefreshAll();

            if (issue.WaveField.HasValue)
            {
                switch (issue.WaveField.Value)
                {
                    case LevelWaveField.StartDelay:
                        _waveDelaySecondsField.Focus();
                        break;
                    case LevelWaveField.EnemyCount:
                        _waveEnemyCountField.Focus();
                        break;
                    case LevelWaveField.SpawnInterval:
                        _waveSpawnIntervalSecondsField.Focus();
                        break;
                }
            }
        }

        internal void EnterMapMode()
        {
            _waveMode = false;
            _routeMode = false;
            _brush = null;
            RefreshAll();
        }

        internal void EnterWaveMode()
        {
            if (_asset == null)
            {
                SetStatus("请先新建或打开关卡，再编辑波次。");
                return;
            }

            _waveMode = true;
            _routeMode = false;
            _brush = null;
            RefreshAll();
        }

        internal void SelectWaveForTests(int waveIndex)
        {
            _selectedWaveIndex = Math.Max(0, Math.Min(waveIndex, WaveCount - 1));
            RefreshAll();
        }

        internal void SetWaveDelaySecondsText(string text) =>
            _waveDelaySecondsField.SetValueWithoutNotify(text);

        internal void SetWaveEnemyCountText(string text) =>
            _waveEnemyCountField.SetValueWithoutNotify(text);

        internal void SetWaveSpawnIntervalSecondsText(string text) =>
            _waveSpawnIntervalSecondsField.SetValueWithoutNotify(text);

        internal LevelWaveData WaveAt(int index)
        {
            IReadOnlyList<LevelWaveData> waves = _asset.ToData().Waves;
            return waves[index];
        }

        internal int SpawnGroupCount
        {
            get
            {
                if (_asset == null || _selectedWaveIndex < 0 ||
                    _selectedWaveIndex >= _asset.ToData().Waves.Count)
                    return 0;
                return _asset.ToData().Waves[_selectedWaveIndex].SpawnGroups.Count;
            }
        }

        internal int SelectedSpawnGroupIndex => _selectedSpawnGroupIndex;

        internal LevelSpawnGroupData SpawnGroupAt(int index)
        {
            return _asset.ToData().Waves[_selectedWaveIndex].SpawnGroups[index];
        }

        private void AddWave()
        {
            if (_asset == null)
                return;

            LevelWaveData wave = LevelWaveData.CreateDefaultFirstWave();
            Undo.RecordObject(_asset, "Add wave");
            var so = new SerializedObject(_asset);
            SerializedProperty waves = so.FindProperty("waves");
            int index = waves.arraySize;
            waves.arraySize++;
            SerializedProperty element = waves.GetArrayElementAtIndex(index);
            WriteWaveRecord(element, wave);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(_asset);
            _selectedWaveIndex = index;
            MarkDirtyAndRefresh();
        }

        private void DeleteSelectedWave()
        {
            if (_asset == null || WaveCount <= 1 || _selectedWaveIndex < 0 ||
                _selectedWaveIndex >= WaveCount)
                return;

            Undo.RecordObject(_asset, "Delete wave");
            var so = new SerializedObject(_asset);
            SerializedProperty waves = so.FindProperty("waves");
            waves.DeleteArrayElementAtIndex(_selectedWaveIndex);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(_asset);
            _selectedWaveIndex = Math.Max(0, _selectedWaveIndex - 1);
            MarkDirtyAndRefresh();
        }

        private void MoveSelectedWaveUp()
        {
            if (_selectedWaveIndex <= 0)
                return;
            MoveSelectedWave(_selectedWaveIndex - 1);
        }

        private void MoveSelectedWaveDown()
        {
            if (_selectedWaveIndex >= WaveCount - 1)
                return;
            MoveSelectedWave(_selectedWaveIndex + 1);
        }

        private void MoveSelectedWave(int targetIndex)
        {
            if (_asset == null || _selectedWaveIndex < 0 || _selectedWaveIndex >= WaveCount ||
                targetIndex < 0 || targetIndex >= WaveCount)
                return;

            Undo.RecordObject(_asset, "Reorder waves");
            var so = new SerializedObject(_asset);
            SerializedProperty waves = so.FindProperty("waves");
            waves.MoveArrayElement(_selectedWaveIndex, targetIndex);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(_asset);
            _selectedWaveIndex = targetIndex;
            MarkDirtyAndRefresh();
        }

        private void FillDefaultWaves()
        {
            if (_asset == null)
                return;

            Undo.RecordObject(_asset, "Fill default waves");
            var so = new SerializedObject(_asset);
            SerializedProperty waves = so.FindProperty("waves");
            waves.arraySize = 0;
            IReadOnlyList<LevelWaveData> defaults = LevelWaveData.CreatePrototypeThreeWaves();
            waves.arraySize = defaults.Count;
            for (int i = 0; i < defaults.Count; i++)
                WriteWaveRecord(waves.GetArrayElementAtIndex(i), defaults[i]);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(_asset);
            _selectedWaveIndex = 0;
            MarkDirtyAndRefresh();
        }

        private void AddSpawnGroup()
        {
            if (_asset == null || _selectedWaveIndex < 0)
                return;

            Undo.RecordObject(_asset, "Add spawn group");
            var so = new SerializedObject(_asset);
            SerializedProperty waves = so.FindProperty("waves");
            if (_selectedWaveIndex >= waves.arraySize)
                return;
            SerializedProperty groups = waves.GetArrayElementAtIndex(_selectedWaveIndex)
                .FindPropertyRelative("groups");
            int index = groups.arraySize;
            groups.arraySize++;
            WriteSpawnGroup(groups.GetArrayElementAtIndex(index),
                new LevelSpawnGroupData(EnemyKind.Drifter, 1, 30, index == 0 ? 0 : 30));
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(_asset);
            _selectedSpawnGroupIndex = index;
            MarkDirtyAndRefresh();
        }

        private void DeleteSelectedSpawnGroup()
        {
            if (_asset == null || _selectedWaveIndex < 0 || _selectedSpawnGroupIndex < 0)
                return;

            Undo.RecordObject(_asset, "Delete spawn group");
            var so = new SerializedObject(_asset);
            SerializedProperty waves = so.FindProperty("waves");
            if (_selectedWaveIndex >= waves.arraySize)
                return;
            SerializedProperty groups = waves.GetArrayElementAtIndex(_selectedWaveIndex)
                .FindPropertyRelative("groups");
            if (groups.arraySize <= 1 || _selectedSpawnGroupIndex >= groups.arraySize)
                return;
            groups.DeleteArrayElementAtIndex(_selectedSpawnGroupIndex);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(_asset);
            _selectedSpawnGroupIndex = Math.Max(0, _selectedSpawnGroupIndex - 1);
            MarkDirtyAndRefresh();
        }

        private void MoveSelectedSpawnGroupUp() => MoveSelectedSpawnGroup(_selectedSpawnGroupIndex - 1);
        private void MoveSelectedSpawnGroupDown() => MoveSelectedSpawnGroup(_selectedSpawnGroupIndex + 1);

        private void MoveSelectedSpawnGroup(int targetIndex)
        {
            if (_asset == null || _selectedWaveIndex < 0 || targetIndex < 0)
                return;

            Undo.RecordObject(_asset, "Reorder spawn groups");
            var so = new SerializedObject(_asset);
            SerializedProperty waves = so.FindProperty("waves");
            if (_selectedWaveIndex >= waves.arraySize)
                return;
            SerializedProperty groups = waves.GetArrayElementAtIndex(_selectedWaveIndex)
                .FindPropertyRelative("groups");
            if (targetIndex >= groups.arraySize || _selectedSpawnGroupIndex < 0 ||
                _selectedSpawnGroupIndex >= groups.arraySize)
                return;
            groups.MoveArrayElement(_selectedSpawnGroupIndex, targetIndex);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(_asset);
            _selectedSpawnGroupIndex = targetIndex;
            MarkDirtyAndRefresh();
        }

        private void OnSpawnGroupListSelectionChanged(IEnumerable<object> _)
        {
            if (_spawnGroupList != null && _spawnGroupList.selectedIndex >= 0)
                _selectedSpawnGroupIndex = _spawnGroupList.selectedIndex;
            RefreshAll();
        }

        private void ApplySpawnGroupKind(string value)
        {
            EnemyKind kind = value == "突进者" ? EnemyKind.Rusher : EnemyKind.Drifter;
            UpdateSelectedSpawnGroup(group =>
                group.FindPropertyRelative("enemyKind").intValue = (int)kind);
        }

        private void ApplySpawnGroupCount(string value)
        {
            if (!int.TryParse(value, out int count))
            {
                SetStatus("批次数量必须是整数。");
                return;
            }

            UpdateSelectedSpawnGroup(group =>
                group.FindPropertyRelative("enemyCount").intValue = count);
        }

        private void ApplySpawnGroupIntervalSeconds(string value)
        {
            if (!TryParseWaveSeconds(value, out int ticks, out string error))
            {
                SetStatus(error);
                return;
            }

            UpdateSelectedSpawnGroup(group =>
                group.FindPropertyRelative("spawnIntervalTicks").intValue = ticks);
        }

        private void ApplySpawnGroupDelaySeconds(string value)
        {
            if (!TryParseWaveSeconds(value, out int ticks, out string error))
            {
                SetStatus(error);
                return;
            }

            UpdateSelectedSpawnGroup(group =>
                group.FindPropertyRelative("delayAfterPreviousGroupTicks").intValue = ticks);
        }

        private void UpdateSelectedSpawnGroup(Action<SerializedProperty> write)
        {
            if (_asset == null || _selectedWaveIndex < 0 || _selectedSpawnGroupIndex < 0)
                return;

            Undo.RecordObject(_asset, "Edit spawn group");
            var so = new SerializedObject(_asset);
            SerializedProperty waves = so.FindProperty("waves");
            if (_selectedWaveIndex >= waves.arraySize)
                return;
            SerializedProperty groups = waves.GetArrayElementAtIndex(_selectedWaveIndex)
                .FindPropertyRelative("groups");
            if (_selectedSpawnGroupIndex >= groups.arraySize)
                return;
            write(groups.GetArrayElementAtIndex(_selectedSpawnGroupIndex));
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(_asset);
            MarkDirtyAndRefresh();
        }

        private void ApplyWaveDelaySeconds(string text)
        {
            if (!TryParseWaveSeconds(text, out int ticks, out string error))
            {
                SetStatus(error);
                return;
            }

            UpdateSelectedWave(LevelWaveField.StartDelay, ticks);
        }

        private void ApplyWaveEnemyCount(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                SetStatus("波次字段不能为空。");
                return;
            }

            if (!int.TryParse(text, out int count))
            {
                SetStatus("敌人数量必须是整数。");
                return;
            }

            UpdateSelectedWave(LevelWaveField.EnemyCount, count);
        }

        private void ApplyWaveSpawnIntervalSeconds(string text)
        {
            if (!TryParseWaveSeconds(text, out int ticks, out string error))
            {
                SetStatus(error);
                return;
            }

            UpdateSelectedWave(LevelWaveField.SpawnInterval, ticks);
        }

        private void UpdateSelectedWave(LevelWaveField field, int value)
        {
            if (_asset == null || _selectedWaveIndex < 0 || _selectedWaveIndex >= WaveCount)
                return;

            Undo.RecordObject(_asset, "Edit wave");
            var so = new SerializedObject(_asset);
            SerializedProperty waves = so.FindProperty("waves");
            SerializedProperty element = waves.GetArrayElementAtIndex(_selectedWaveIndex);
            SerializedProperty groups = element.FindPropertyRelative("groups");
            switch (field)
            {
                case LevelWaveField.StartDelay:
                    element.FindPropertyRelative("startDelayTicks").intValue = value;
                    break;
                case LevelWaveField.EnemyCount:
                    element.FindPropertyRelative("enemyCount").intValue = value;
                    if (groups.arraySize > 0)
                        groups.GetArrayElementAtIndex(0).FindPropertyRelative("enemyCount").intValue = value;
                    break;
                case LevelWaveField.SpawnInterval:
                    element.FindPropertyRelative("spawnIntervalTicks").intValue = value;
                    if (groups.arraySize > 0)
                        groups.GetArrayElementAtIndex(0).FindPropertyRelative("spawnIntervalTicks").intValue = value;
                    break;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(_asset);
            MarkDirtyAndRefresh();
        }

        private static bool TryParseWaveSeconds(string text,
            out int ticks, out string error)
        {
            ticks = 0;
            error = null;
            if (string.IsNullOrWhiteSpace(text))
            {
                error = "波次字段不能为空。";
                return false;
            }

            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double seconds) &&
                !double.TryParse(text, out seconds))
            {
                error = "波次字段必须是数字。";
                return false;
            }

            if (double.IsNaN(seconds) || double.IsInfinity(seconds))
            {
                error = "波次字段必须是有限数字。";
                return false;
            }

            ticks = LevelWaveData.SecondsToTicks(seconds);
            return true;
        }

        private static void WriteWaveRecord(SerializedProperty element, LevelWaveData wave)
        {
            element.FindPropertyRelative("startDelayTicks").intValue = wave.StartDelayTicks;
            element.FindPropertyRelative("enemyCount").intValue =
                wave.EnemyCountTotal >= 0 && wave.EnemyCountTotal <= int.MaxValue
                    ? (int)wave.EnemyCountTotal
                    : 0;
            element.FindPropertyRelative("spawnIntervalTicks").intValue =
                wave.SpawnGroups.Count == 1 ? wave.SpawnGroups[0].SpawnIntervalTicks : 0;

            SerializedProperty groups = element.FindPropertyRelative("groups");
            groups.arraySize = wave.SpawnGroups.Count;
            for (int i = 0; i < wave.SpawnGroups.Count; i++)
            {
                WriteSpawnGroup(groups.GetArrayElementAtIndex(i), wave.SpawnGroups[i]);
            }
        }

        private static void WriteSpawnGroup(
            SerializedProperty group, LevelSpawnGroupData data)
        {
            group.FindPropertyRelative("enemyKind").intValue = (int)data.EnemyKind;
            group.FindPropertyRelative("enemyCount").intValue = data.EnemyCount;
            group.FindPropertyRelative("spawnIntervalTicks").intValue = data.SpawnIntervalTicks;
            group.FindPropertyRelative("delayAfterPreviousGroupTicks").intValue =
                data.DelayAfterPreviousGroupTicks;
        }

        internal int TerrainAt(GridCoord cell)
        {
            if (_asset == null)
                return -1;
            foreach (LevelCellData data in _asset.ToData().Cells)
            {
                if (data.X == cell.X && data.Z == cell.Z)
                    return (int)data.Terrain;
            }

            return -1;
        }

        internal void InvokeBuildAndPlay()
        {
            if (_buildInProgress)
                return;

            if (!CanBuildAndPlay)
            {
                InvokeValidate();
                if (_validation != null && _validation.Errors.Count > 0)
                {
                    LevelIssue firstError = _validation.Errors[0];
                    int issueIndex = _validation.All.ToList().IndexOf(firstError);
                    if (issueIndex >= 0)
                        SelectIssue(issueIndex);
                    SetStatus("无法生成：" + firstError.Message + " 请先修复右侧错误。");
                }
                else
                {
                    SetStatus("无法生成：请先新建或打开关卡。");
                }
                return;
            }

            InvokeSave();
            _buildInProgress = true;
            SetStatus("正在生成试玩场景，请稍候…");
            RefreshAll();
            Repaint();

            BattleBuildResult result;
            try
            {
                BuildProgressReporter("正在生成试玩场景…", 0.5f);
                result = BuildExecutor(_asset);
            }
            catch (Exception exception)
            {
                SetStatus("生成失败：" + exception.Message);
                return;
            }
            finally
            {
                _buildInProgress = false;
                BuildProgressClearer();
                RefreshAll();
                Repaint();
            }

            if (!result.Success)
            {
                SetStatus("生成失败：" + result.Message);
                return;
            }

            SetStatus("生成成功" +
                (result.Warnings.Length > 0 ? "，警告：" + string.Join("；", result.Warnings) : "") +
                "。正在打开试玩场景…");
            DeferredExecutor(() =>
            {
                try
                {
                    SceneOpener(BootstrapPath);
                    PlayStarter();
                }
                catch (Exception exception)
                {
                    SetStatus("打开试玩失败：" + exception.Message);
                }
            });
        }

        internal void RefreshFromAsset()
        {
            if (_asset == null)
                return;
            _dirty = true;
            InvokeValidate();
            RefreshAll();
        }

        private void MarkDirtyAndRefresh()
        {
            _dirty = true;
            InvokeValidate();
            RefreshAll();
        }

        private IReadOnlyCollection<string> CollectOtherLevelIds()
        {
            var ids = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:LevelDefinitionAsset"))
            {
                LevelDefinitionAsset candidate = AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(
                    AssetDatabase.GUIDToAssetPath(guid));
                if (candidate != null && candidate != _asset)
                    ids.Add(candidate.LevelId);
            }

            return ids;
        }

        private static bool LevelIdExists(string id)
        {
            string candidateId = id?.Trim();
            if (string.IsNullOrWhiteSpace(candidateId))
                return false;

            foreach (string guid in AssetDatabase.FindAssets("t:LevelDefinitionAsset"))
            {
                LevelDefinitionAsset candidate = AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(
                    AssetDatabase.GUIDToAssetPath(guid));
                if (candidate != null && string.Equals(candidate.LevelId, candidateId,
                        StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private void SetStatus(string message)
        {
            _status = message;
            if (_statusLabel != null)
                _statusLabel.text = message;
        }

        private void RefreshAll()
        {
            if (_gridCells == null)
                return;

            _dirtyLabel.text = _dirty ? "● 未保存" : string.Empty;
            _buildButton.text = _buildInProgress ? "正在生成…" : "生成并试玩";
            _buildButton.SetEnabled(_asset != null && !_buildInProgress);
            _buildButton.tooltip = CanBuildAndPlay
                ? "保存关卡、生成战斗场景并进入试玩"
                : "点击查看阻止生成的首个错误";
            _saveButton.SetEnabled(_asset != null && !_buildInProgress && CanSaveDraft);
            _saveButton.tooltip = CanSaveDraft
                ? "保存当前关卡草稿"
                : "波次错误必须先修复才能保存";
            _routeModeButton.text = _routeMode ? "退出路线模式" : "绘制路线";
            RefreshToolStates();
            _segmentPanel.style.display = !_waveMode && _selectedSegment.HasValue
                ? DisplayStyle.Flex
                : DisplayStyle.None;

            if (_asset == null)
            {
                _assetNameLabel.text = "—";
                _sizeLabel.text = "尺寸 —";
                _gridCells.Clear();
                _waitOverlay.Clear();
                _waveList.itemsSource = null;
                _issuesList.itemsSource = null;
                _selectionLabel.text = "未选中";
                _newLevelSection.style.display = DisplayStyle.Flex;
                if (_mapModeSection != null)
                    _mapModeSection.style.display = DisplayStyle.None;
                if (_waveModeSection != null)
                    _waveModeSection.style.display = DisplayStyle.None;
                return;
            }

            _newLevelSection.style.display = DisplayStyle.None;
            _assetNameLabel.text = $"{_asset.DisplayName}（{_asset.LevelId}）";
            _sizeLabel.text = $"尺寸 {_asset.Width} × {_asset.Height}";
            if (_mapModeSection != null)
                _mapModeSection.style.display = _waveMode ? DisplayStyle.None : DisplayStyle.Flex;
            if (_waveModeSection != null)
                _waveModeSection.style.display = _waveMode ? DisplayStyle.Flex : DisplayStyle.None;
            if (_waveMode)
                RebuildWaveEditor();
            else
                RebuildGrid();
            RebuildIssues();
            RefreshSelectionPanel();
        }

        private void RefreshToolStates()
        {
            SetToolState("BrushGround", !_waveMode && !_routeMode && _brush == LevelTerrain.Ground);
            SetToolState("BrushHighGround", !_waveMode && !_routeMode && _brush == LevelTerrain.HighGround);
            SetToolState("BrushBlocked", !_waveMode && !_routeMode && _brush == LevelTerrain.Blocked);
            SetToolState("BrushEntry", !_waveMode && !_routeMode && _brush == LevelTerrain.Entry);
            SetToolState("BrushGoal", !_waveMode && !_routeMode && _brush == LevelTerrain.Goal);
            SetToolState("RouteModeButton", !_waveMode && _routeMode);
            SetToolState("MapModeButton", !_waveMode);
            SetToolState("WaveModeButton", _waveMode);
        }

        private void SetToolState(string buttonName, bool active)
        {
            Button button = rootVisualElement.Q<Button>(buttonName);
            button?.EnableInClassList("tool-active", active);
        }

        private void RebuildGrid()
        {
            _gridCells.Clear();
            _waitOverlay.Clear();
            _gridCells.style.width = _asset.Width * CellStep;
            _gridCells.style.height = _asset.Height * CellStep;
            _waitOverlay.style.width = _asset.Width * CellStep;
            _waitOverlay.style.height = _asset.Height * CellStep;
            LevelDefinitionData data = _asset.ToData();

            for (int z = 0; z < _asset.Height; z++)
            {
                for (int x = 0; x < _asset.Width; x++)
                {
                    var cell = new GridCoord(x, z);
                    var button = new Button(() => HandleGridClick(cell));
                    button.name = "Cell_" + x + "_" + z;
                    button.pickingMode = PickingMode.Position;
                    button.AddToClassList("grid-cell");
                    button.style.backgroundColor = TerrainColor(TerrainAt(cell));
                    button.tooltip = $"({x}, {z}) {(LevelTerrain)TerrainAt(cell)}";
                    if (_selectedCell == cell)
                        button.AddToClassList("cell-selected");

                    int routeIndex = IndexOfRoute(data, cell);
                    if (routeIndex >= 0)
                    {
                        button.text = (routeIndex + 1).ToString();
                        button.style.color = new Color(1f, 0.85f, 0.6f, 1f);
                    }

                    _gridCells.Add(button);
                }
            }

            RebuildWaitBadges(data);
        }

        private void RebuildWaitBadges(LevelDefinitionData data)
        {
            if (data.Route.Count < 2)
                return;

            var waitBySegment = new Dictionary<int, int>();
            foreach (LevelWaitData wait in data.Waits)
                waitBySegment[wait.SegmentIndex] = wait.WaitTicks;

            for (int i = 0; i < data.Route.Count - 1; i++)
            {
                if (!waitBySegment.TryGetValue(i, out int ticks))
                    continue;

                GridCoord a = data.Route[i];
                GridCoord b = data.Route[i + 1];
                int segment = i;
                var badge = new Button(() => HandleSegmentClick(segment));
                badge.pickingMode = PickingMode.Position;
                badge.AddToClassList("wait-badge");
                badge.text = "·";
                badge.tooltip = $"路线段 {segment} 等待 {ticks} Tick";
                if (a.Z == b.Z)
                {
                    badge.style.left = Math.Min(a.X, b.X) * CellStep + CellStep - 8;
                    badge.style.top = a.Z * CellStep + CellStep / 2 - 8;
                }
                else
                {
                    badge.style.left = a.X * CellStep + CellStep / 2 - 8;
                    badge.style.top = Math.Min(a.Z, b.Z) * CellStep + CellStep - 8;
                }

                if (_selectedSegment == segment)
                    badge.style.backgroundColor = new Color(0.35f, 0.85f, 0.88f, 1f);
                _waitOverlay.Add(badge);
            }
        }

        private void RebuildWaveEditor()
        {
            IReadOnlyList<LevelWaveData> waves = _asset.ToData().Waves;
            if (_selectedWaveIndex >= waves.Count)
                _selectedWaveIndex = waves.Count > 0 ? waves.Count - 1 : 0;

            int totalEnemies = 0;
            for (int i = 0; i < waves.Count; i++)
                totalEnemies += waves[i].EnemyCount;
            _waveSummaryLabel.text = $"共 {waves.Count} 波 · {totalEnemies} 名敌人";

            var rows = new List<LevelWaveData>(waves);
            _waveList.makeItem = () => new Label { name = "WaveRow" };
            _waveList.bindItem = (element, index) =>
            {
                if (index < 0 || index >= rows.Count)
                    return;
                var label = (Label)element;
                LevelWaveData wave = rows[index];
                label.text = $"第 {index + 1} 波  ·  {wave.EnemyCount} 名敌人";
                label.userData = index;
                label.style.color = index == _selectedWaveIndex
                    ? new Color(1f, 0.72f, 0.42f, 1f)
                    : new Color(0.85f, 0.88f, 0.92f, 1f);
            };
            _waveList.itemsSource = rows;
            _waveList.selectedIndex = waves.Count > 0 ? _selectedWaveIndex : -1;
            _waveList.RefreshItems();

            bool hasWaves = waves.Count > 0;
            _waveAddButton.SetEnabled(true);
            _waveDeleteButton.SetEnabled(hasWaves && waves.Count > 1);
            _waveUpButton.SetEnabled(hasWaves && _selectedWaveIndex > 0);
            _waveDownButton.SetEnabled(hasWaves && _selectedWaveIndex < waves.Count - 1);
            _waveFillDefaultButton.style.display = hasWaves
                ? DisplayStyle.None
                : DisplayStyle.Flex;

            if (!hasWaves)
            {
                _waveDelaySecondsField.SetValueWithoutNotify(string.Empty);
                _waveDelayTicksLabel.text = "— Tick";
                _waveEnemyCountField.SetValueWithoutNotify(string.Empty);
                _waveSpawnIntervalSecondsField.SetValueWithoutNotify(string.Empty);
                _waveSpawnIntervalTicksLabel.text = "— Tick";
                if (_spawnGroupList != null)
                {
                    _spawnGroupList.itemsSource = null;
                    _spawnGroupKindField.SetValueWithoutNotify(string.Empty);
                    _spawnGroupCountField.SetValueWithoutNotify(string.Empty);
                    _spawnGroupIntervalSecondsField.SetValueWithoutNotify(string.Empty);
                    _spawnGroupIntervalTicksLabel.text = "— Tick";
                    _spawnGroupDelaySecondsField.SetValueWithoutNotify(string.Empty);
                    _spawnGroupDelayTicksLabel.text = "— Tick";
                }

                return;
            }

            LevelWaveData selected = waves[_selectedWaveIndex];
            _waveDelaySecondsField.SetValueWithoutNotify(
                LevelWaveData.TicksToSeconds(selected.StartDelayTicks).ToString("0.0", CultureInfo.InvariantCulture));
            _waveDelayTicksLabel.text = selected.StartDelayTicks + " Tick";
            _waveEnemyCountField.SetValueWithoutNotify(selected.EnemyCount.ToString());
            int legacyIntervalTicks = selected.SpawnGroups.Count == 1
                ? selected.SpawnIntervalTicks
                : 0;
            _waveSpawnIntervalSecondsField.SetValueWithoutNotify(
                LevelWaveData.TicksToSeconds(legacyIntervalTicks).ToString("0.0", CultureInfo.InvariantCulture));
            _waveSpawnIntervalTicksLabel.text = legacyIntervalTicks + " Tick";

            if (_spawnGroupList == null)
                return;

            IReadOnlyList<LevelSpawnGroupData> groups = selected.SpawnGroups;
            if (_selectedSpawnGroupIndex >= groups.Count)
                _selectedSpawnGroupIndex = groups.Count > 0 ? groups.Count - 1 : 0;

            var groupRows = new List<LevelSpawnGroupData>(groups);
            _spawnGroupList.makeItem = () => new Label { name = "SpawnGroupRow" };
            _spawnGroupList.bindItem = (element, index) =>
            {
                if (index < 0 || index >= groupRows.Count)
                    return;
                var label = (Label)element;
                LevelSpawnGroupData group = groupRows[index];
                string kindText = group.EnemyKind == EnemyKind.Rusher ? "突进者" : "漂游者";
                label.text = $"第 {index + 1} 批 · {kindText} × {group.EnemyCount}";
                label.style.color = index == _selectedSpawnGroupIndex
                    ? new Color(1f, 0.72f, 0.42f, 1f)
                    : new Color(0.85f, 0.88f, 0.92f, 1f);
            };
            _spawnGroupList.itemsSource = groupRows;
            _spawnGroupList.selectedIndex = groups.Count > 0 ? _selectedSpawnGroupIndex : -1;
            _spawnGroupList.RefreshItems();

            bool hasGroups = groups.Count > 0;
            _spawnGroupAddButton.SetEnabled(true);
            _spawnGroupDeleteButton.SetEnabled(hasGroups && groups.Count > 1);
            _spawnGroupUpButton.SetEnabled(hasGroups && _selectedSpawnGroupIndex > 0);
            _spawnGroupDownButton.SetEnabled(hasGroups && _selectedSpawnGroupIndex < groups.Count - 1);

            if (!hasGroups)
            {
                _spawnGroupKindField.SetValueWithoutNotify(string.Empty);
                _spawnGroupCountField.SetValueWithoutNotify(string.Empty);
                _spawnGroupIntervalSecondsField.SetValueWithoutNotify(string.Empty);
                _spawnGroupIntervalTicksLabel.text = "— Tick";
                _spawnGroupDelaySecondsField.SetValueWithoutNotify(string.Empty);
                _spawnGroupDelayTicksLabel.text = "— Tick";
                return;
            }

            LevelSpawnGroupData group = groups[_selectedSpawnGroupIndex];
            _spawnGroupKindField.SetValueWithoutNotify(
                group.EnemyKind == EnemyKind.Rusher ? "突进者" : "漂游者");
            _spawnGroupCountField.SetValueWithoutNotify(group.EnemyCount.ToString());
            _spawnGroupIntervalSecondsField.SetValueWithoutNotify(
                LevelWaveData.TicksToSeconds(group.SpawnIntervalTicks).ToString("0.0", CultureInfo.InvariantCulture));
            _spawnGroupIntervalTicksLabel.text = group.SpawnIntervalTicks + " Tick";
            _spawnGroupDelaySecondsField.SetValueWithoutNotify(
                LevelWaveData.TicksToSeconds(group.DelayAfterPreviousGroupTicks).ToString("0.0", CultureInfo.InvariantCulture));
            _spawnGroupDelayTicksLabel.text = group.DelayAfterPreviousGroupTicks + " Tick";
            _spawnGroupDelaySecondsField.SetEnabled(_selectedSpawnGroupIndex > 0);
        }

        private void RebuildIssues()
        {
            if (_issuesList == null)
                return;

            _issuesList.makeItem = () =>
            {
                var label = new Label();
                label.AddToClassList("issue-row");
                return label;
            };
            _issuesList.bindItem = (element, index) =>
            {
                if (_validation == null || index < 0 || index >= _validation.All.Count)
                    return;
                var label = (Label)element;
                LevelIssue issue = _validation.All[index];
                label.text = (issue.IsError ? "错误 " : "警告 ") + issue.Message;
                label.style.color = issue.IsError
                    ? new Color(0.95f, 0.5f, 0.35f, 1f)
                    : new Color(0.95f, 0.8f, 0.45f, 1f);
                label.style.whiteSpace = WhiteSpace.Normal;
                label.style.flexShrink = 1f;
                label.style.overflow = Overflow.Visible;
            };

            if (_validation == null)
            {
                _issuesList.itemsSource = null;
                _issuesList.style.display = DisplayStyle.None;
                _emptyIssuesLabel.text = "暂无验证结果";
                _emptyIssuesLabel.style.display = DisplayStyle.Flex;
                return;
            }

            _issuesList.itemsSource = _validation.All.ToList();
            bool hasIssues = _validation.All.Count > 0;
            _issuesList.style.display = hasIssues ? DisplayStyle.Flex : DisplayStyle.None;
            _emptyIssuesLabel.text = "暂无问题";
            _emptyIssuesLabel.style.display = hasIssues
                ? DisplayStyle.None
                : DisplayStyle.Flex;
            _issuesList.RefreshItems();
        }

        private void RefreshSelectionPanel()
        {
            if (_waveMode && _asset != null && _asset.ToData().Waves.Count > 0)
            {
                LevelWaveData wave = _asset.ToData().Waves[_selectedWaveIndex];
                string intervalText = wave.SpawnGroups.Count == 1
                    ? LevelWaveData.TicksToSeconds(wave.SpawnIntervalTicks).ToString("0.0", CultureInfo.InvariantCulture) + "s"
                    : wave.SpawnGroups.Count + " 批";
                _selectionLabel.text = $"选中第 {_selectedWaveIndex + 1} 波：等待 " +
                    $"{LevelWaveData.TicksToSeconds(wave.StartDelayTicks).ToString("0.0", CultureInfo.InvariantCulture)}s，" +
                    $"{wave.EnemyCount} 名敌人，{intervalText}";
                return;
            }

            if (_selectedSegment.HasValue)
            {
                _selectionLabel.text = $"选中路线段 {_selectedSegment.Value}";
                int ticks = 0;
                foreach (LevelWaitData wait in _asset.ToData().Waits)
                {
                    if (wait.SegmentIndex == _selectedSegment.Value)
                        ticks = wait.WaitTicks;
                }

                _waitTicksField.SetValueWithoutNotify(ticks.ToString());
                RefreshWaitSecondsLabel();
            }
            else if (_selectedCell.HasValue)
            {
                _selectionLabel.text = $"选中格子 ({_selectedCell.Value.X}, {_selectedCell.Value.Z})";
            }
            else
            {
                _selectionLabel.text = "未选中";
            }
        }

        private void RefreshWaitSecondsLabel()
        {
            if (_waitSecondsLabel == null)
                return;
            if (int.TryParse(_waitTicksField.value, out int ticks) && ticks > 0)
                _waitSecondsLabel.text = "≈ " + (ticks / 30.0).ToString("0.0", CultureInfo.InvariantCulture) + " 秒";
            else
                _waitSecondsLabel.text = "≈ — 秒";
        }

        private GridCoord FindTerrainCell(LevelTerrain terrain)
        {
            foreach (LevelCellData data in _asset.ToData().Cells)
            {
                if (data.Terrain == terrain)
                    return new GridCoord(data.X, data.Z);
            }

            return new GridCoord(-1, -1);
        }

        private static int IndexOfRoute(LevelDefinitionData data, GridCoord cell)
        {
            for (int i = 0; i < data.Route.Count; i++)
            {
                if (data.Route[i] == cell)
                    return i;
            }

            return -1;
        }

        private void AppendRouteNode(GridCoord cell)
        {
            var so = new SerializedObject(_asset);
            SerializedProperty route = so.FindProperty("route");
            int index = route.arraySize;
            route.arraySize++;
            SerializedProperty element = route.GetArrayElementAtIndex(index);
            element.FindPropertyRelative("x").intValue = cell.X;
            element.FindPropertyRelative("z").intValue = cell.Z;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(_asset);
        }

        private static int FindCellIndex(SerializedProperty cells, GridCoord cell)
        {
            for (int i = 0; i < cells.arraySize; i++)
            {
                SerializedProperty element = cells.GetArrayElementAtIndex(i);
                if (element.FindPropertyRelative("x").intValue == cell.X &&
                    element.FindPropertyRelative("z").intValue == cell.Z)
                    return i;
            }

            return -1;
        }

        private static Color TerrainColor(int terrain)
        {
            return terrain switch
            {
                (int)LevelTerrain.HighGround => HighGroundColor,
                (int)LevelTerrain.Blocked => BlockedColor,
                (int)LevelTerrain.Entry => EntryColor,
                (int)LevelTerrain.Goal => GoalColor,
                _ => GroundColor
            };
        }
    }
}
