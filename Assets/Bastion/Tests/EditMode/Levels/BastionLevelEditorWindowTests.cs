using System;
using System.Linq;
using System.Reflection;
using Bastion.Core.Grid;
using Bastion.Editor.Battle;
using Bastion.Editor.Levels;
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
            LastBuiltAsset = null;
            OpenedScenePath = null;
            PlayStarted = false;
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
        }

        internal static LevelDefinitionAsset LastBuiltAsset;
        internal static string OpenedScenePath;
        internal static bool PlayStarted;

        [Test]
        public void MenuCommand_OpensOneTitledWindow()
        {
            System.Reflection.MethodInfo open = typeof(BastionLevelEditorWindow).GetMethod(
                "OpenWindow", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.That(open, Is.Not.Null);
            MenuItem item = open.GetCustomAttribute<MenuItem>();
            Assert.That(item, Is.Not.Null);
            Assert.That(item.menuItem, Is.EqualTo("Bastion/Level Editor"));

            BastionLevelEditorWindow window = EditorWindow.GetWindow<BastionLevelEditorWindow>();
            Assert.That(window, Is.Not.Null);
            Assert.That(window.titleContent.text, Is.EqualTo("Bastion Level Editor"));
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
        public void NewLevel_CreatesUniqueAssetAndReadOnlySize()
        {
            BastionLevelEditorWindow window = EditorWindow.GetWindow<BastionLevelEditorWindow>();
            window.SetNewLevelInputs("dup", "重复一", 4, 4);
            window.InvokeCreate();
            string first = AssetDatabase.GetAssetPath(window.Asset);
            window.SetNewLevelInputs("dup", "重复二", 8, 6);
            window.InvokeCreate();
            string second = AssetDatabase.GetAssetPath(window.Asset);
            Assert.That(second, Is.Not.EqualTo(first));
            Assert.That(window.Asset.Width, Is.EqualTo(8));
            Assert.That(window.Asset.Height, Is.EqualTo(6));
            Assert.That(window.SizeLabelText, Does.Contain("8"));
            Assert.That(window.SizeLabelText, Does.Contain("6"));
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
