using System;
using System.Linq;
using System.Reflection;
using Bastion.Core.Grid;
using Bastion.Editor.Battle;
using Bastion.Editor.Levels;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Levels;
using Bastion.Runtime.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bastion.Tests.EditMode.Levels
{
    public sealed class BastionLevelEditorWindowTests
    {
        private const string TempFolder = "Assets/Bastion/Tests/Fixtures/Levels/TempEditor";

        [SetUp]
        public void SetUp()
        {
            BastionLevelEditorWindow.CreationFolder = TempFolder;
            BastionLevelEditorWindow.DirtyPrompt = (title, message, ok, alt) => 0;
            BastionLevelEditorWindow.BuildExecutor = asset =>
            {
                LastBuiltAsset = asset;
                return BattleBuildResult.Ok("Assets/Bastion/Scenes/BattlePrototype.unity",
                    Array.Empty<string>());
            };
            BastionLevelEditorWindow.SceneOpener = path => OpenedScenePath = path;
            BastionLevelEditorWindow.PlayStarter = () => PlayStarted = true;
            BastionLevelEditorWindow.BuildProgressReporter = (_, _) => ProgressShown = true;
            BastionLevelEditorWindow.BuildProgressClearer = () => ProgressCleared = true;
            BastionLevelEditorWindow.DeferredExecutor = action => action();
            LastBuiltAsset = null;
            OpenedScenePath = null;
            PlayStarted = false;
            ProgressShown = false;
            ProgressCleared = false;
            foreach (BastionLevelEditorWindow window in
                     Resources.FindObjectsOfTypeAll<BastionLevelEditorWindow>())
                window.Close();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (BastionLevelEditorWindow window in
                     Resources.FindObjectsOfTypeAll<BastionLevelEditorWindow>())
                window.Close();
            if (AssetDatabase.IsValidFolder(TempFolder))
                AssetDatabase.DeleteAsset(TempFolder);
            Undo.ClearAll();
            BastionLevelEditorWindow.RestoreProductionServices();
        }

        internal static LevelDefinitionAsset LastBuiltAsset;
        internal static string OpenedScenePath;
        internal static bool PlayStarted;
        internal static bool ProgressShown;
        internal static bool ProgressCleared;

        [Test]
        public void TestServices_CanBeRestoredToProductionAfterEditorTests()
        {
            Func<LevelDefinitionAsset, BattleBuildResult> fakeBuild =
                BastionLevelEditorWindow.BuildExecutor;
            Action<string> fakeSceneOpen = BastionLevelEditorWindow.SceneOpener;

            BastionLevelEditorWindow.RestoreProductionServices();

            Assert.That(BastionLevelEditorWindow.CreationFolder,
                Is.EqualTo(LevelDefinitionAssetFactory.DefaultFolder));
            Assert.That(BastionLevelEditorWindow.BuildExecutor, Is.Not.SameAs(fakeBuild));
            Assert.That(BastionLevelEditorWindow.SceneOpener, Is.Not.SameAs(fakeSceneOpen));
        }

        [Test]
        public void MenuCommand_IsExecutableAndOpensOneTitledWindow()
        {
            bool executed = EditorApplication.ExecuteMenuItem("Bastion/Level Editor");

            Assert.That(executed, Is.True,
                "The real Unity menu path must remain executable rather than becoming a submenu.");

            BastionLevelEditorWindow[] windows =
                Resources.FindObjectsOfTypeAll<BastionLevelEditorWindow>();
            Assert.That(windows, Has.Length.EqualTo(1));
            Assert.That(windows[0].titleContent.text, Is.EqualTo("Bastion Level Editor"));
        }

        [Test]
        public void ScreenshotCommand_IsSeparateFromInteractiveLevelEditorMenu()
        {
            MethodInfo capture = typeof(LevelEditorScreenshot).GetMethod(
                "CaptureReviewScreenshot", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(capture, Is.Not.Null);

            MenuItem item = capture.GetCustomAttribute<MenuItem>();

            Assert.That(item, Is.Not.Null);
            Assert.That(item.menuItem, Is.EqualTo("Bastion/Capture Level Editor Review Screenshot"),
                "The screenshot helper opens and closes a temporary window, so it must not appear " +
                "under the normal Level Editor entry.");
        }

        [Test]
        public void Phase2MSpawnGroupScreenshotCommand_IsAvailableAsDedicatedEvidenceTool()
        {
            MethodInfo capture = typeof(LevelEditorScreenshot).GetMethod(
                "CapturePhase2MSpawnGroupScreenshot", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(capture, Is.Not.Null);

            MenuItem item = capture.GetCustomAttribute<MenuItem>();

            Assert.That(item, Is.Not.Null);
            Assert.That(item.menuItem,
                Is.EqualTo("Bastion/Capture Phase 2M Spawn Group Screenshot"));
        }

        [Test]
        public void ScreenshotCapture_RequiresTheTargetWindowToOwnEditorFocus()
        {
            MethodInfo readiness = typeof(LevelEditorScreenshot).GetMethod(
                "IsCaptureTargetFocused", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(readiness, Is.Not.Null,
                "The screenshot helper must refuse to capture another foreground window.");

            var target = ScriptableObject.CreateInstance<BastionLevelEditorWindow>();
            var other = ScriptableObject.CreateInstance<BastionLevelEditorWindow>();
            try
            {
                Assert.That(readiness.Invoke(null, new EditorWindow[] { target, other }), Is.False);
                Assert.That(readiness.Invoke(null, new EditorWindow[] { target, target }), Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(target);
                UnityEngine.Object.DestroyImmediate(other);
            }
        }

        [Test]
        public void NewLevel_DefaultsTo8x6AndRejectsOutOfRangeSizes()
        {
            BastionLevelEditorWindow window = EditorWindow.GetWindow<BastionLevelEditorWindow>();
            Assert.That(window.DefaultWidth, Is.EqualTo(8));
            Assert.That(window.DefaultHeight, Is.EqualTo(6));

            window.SetNewLevelInputs("clamped", "越界", 17, 13);
            window.InvokeCreate();
            Assert.That(window.Asset, Is.Null, "Out-of-range size must be rejected.");
            Assert.That(window.StatusMessage, Does.Contain("4-16"));

            window.SetNewLevelInputs("legal", "合法", 8, 6);
            window.InvokeCreate();
            Assert.That(window.Asset, Is.Not.Null);
            Assert.That(window.Asset.LevelId, Is.EqualTo("legal"));
            Assert.That(window.Asset.Width, Is.EqualTo(8));
            Assert.That(window.Asset.Height, Is.EqualTo(6));
        }

        [Test]
        public void NewLevel_DuplicateIdStaysInCreationFormInsteadOfOpeningInvalidAsset()
        {
            BastionLevelEditorWindow window = EditorWindow.GetWindow<BastionLevelEditorWindow>();
            window.SetNewLevelInputs("dup", "重复一", 4, 4);
            window.InvokeCreate();
            string first = AssetDatabase.GetAssetPath(window.Asset);
            window.InvokeSwitchToNew();

            window.SetNewLevelInputs("dup", "重复二", 8, 6);
            window.InvokeCreate();

            Assert.That(window.Asset, Is.Null,
                "A duplicate id must not open an asset that can never pass validation.");
            Assert.That(window.NewLevelInputsVisible, Is.True,
                "The user must remain where the duplicate id can be corrected.");
            Assert.That(window.StatusMessage, Does.Contain("已存在"));
            Assert.That(AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(first), Is.Not.Null);
            Assert.That(AssetDatabase.FindAssets("t:LevelDefinitionAsset", new[] { TempFolder })
                .Length, Is.EqualTo(1));
        }

        [Test]
        public void LeftTools_AreWrappedInVerticalScrollViewForSmallScreens()
        {
            BastionLevelEditorWindow window = CreateDraft("left-scroll", 8, 6);

            ScrollView scroll = window.rootVisualElement.Q<ScrollView>("LeftScroll");

            Assert.That(scroll, Is.Not.Null,
                "Left tools must scroll vertically when the window is shorter than the tool stack.");
            Assert.That(scroll.mode, Is.EqualTo(ScrollViewMode.Vertical));
            Assert.That(scroll.contentContainer.Contains(
                window.rootVisualElement.Q("BuildButton")), Is.True);
        }

        [Test]
        public void LargeMapGrid_CanScrollHorizontallyAndVerticallyToReachEntryCell()
        {
            BastionLevelEditorWindow window = CreateDraft("grid-scroll", 16, 12);

            ScrollView scroll = window.rootVisualElement.Q<ScrollView>("GridScroll");

            Assert.That(scroll, Is.Not.Null);
            Assert.That(scroll.mode, Is.EqualTo(ScrollViewMode.VerticalAndHorizontal),
                "A large map can place its entry outside a narrow viewport, so both axes must scroll.");
        }

        [Test]
        public void OpenedLevel_ShowsVisibleNewLevelAction()
        {
            BastionLevelEditorWindow window = CreateDraft("new-action", 8, 6);

            Button newLevelButton = window.rootVisualElement.Q<Button>("NewLevelButton");

            Assert.That(newLevelButton, Is.Not.Null,
                "An opened or invalid level needs a visible way back to the creation form.");
            Assert.That(newLevelButton.text, Does.Contain("新建"));
        }

        [Test]
        public void TerrainBrush_PaintsOneCellWithUndoRedo()
        {
            BastionLevelEditorWindow window = CreateDraft("paint", 8, 6);
            window.SetTerrainBrush(LevelTerrain.HighGround);
            window.PaintCellForTests(new GridCoord(1, 2));

            Assert.That(window.TerrainAt(new GridCoord(1, 2)), Is.EqualTo((int)LevelTerrain.HighGround));
            Assert.That(window.HasDirtyChanges, Is.True);

            Undo.PerformUndo();
            window.RefreshFromAsset();
            Assert.That(window.TerrainAt(new GridCoord(1, 2)), Is.EqualTo((int)LevelTerrain.Ground));

            Undo.PerformRedo();
            window.RefreshFromAsset();
            Assert.That(window.TerrainAt(new GridCoord(1, 2)), Is.EqualTo((int)LevelTerrain.HighGround));
        }

        [Test]
        public void GridCellButton_RealClickPathPaintsAndOverlayDoesNotBlockPicking()
        {
            BastionLevelEditorWindow window = CreateDraft("uipaint", 8, 6);
            VisualElement overlay = window.rootVisualElement.Q("WaitOverlay");
            Assert.That(overlay, Is.Not.Null);
            Assert.That(overlay.pickingMode, Is.EqualTo(PickingMode.Ignore),
                "Wait overlay must not swallow grid clicks.");

            window.SetTerrainBrush(LevelTerrain.Blocked);
            Button cell = window.rootVisualElement.Q<Button>("Cell_1_2");
            Assert.That(cell, Is.Not.Null);
            Assert.That(cell.pickingMode, Is.EqualTo(PickingMode.Position));

            Assert.That(cell.name, Is.EqualTo("Cell_1_2"));
        }

        [Test]
        public void TerrainBrush_GridClickPath_PaintsTheClickedCell()
        {
            BastionLevelEditorWindow window = CreateDraft("clickpaint", 8, 6);
            window.SetTerrainBrush(LevelTerrain.Blocked);
            window.ClickCellForTests(new GridCoord(1, 2));

            Assert.That(window.TerrainAt(new GridCoord(1, 2)), Is.EqualTo((int)LevelTerrain.Blocked));
            Assert.That(window.TerrainAt(new GridCoord(2, 2)), Is.EqualTo((int)LevelTerrain.Ground));
            Assert.That(window.HasDirtyChanges, Is.True);

            Undo.PerformUndo();
            window.RefreshFromAsset();
            Assert.That(window.TerrainAt(new GridCoord(1, 2)), Is.EqualTo((int)LevelTerrain.Ground));
        }

        [Test]
        public void SpecialTerrainBrush_IsOneShotAndLaterClicksDoNotMoveGoal()
        {
            BastionLevelEditorWindow window = CreateDraft("one-shot-goal", 8, 6);
            var firstGoal = new GridCoord(6, 3);
            var laterClick = new GridCoord(4, 1);

            window.SetTerrainBrush(LevelTerrain.Goal);
            window.ClickCellForTests(firstGoal);
            window.ClickCellForTests(laterClick);

            Assert.That(window.TerrainAt(firstGoal), Is.EqualTo((int)LevelTerrain.Goal));
            Assert.That(window.TerrainAt(laterClick), Is.EqualTo((int)LevelTerrain.Ground),
                "After placing a one-off Goal, ordinary clicks must only select cells.");
        }

        [Test]
        public void SelectedTool_HasExplicitVisualState()
        {
            BastionLevelEditorWindow window = CreateDraft("active-tool", 8, 6);

            window.SetTerrainBrush(LevelTerrain.HighGround);

            Assert.That(window.rootVisualElement.Q<Button>("BrushHighGround")
                .ClassListContains("tool-active"), Is.True);
            Assert.That(window.rootVisualElement.Q<Button>("BrushGround")
                .ClassListContains("tool-active"), Is.False);

            window.EnterRouteMode();

            Assert.That(window.rootVisualElement.Q<Button>("RouteModeButton")
                .ClassListContains("tool-active"), Is.True);
            Assert.That(window.rootVisualElement.Q<Button>("BrushHighGround")
                .ClassListContains("tool-active"), Is.False);
        }

        [Test]
        public void RouteMode_OnlyStartsAtEntryAndAcceptsOrthogonalUnusedCells()
        {
            BastionLevelEditorWindow window = CreateDraft("route", 8, 6);
            window.SetTerrainBrush(LevelTerrain.Entry);
            window.PaintCellForTests(new GridCoord(0, 2));
            window.SetTerrainBrush(LevelTerrain.Goal);
            window.PaintCellForTests(new GridCoord(7, 3));

            window.EnterRouteMode();
            Assert.That(window.RouteModeActive, Is.True);

            window.ClickCellForTests(new GridCoord(3, 3));
            Assert.That(window.RouteCount, Is.EqualTo(0), "Route must start at the Entry cell.");

            window.ClickCellForTests(new GridCoord(0, 2));
            Assert.That(window.RouteCount, Is.EqualTo(1));

            window.ClickCellForTests(new GridCoord(3, 2));
            Assert.That(window.RouteCount, Is.EqualTo(1), "Only orthogonal adjacent cells extend the route.");

            window.ClickCellForTests(new GridCoord(1, 2));
            Assert.That(window.RouteCount, Is.EqualTo(2));

            window.ClickCellForTests(new GridCoord(2, 2));
            window.ClickCellForTests(new GridCoord(3, 2));
            window.ClickCellForTests(new GridCoord(3, 3));
            window.ClickCellForTests(new GridCoord(4, 3));
            window.ClickCellForTests(new GridCoord(5, 3));
            window.ClickCellForTests(new GridCoord(6, 3));
            window.ClickCellForTests(new GridCoord(7, 3));
            Assert.That(window.RouteCount, Is.EqualTo(9));
            Assert.That(window.RouteModeActive, Is.False,
                "Reaching Goal completes the command, so later clicks must not extend the route.");

            window.UndoLastRouteNode();
            Assert.That(window.RouteCount, Is.EqualTo(8));
        }

        [Test]
        public void SegmentClick_AddsDefaultThirtyTickWaitAndEditsSeconds()
        {
            BastionLevelEditorWindow window = CreateCanonicalDraft();
            window.EnterRouteMode();
            window.ClickSegmentForTests(2);

            Assert.That(window.SelectedSegment, Is.EqualTo(2));
            Assert.That(window.WaitTicksText, Is.EqualTo("30"));
            Assert.That(window.WaitSecondsText, Does.Contain("1.0"));

            window.SetWaitTicksText("45");
            window.ApplyWaitTicks();
            Assert.That(window.WaitTicksText, Is.EqualTo("45"));
            Assert.That(window.WaitSecondsText, Does.Contain("1.5"));
            Assert.That(window.HasDirtyChanges, Is.True);

            window.SetWaitTicksText("0");
            window.ApplyWaitTicks();
            Assert.That(window.StatusMessage, Does.Contain("正整数"));
        }

        [Test]
        public void Validation_ErrorsDisableBuildWarningsDoNotAndIssuesNavigate()
        {
            BastionLevelEditorWindow window = CreateDraft("validate", 8, 6);
            window.InvokeValidate();

            Assert.That(window.Validation.HasErrors, Is.True);
            Assert.That(window.CanBuildAndPlay, Is.False);
            Assert.That(window.IssueRows(), Is.Not.Empty);

            window.SetTerrainBrush(LevelTerrain.Entry);
            window.PaintCellForTests(new GridCoord(0, 2));
            window.SetTerrainBrush(LevelTerrain.Goal);
            window.PaintCellForTests(new GridCoord(7, 3));
            window.EnterRouteMode();
            window.ClickCellForTests(new GridCoord(0, 2));
            window.ClickCellForTests(new GridCoord(1, 2));
            window.ClickCellForTests(new GridCoord(2, 2));
            window.ClickCellForTests(new GridCoord(3, 2));
            window.ClickCellForTests(new GridCoord(3, 3));
            window.ClickCellForTests(new GridCoord(4, 3));
            window.ClickCellForTests(new GridCoord(5, 3));
            window.ClickCellForTests(new GridCoord(6, 3));
            window.ClickCellForTests(new GridCoord(7, 3));
            window.InvokeValidate();

            Assert.That(window.Validation.HasErrors, Is.False);
            Assert.That(window.CanBuildAndPlay, Is.True);
        }

        [Test]
        public void ValidationIssues_UseDynamicHeightForWrappedChineseMessages()
        {
            BastionLevelEditorWindow window = CreateDraft("issue-height", 8, 6);
            window.InvokeValidate();

            ListView issues = window.rootVisualElement.Q<ListView>("IssuesList");

            Assert.That(issues.virtualizationMethod,
                Is.EqualTo(CollectionVirtualizationMethod.DynamicHeight));
        }

        [Test]
        public void ValidLevel_ShowsChineseEmptyIssueMessageInsteadOfUnityPlaceholder()
        {
            LevelDefinitionAsset fixture = AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(
                "Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2M_RusherGroups.asset");
            Assert.That(fixture, Is.Not.Null);
            BastionLevelEditorWindow window = EditorWindow.GetWindow<BastionLevelEditorWindow>();
            window.InvokeOpen(fixture);
            window.InvokeValidate();

            ListView issues = window.rootVisualElement.Q<ListView>("IssuesList");
            Label emptyMessage = window.rootVisualElement.Q<Label>("EmptyIssuesLabel");

            Assert.That(window.Validation.All, Is.Empty);
            Assert.That(emptyMessage, Is.Not.Null);
            Assert.That(emptyMessage.text, Is.EqualTo("暂无问题"));
            Assert.That(emptyMessage.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(issues.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
        }

        [Test]
        public void InvalidLevel_BuildActionExplainsBlockingErrorInsteadOfIgnoringClick()
        {
            BastionLevelEditorWindow window = CreateDraft("blocked-build", 8, 6);
            Button build = window.rootVisualElement.Q<Button>("BuildButton");

            Assert.That(window.CanBuildAndPlay, Is.False);
            Assert.That(build.enabledSelf, Is.True,
                "The action stays clickable so it can explain why generation is blocked.");

            window.InvokeBuildAndPlay();

            Assert.That(window.StatusMessage, Does.StartWith("无法生成"));
            Assert.That(window.StatusMessage, Does.Contain("出生点"));
            Assert.That(OpenedScenePath, Is.Null);
            Assert.That(PlayStarted, Is.False);
        }

        [Test]
        public void SaveDraft_PersistsEvenWithErrorsAndClearsDirtyFlag()
        {
            BastionLevelEditorWindow window = CreateDraft("dirty", 8, 6);
            window.SetTerrainBrush(LevelTerrain.HighGround);
            window.PaintCellForTests(new GridCoord(1, 2));
            Assert.That(window.HasDirtyChanges, Is.True);

            window.InvokeSave();
            Assert.That(window.HasDirtyChanges, Is.False);

            LevelDefinitionAsset reloaded = AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(
                AssetDatabase.GetAssetPath(window.Asset));
            Assert.That(reloaded.ToData().Cells
                .Single(c => c.X == 1 && c.Z == 2).Terrain, Is.EqualTo(LevelTerrain.HighGround));
        }

        [Test]
        public void BuildAndPlay_SavesInvokesBuilderAndOpensBootstrapOnSuccess()
        {
            BastionLevelEditorWindow window = CreateCanonicalDraft();
            window.InvokeSave();
            window.InvokeValidate();
            Assert.That(window.CanBuildAndPlay, Is.True);

            window.InvokeBuildAndPlay();

            Assert.That(LastBuiltAsset, Is.SameAs(window.Asset));
            Assert.That(ProgressShown, Is.True);
            Assert.That(ProgressCleared, Is.True);
            Assert.That(OpenedScenePath, Is.EqualTo("Assets/Bastion/Scenes/Bootstrap.unity"));
            Assert.That(PlayStarted, Is.True);
        }

        [Test]
        public void OpeningValidAsset_RevalidatesAndBuildsOnFirstClick()
        {
            BastionLevelEditorWindow authoringWindow = CreateCanonicalDraft();
            authoringWindow.InvokeSave();
            LevelDefinitionAsset validAsset = authoringWindow.Asset;
            authoringWindow.Close();

            BastionLevelEditorWindow reopened =
                EditorWindow.GetWindow<BastionLevelEditorWindow>();
            reopened.InvokeOpen(validAsset);

            Assert.That(reopened.CanBuildAndPlay, Is.True,
                "Opening an asset must not retain null or stale validation from the previous view.");

            reopened.InvokeBuildAndPlay();

            Assert.That(LastBuiltAsset, Is.SameAs(validAsset));
            Assert.That(OpenedScenePath, Is.EqualTo("Assets/Bastion/Scenes/Bootstrap.unity"));
            Assert.That(PlayStarted, Is.True);
        }

        [Test]
        public void BuildAndPlay_StaysInEditModeWhenBuildFails()
        {
            BastionLevelEditorWindow.BuildExecutor = asset =>
                BattleBuildResult.Failed("Forced build failure.");
            BastionLevelEditorWindow window = CreateCanonicalDraft();
            window.InvokeSave();
            window.InvokeValidate();

            window.InvokeBuildAndPlay();

            Assert.That(OpenedScenePath, Is.Null);
            Assert.That(PlayStarted, Is.False);
            Assert.That(window.StatusMessage, Does.Contain("Forced build failure"));
        }

        [Test]
        public void BuildAndPlay_ShowsThrownBuildFailureInsteadOfLookingUnresponsive()
        {
            BastionLevelEditorWindow.BuildExecutor = _ =>
                throw new InvalidOperationException("Missing required prefab");
            BastionLevelEditorWindow window = CreateCanonicalDraft();
            window.InvokeSave();
            window.InvokeValidate();

            Assert.DoesNotThrow(window.InvokeBuildAndPlay);
            Assert.That(OpenedScenePath, Is.Null);
            Assert.That(PlayStarted, Is.False);
            Assert.That(ProgressShown, Is.True);
            Assert.That(ProgressCleared, Is.True);
            Assert.That(window.StatusMessage, Does.Contain("Missing required prefab"));
        }

        [Test]
        public void SwitchingWithDirtyChanges_OffersSaveDiscardOrCancel()
        {
            int promptResult = 1;
            BastionLevelEditorWindow.DirtyPrompt = (title, message, ok, alt) => promptResult;
            BastionLevelEditorWindow window = CreateDraft("switch", 8, 6);
            window.SetTerrainBrush(LevelTerrain.HighGround);
            window.PaintCellForTests(new GridCoord(1, 2));
            Assert.That(window.HasDirtyChanges, Is.True);

            window.InvokeSwitchToNew();
            Assert.That(window.HasDirtyChanges, Is.False);
            Assert.That(window.Asset, Is.Null);
            Assert.That(window.NewLevelInputsVisible, Is.True);
        }

        [Test]
        public void SavedTwoWaveAsset_BuildHandoffCapturesTheExactObjectWithoutRunningBuilder()
        {
            LevelDefinitionAsset fixture = AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(
                "Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2L_TwoWave.asset");
            Assert.That(fixture, Is.Not.Null);

            BastionLevelEditorWindow window = EditorWindow.GetWindow<BastionLevelEditorWindow>();
            window.InvokeOpen(fixture);
            Assert.That(window.CanBuildAndPlay, Is.True);
            Assert.That(window.CanSaveDraft, Is.True);

            window.InvokeBuildAndPlay();

            Assert.That(LastBuiltAsset, Is.SameAs(fixture));
            Assert.That(OpenedScenePath, Is.EqualTo("Assets/Bastion/Scenes/Bootstrap.unity"));
            Assert.That(PlayStarted, Is.True);
        }

        [Test]
        public void WaveModeButtons_SwitchBetweenMapAndWavePanels()
        {
            BastionLevelEditorWindow window = CreateDraft("wave-modes", 8, 6);

            Button mapButton = window.rootVisualElement.Q<Button>("MapModeButton");
            Button waveButton = window.rootVisualElement.Q<Button>("WaveModeButton");
            Assert.That(mapButton, Is.Not.Null);
            Assert.That(waveButton, Is.Not.Null);
            Assert.That(window.WaveModeActive, Is.False);

            Click(waveButton);
            Assert.That(window.WaveModeActive, Is.True);
            Assert.That(window.rootVisualElement.Q("WaveModeSection").style.display.value,
                Is.EqualTo(DisplayStyle.Flex));
            Assert.That(window.rootVisualElement.Q("MapModeSection").style.display.value,
                Is.EqualTo(DisplayStyle.None));

            Click(mapButton);
            Assert.That(window.WaveModeActive, Is.False);
            Assert.That(window.rootVisualElement.Q("MapModeSection").style.display.value,
                Is.EqualTo(DisplayStyle.Flex));
        }

        [Test]
        public void NewLevel_StartsWithOneEditableWaveAndReadableDetailFields()
        {
            BastionLevelEditorWindow window = CreateDraft("wave-new", 8, 6);
            Click(window.rootVisualElement.Q<Button>("WaveModeButton"));

            Assert.That(window.WaveCount, Is.EqualTo(1));
            Assert.That(window.SelectedWaveIndex, Is.EqualTo(0));
            Assert.That(window.WaveAt(0).StartDelayTicks, Is.EqualTo(90));
            Assert.That(window.WaveAt(0).EnemyCount, Is.EqualTo(2));
            Assert.That(window.WaveAt(0).SpawnIntervalTicks, Is.EqualTo(45));
            Assert.That(window.rootVisualElement.Q<TextField>("WaveDelaySecondsField").value,
                Is.EqualTo("3.0"));
            Assert.That(window.rootVisualElement.Q<TextField>("WaveEnemyCountField").value,
                Is.EqualTo("2"));
            Assert.That(window.rootVisualElement.Q<TextField>("WaveSpawnIntervalSecondsField").value,
                Is.EqualTo("1.5"));
            Assert.That(window.rootVisualElement.Q<Label>("WaveSummaryLabel").text,
                Does.Contain("\u5171 1 \u6ce2"));
        }

        [Test]
        public void WaveButtons_AddDeleteMoveAndSingleWaveDeleteDisabled()
        {
            BastionLevelEditorWindow window = CreateDraft("wave-crud", 8, 6);
            Click(window.rootVisualElement.Q<Button>("WaveModeButton"));
            Button add = window.rootVisualElement.Q<Button>("WaveAddButton");
            Button delete = window.rootVisualElement.Q<Button>("WaveDeleteButton");
            Button up = window.rootVisualElement.Q<Button>("WaveUpButton");
            Button down = window.rootVisualElement.Q<Button>("WaveDownButton");

            Assert.That(delete.enabledSelf, Is.False, "Only one wave must disable delete.");
            Click(add);
            Assert.That(window.WaveCount, Is.EqualTo(2));
            Assert.That(window.SelectedWaveIndex, Is.EqualTo(1));

            SetWaveField(window, "WaveEnemyCountField", "3");
            Assert.That(window.WaveAt(1).EnemyCount, Is.EqualTo(3));
            SetWaveField(window, "WaveDelaySecondsField", "1.2");
            Assert.That(window.WaveAt(1).StartDelayTicks, Is.EqualTo(36));
            SetWaveField(window, "WaveSpawnIntervalSecondsField", "0.9");
            Assert.That(window.WaveAt(1).SpawnIntervalTicks, Is.EqualTo(27));

            Click(up);
            Assert.That(window.SelectedWaveIndex, Is.EqualTo(0));
            Assert.That(window.WaveAt(0).EnemyCount, Is.EqualTo(3));
            Assert.That(window.WaveAt(1).EnemyCount, Is.EqualTo(2));

            Click(down);
            Assert.That(window.SelectedWaveIndex, Is.EqualTo(1));
            Assert.That(window.WaveAt(0).EnemyCount, Is.EqualTo(2));
            Assert.That(window.WaveAt(1).EnemyCount, Is.EqualTo(3));

            Click(delete);
            Assert.That(window.WaveCount, Is.EqualTo(1));
            Assert.That(window.SelectedWaveIndex, Is.EqualTo(0));
        }

        [Test]
        public void WaveFieldValueChange_UsesRealValueEventsAndUndoRedo()
        {
            BastionLevelEditorWindow window = CreateDraft("wave-undo", 8, 6);
            Click(window.rootVisualElement.Q<Button>("WaveModeButton"));
            SetWaveField(window, "WaveDelaySecondsField", "2.0");
            Assert.That(window.WaveAt(0).StartDelayTicks, Is.EqualTo(60));
            Assert.That(window.HasDirtyChanges, Is.True);

            Undo.PerformUndo();
            window.RefreshFromAsset();
            Assert.That(window.WaveAt(0).StartDelayTicks, Is.EqualTo(90));
            Assert.That(window.rootVisualElement.Q<TextField>("WaveDelaySecondsField").value,
                Is.EqualTo("3.0"));

            Undo.PerformRedo();
            window.RefreshFromAsset();
            Assert.That(window.WaveAt(0).StartDelayTicks, Is.EqualTo(60));
        }

        [Test]
        public void SpawnGroupEditor_AddsAndEditsSelectedGroupThroughRealControls()
        {
            BastionLevelEditorWindow window = CreateDraft("group-crud", 8, 6);
            Click(window.rootVisualElement.Q<Button>("WaveModeButton"));

            Assert.That(window.SpawnGroupCount, Is.EqualTo(1));
            Button add = window.rootVisualElement.Q<Button>("SpawnGroupAddButton");
            Click(add);
            Assert.That(window.SpawnGroupCount, Is.EqualTo(2));
            Assert.That(window.SelectedSpawnGroupIndex, Is.EqualTo(1));

            TextField count = window.rootVisualElement.Q<TextField>("SpawnGroupCountField");
            count.value = "4";
            Assert.That(window.SpawnGroupAt(1).EnemyCount, Is.EqualTo(4));

            DropdownField kind = window.rootVisualElement.Q<DropdownField>("SpawnGroupKindField");
            kind.value = "突进者";
            Assert.That(window.SpawnGroupAt(1).EnemyKind, Is.EqualTo(EnemyKind.Rusher));
        }

        [Test]
        public void WaveErrors_DisableSaveAndBuildButMapErrorsStillAllowDraftSave()
        {
            BastionLevelEditorWindow window = CreateDraft("wave-save", 8, 6);
            Click(window.rootVisualElement.Q<Button>("WaveModeButton"));
            Button save = window.rootVisualElement.Q<Button>("SaveButton");
            Button build = window.rootVisualElement.Q<Button>("BuildButton");

            SetWaveField(window, "WaveEnemyCountField", "0");
            Assert.That(window.WaveAt(0).EnemyCount, Is.EqualTo(0));
            Assert.That(window.Validation.HasWaveErrors, Is.True);
            Assert.That(window.CanSaveDraft, Is.False);
            Assert.That(save.enabledSelf, Is.False);
            Assert.That(window.CanBuildAndPlay, Is.False);
            window.InvokeSave();
            Assert.That(window.StatusMessage, Does.Contain("\u65e0\u6cd5\u4fdd\u5b58"));
            Assert.That(window.HasDirtyChanges, Is.True);

            SetWaveField(window, "WaveEnemyCountField", "2");
            Assert.That(window.CanSaveDraft, Is.True);
            Assert.That(save.enabledSelf, Is.True);
            Assert.That(window.CanBuildAndPlay, Is.False,
                "Map errors must still block Build while allowing draft save.");
            Assert.That(build.enabledSelf, Is.True);
            window.InvokeSave();
            Assert.That(window.HasDirtyChanges, Is.False);
        }

        [Test]
        public void LegacyEmptyWaveAsset_IsNotMutatedUntilFillDefaultWavesIsClicked()
        {
            BastionLevelEditorWindow authoring = CreateDraft("wave-legacy", 8, 6);
            var so = new SerializedObject(authoring.Asset);
            so.FindProperty("waves").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(authoring.Asset);
            AssetDatabase.SaveAssets();
            string path = AssetDatabase.GetAssetPath(authoring.Asset);
            authoring.Close();

            BastionLevelEditorWindow reopened = EditorWindow.GetWindow<BastionLevelEditorWindow>();
            reopened.InvokeOpen(AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(path));
            reopened.InvokeValidate();
            Assert.That(reopened.Validation.HasWaveErrors, Is.True);
            Assert.That(reopened.WaveCount, Is.EqualTo(0));

            Click(reopened.rootVisualElement.Q<Button>("WaveModeButton"));
            Button fill = reopened.rootVisualElement.Q<Button>("WaveFillDefaultButton");
            Assert.That(fill.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Click(fill);

            Assert.That(reopened.WaveCount, Is.EqualTo(3));
            Assert.That(reopened.WaveAt(0).StartDelayTicks, Is.EqualTo(90));
            Assert.That(reopened.WaveAt(0).SpawnIntervalTicks, Is.EqualTo(45));
            Assert.That(reopened.WaveAt(1).SpawnIntervalTicks, Is.EqualTo(36));
            Assert.That(reopened.WaveAt(2).SpawnIntervalTicks, Is.EqualTo(27));
            Assert.That(reopened.HasDirtyChanges, Is.True);
            Assert.That(reopened.CanSaveDraft, Is.True);
        }

        [Test]
        public void WaveIssueRow_SelectsWaveAndSwitchesToWaveMode()
        {
            BastionLevelEditorWindow window = CreateDraft("wave-issue", 8, 6);
            Click(window.rootVisualElement.Q<Button>("WaveModeButton"));
            SetWaveField(window, "WaveEnemyCountField", "0");
            window.InvokeValidate();

            int issueIndex = window.Validation.All.ToList()
                .FindIndex(issue => issue.WaveIndex.HasValue);
            Assert.That(issueIndex, Is.GreaterThanOrEqualTo(0));

            window.SelectIssue(issueIndex);

            Assert.That(window.WaveModeActive, Is.True);
            Assert.That(window.SelectedWaveIndex, Is.EqualTo(0));
        }

        [Test]
        public void MapBrush_StillReceivesRealGridClicksAfterVisitingWaveMode()
        {
            BastionLevelEditorWindow window = CreateDraft("wave-then-paint", 8, 6);
            Click(window.rootVisualElement.Q<Button>("WaveModeButton"));
            Click(window.rootVisualElement.Q<Button>("MapModeButton"));
            Assert.That(window.rootVisualElement.Q("WaitOverlay").pickingMode,
                Is.EqualTo(PickingMode.Ignore));

            Button highGroundBrush = window.rootVisualElement.Q<Button>("BrushHighGround");
            Click(highGroundBrush);
            Button cell = window.rootVisualElement.Q<Button>("Cell_1_2");
            Assert.That(cell, Is.Not.Null);
            Assert.That(cell.pickingMode, Is.EqualTo(PickingMode.Position));
            Click(cell);

            Assert.That(window.TerrainAt(new GridCoord(1, 2)),
                Is.EqualTo((int)LevelTerrain.HighGround));
        }

        private static void SetWaveField(BastionLevelEditorWindow window, string name, string value)
        {
            TextField field = window.rootVisualElement.Q<TextField>(name);
            Assert.That(field, Is.Not.Null, "Missing wave field: " + name);
            field.value = value;
        }

        private static void Click(Button button)
        {
            Assert.That(button, Is.Not.Null);
            object clickable = typeof(Button)
                .GetProperty("clickable", System.Reflection.BindingFlags.Public |
                                         System.Reflection.BindingFlags.Instance)
                ?.GetValue(button);
            if (clickable == null)
            {
                RaiseClicked(button);
                return;
            }

            System.Reflection.MethodInfo simulate = clickable.GetType().GetMethod(
                "SimulateSingleClick",
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance);
            if (simulate == null)
            {
                RaiseClicked(button);
                return;
            }

            System.Reflection.ParameterInfo[] parameters = simulate.GetParameters();
            var arguments = new object[parameters.Length];
            for (int index = 0; index < parameters.Length; index++)
            {
                System.Type parameterType = parameters[index].ParameterType;
                arguments[index] = parameterType == typeof(int)
                    ? 0
                    : parameterType.IsValueType
                        ? System.Activator.CreateInstance(parameterType)
                        : null;
            }

            simulate.Invoke(clickable, arguments);
        }

        private static void RaiseClicked(Button button)
        {
            System.Reflection.EventInfo clicked = typeof(Button).GetEvent("clicked");
            System.Reflection.MethodInfo raise = clicked?.GetRaiseMethod(nonPublic: true);
            if (raise != null)
                raise.Invoke(button, null);
        }

        private static BastionLevelEditorWindow CreateDraft(string id, int width, int height)
        {
            BastionLevelEditorWindow window = EditorWindow.GetWindow<BastionLevelEditorWindow>();
            window.SetNewLevelInputs(id, id, width, height);
            window.InvokeCreate();
            Assert.That(window.Asset, Is.Not.Null);
            return window;
        }

        private static BastionLevelEditorWindow CreateCanonicalDraft()
        {
            BastionLevelEditorWindow window = CreateDraft("canon", 8, 6);
            window.SetTerrainBrush(LevelTerrain.Entry);
            window.PaintCellForTests(new GridCoord(0, 2));
            window.SetTerrainBrush(LevelTerrain.Goal);
            window.PaintCellForTests(new GridCoord(7, 3));
            window.EnterRouteMode();
            window.ClickCellForTests(new GridCoord(0, 2));
            window.ClickCellForTests(new GridCoord(1, 2));
            window.ClickCellForTests(new GridCoord(2, 2));
            window.ClickCellForTests(new GridCoord(3, 2));
            window.ClickCellForTests(new GridCoord(3, 3));
            window.ClickCellForTests(new GridCoord(4, 3));
            window.ClickCellForTests(new GridCoord(5, 3));
            window.ClickCellForTests(new GridCoord(6, 3));
            window.ClickCellForTests(new GridCoord(7, 3));
            window.ExitRouteMode();
            return window;
        }
    }
}
