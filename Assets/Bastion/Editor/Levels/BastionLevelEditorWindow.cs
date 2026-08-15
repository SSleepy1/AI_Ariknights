using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Bastion.Core.Grid;
using Bastion.Editor.Battle;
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
        private const int CellPixel = 34;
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
        private ListView _issuesList;
        private Button _buildButton;
        private Button _routeModeButton;

        private LevelDefinitionAsset _asset;
        private LevelValidationResult _validation;
        private bool _routeMode;
        private GridCoord? _selectedCell;
        private int? _selectedSegment;
        private LevelTerrain _brush = LevelTerrain.Ground;
        private bool _dirty;
        private string _status = string.Empty;

        internal LevelDefinitionAsset Asset => _asset;
        internal bool HasDirtyChanges => _dirty;
        internal LevelValidationResult Validation => _validation;
        internal bool RouteModeActive => _routeMode;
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
            _issuesList = rootVisualElement.Q<ListView>("IssuesList");
            _issuesList.fixedItemHeight = 26f;
            _waitOverlay.pickingMode = PickingMode.Ignore;
            _buildButton = rootVisualElement.Q<Button>("BuildButton");
            _routeModeButton = rootVisualElement.Q<Button>("RouteModeButton");

            _newIdField.value = "level-1";
            _newNameField.value = "新关卡";
            _newWidthField.value = DefaultWidth.ToString();
            _newHeightField.value = DefaultHeight.ToString();

            rootVisualElement.Q<Button>("CreateButton").clicked += InvokeCreate;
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
            _routeMode = false;
            _dirty = false;
            RefreshAll();
        }

        internal void InvokeSave()
        {
            if (_asset == null)
            {
                SetStatus("没有打开的关卡。");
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

            Undo.RecordObject(_asset, "Paint terrain");
            var so = new SerializedObject(_asset);
            SerializedProperty cells = so.FindProperty("cells");
            int index = FindCellIndex(cells, cell);
            if (index < 0)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                return;
            }

            if (_brush == LevelTerrain.Entry || _brush == LevelTerrain.Goal)
                ClearPreviousSpecialTerrain(cells, _brush);
            cells.GetArrayElementAtIndex(index).FindPropertyRelative("terrain").intValue =
                (int)_brush;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(_asset);
            _selectedCell = cell;
            MarkDirtyAndRefresh();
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

        internal void EnterRouteMode() { _routeMode = true; RefreshAll(); }
        internal void ExitRouteMode() { _routeMode = false; RefreshAll(); }

        private void ToggleRouteMode()
        {
            _routeMode = !_routeMode;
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
            MarkDirtyAndRefresh();
            if (cell == FindTerrainCell(LevelTerrain.Goal))
                SetStatus("路线已到达终点。");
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
            if (issue.SegmentIndex.HasValue)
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
            if (!CanBuildAndPlay)
            {
                SetStatus("存在验证错误，生成并试玩不可用。");
                return;
            }

            InvokeSave();
            BattleBuildResult result = BuildExecutor(_asset);
            if (!result.Success)
            {
                SetStatus("生成失败：" + result.Message);
                return;
            }

            SetStatus("生成成功" +
                (result.Warnings.Length > 0 ? "，警告：" + string.Join("；", result.Warnings) : "") +
                "。正在打开试玩场景…");
            SceneOpener(BootstrapPath);
            PlayStarter();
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
            _buildButton.SetEnabled(CanBuildAndPlay);
            _routeModeButton.text = _routeMode ? "退出路线模式" : "绘制路线";
            _segmentPanel.style.display = _selectedSegment.HasValue
                ? DisplayStyle.Flex
                : DisplayStyle.None;

            if (_asset == null)
            {
                _assetNameLabel.text = "—";
                _sizeLabel.text = "尺寸 —";
                _gridCells.Clear();
                _waitOverlay.Clear();
                _issuesList.itemsSource = null;
                _selectionLabel.text = "未选中";
                _newLevelSection.style.display = DisplayStyle.Flex;
                return;
            }

            _newLevelSection.style.display = DisplayStyle.None;
            _assetNameLabel.text = $"{_asset.DisplayName}（{_asset.LevelId}）";
            _sizeLabel.text = $"尺寸 {_asset.Width} × {_asset.Height}";
            RebuildGrid();
            RebuildIssues();
            RefreshSelectionPanel();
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

        private void RebuildIssues()
        {
            if (_issuesList == null)
                return;

            _issuesList.makeItem = () => new Label();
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
            };

            if (_validation == null)
            {
                _issuesList.itemsSource = null;
                return;
            }

            _issuesList.itemsSource = _validation.All.ToList();
            _issuesList.RefreshItems();
        }

        private void RefreshSelectionPanel()
        {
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
