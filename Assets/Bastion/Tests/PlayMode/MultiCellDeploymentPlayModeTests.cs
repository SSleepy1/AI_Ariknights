using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Pathing;
using Bastion.Runtime.Battle;
using Bastion.Runtime.Bootstrap;
using Bastion.Runtime.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Bastion.Tests.PlayMode
{
    public sealed class MultiCellDeploymentPlayModeTests
    {
        [Test]
        public void BeginPlacement_ShowsExactlyFortyTwoHintsAndNoSelection()
        {
            using (InputFixture fixture = CreateInputFixture())
            {
                Assert.That(fixture.Input.IsConfigured, Is.True);
                fixture.Input.BeginPlacement();

                int activeHints = 0;
                foreach (GameObject hint in fixture.Hints)
                    if (hint.activeSelf) activeHints++;
                Assert.That(activeHints, Is.EqualTo(42));
                Assert.That(fixture.Surface.gameObject.activeSelf, Is.True);
                Assert.That(fixture.Highlight.activeSelf, Is.False);
                foreach (Button direction in fixture.Directions)
                    Assert.That(direction.gameObject.activeSelf, Is.False);
            }
        }

        [Test]
        public void PointerClick_SelectsLegalCellAndReplacesTemporarySelection()
        {
            using (InputFixture fixture = CreateInputFixture())
            {
                fixture.Input.BeginPlacement();
                Assert.That(fixture.Input.TrySelectScreenPosition(
                    ScreenCenter(fixture.Camera, fixture.Session, new GridCoord(1, 1))), Is.True);
                Assert.That(fixture.Highlight.activeSelf, Is.True);
                foreach (Button direction in fixture.Directions)
                    Assert.That(direction.gameObject.activeSelf, Is.True);
                Assert.That(fixture.Selection.position,
                    Is.EqualTo(WorldCenter(fixture.Session, fixture.Selection.position.y, new GridCoord(1, 1))));

                Assert.That(fixture.Input.TrySelectScreenPosition(
                    ScreenCenter(fixture.Camera, fixture.Session, new GridCoord(6, 3))), Is.True);
                Assert.That(fixture.Selection.position,
                    Is.EqualTo(WorldCenter(fixture.Session, fixture.Selection.position.y, new GridCoord(6, 3))));
                Assert.That(fixture.Session.State.CommandPoints,
                    Is.EqualTo(fixture.Session.Rules.InitialCommandPoints));
                Assert.That(fixture.Session.State.Pathfinder.DeploymentCount, Is.Zero);
            }
        }

        [Test]
        public void PointerClick_OutsideOrIllegalPreservesSelectionAndDomainState()
        {
            using (InputFixture fixture = CreateInputFixture())
            {
                fixture.Input.BeginPlacement();
                Assert.That(fixture.Input.TrySelectScreenPosition(
                    ScreenCenter(fixture.Camera, fixture.Session, new GridCoord(3, 3))), Is.True);
                Vector3 selected = fixture.Selection.position;
                int commandPoints = fixture.Session.State.CommandPoints;

                Assert.That(fixture.Input.TrySelectScreenPosition(
                    fixture.Camera.WorldToScreenPoint(new Vector3(-7f, 0f, -3f))), Is.False);
                Assert.That(fixture.Input.TrySelectScreenPosition(
                    ScreenCenter(fixture.Camera, fixture.Session, new GridCoord(0, 2))), Is.False);
                Assert.That(fixture.Input.TrySelectScreenPosition(
                    ScreenCenter(fixture.Camera, fixture.Session, new GridCoord(2, 1))), Is.False);

                Assert.That(fixture.Selection.position, Is.EqualTo(selected));
                Assert.That(fixture.Session.State.CommandPoints, Is.EqualTo(commandPoints));
                Assert.That(fixture.Session.State.Pathfinder.DeploymentCount, Is.Zero);
            }
        }

        [Test]
        public void DirectionHover_RotatesRangeAroundSelectedCell()
        {
            using (InputFixture fixture = CreateInputFixture())
            {
                fixture.Input.BeginPlacement();
                Assert.That(fixture.Input.TrySelectScreenPosition(
                    ScreenCenter(fixture.Camera, fixture.Session, new GridCoord(1, 1))), Is.True);

                fixture.Input.ShowRange(GridDirection.North);
                GridCoord[] expected = fixture.Session.Rules.AttackRange.GetCells(
                    new GridCoord(1, 1), GridDirection.North);
                for (int index = 0; index < expected.Length; index++)
                {
                    var center = fixture.Session.Rules.Map.Grid.GetWorldCenter(expected[index]);
                    Assert.That(fixture.Previews[index].transform.position,
                        Is.EqualTo(new Vector3(center.X, fixture.Selection.position.y, center.Y)));
                }
            }
        }

        [UnityTest]
        public IEnumerator DirectionClick_QueuesCompleteCommandForNextTick()
        {
            using (InputFixture fixture = CreateInputFixture())
            {
                fixture.Input.BeginPlacement();
                Assert.That(fixture.Input.TrySelectScreenPosition(
                    ScreenCenter(fixture.Camera, fixture.Session, new GridCoord(3, 3))), Is.True);
                fixture.Directions[(int)GridDirection.West].onClick.Invoke();
                fixture.Session.Tick();
                yield return null;

                Assert.That(fixture.Session.State.Pathfinder.IsDeployed, Is.True);
                Assert.That(fixture.Session.State.Pathfinder.Cell,
                    Is.EqualTo(new GridCoord(3, 3)));
                Assert.That(fixture.Session.State.Pathfinder.Facing, Is.EqualTo(GridDirection.West));
            }
        }

        [UnityTest]
        public IEnumerator ConfirmedDirection_LocksSelectionUntilQueuedDeploymentApplies()
        {
            using (InputFixture fixture = CreateInputFixture())
            {
                var confirmedCell = new GridCoord(3, 3);
                var laterCell = new GridCoord(6, 3);
                fixture.Input.BeginPlacement();
                Assert.That(fixture.Input.TrySelectScreenPosition(
                    ScreenCenter(fixture.Camera, fixture.Session, confirmedCell)), Is.True);
                fixture.Directions[(int)GridDirection.West].onClick.Invoke();

                Assert.That(fixture.Input.TrySelectScreenPosition(
                    ScreenCenter(fixture.Camera, fixture.Session, laterCell)), Is.False);
                Assert.That(fixture.Selection.position,
                    Is.EqualTo(WorldCenter(fixture.Session, fixture.Selection.position.y, confirmedCell)));

                fixture.Session.Tick();
                yield return null;

                Assert.That(fixture.Session.State.Pathfinder.IsDeployed, Is.True);
                Assert.That(fixture.Session.State.Pathfinder.Cell, Is.EqualTo(confirmedCell));
                Assert.That(fixture.Session.State.Pathfinder.Facing, Is.EqualTo(GridDirection.West));
            }
        }

        [Test]
        public void HudRaycastAboveSurface_DoesNotForwardBattlefieldClick()
        {
            using (InputFixture fixture = CreateInputFixture())
            {
                Assert.That(fixture.Surface.transform.parent, Is.EqualTo(fixture.Canvas.transform));
                Assert.That(fixture.Surface.transform.GetSiblingIndex(),
                    Is.LessThan(fixture.HudButton.transform.GetSiblingIndex()));

                var rightClick = new PointerEventData(EventSystem.current)
                {
                    button = PointerEventData.InputButton.Right
                };
                fixture.Surface.OnPointerClick(rightClick);
                Assert.That(fixture.Highlight.activeSelf, Is.False);
            }
        }

        [Test]
        public void CancelDisableTerminalAndUnbind_ClearEveryPlacementObject()
        {
            using (InputFixture fixture = CreateInputFixture())
            {
                fixture.Input.BeginPlacement();
                fixture.Input.TrySelectScreenPosition(
                    ScreenCenter(fixture.Camera, fixture.Session, new GridCoord(3, 3)));
                fixture.Input.ShowRange(GridDirection.North);
                fixture.Input.CancelPlacement();
                AssertPlacementHidden(fixture);

                fixture.Input.BeginPlacement();
                fixture.Input.TrySelectScreenPosition(
                    ScreenCenter(fixture.Camera, fixture.Session, new GridCoord(3, 3)));
                fixture.Session.State.Outcome = BattleOutcome.Victory;
                fixture.Input.SetInteractionEnabled(false);
                AssertPlacementHidden(fixture);
            }
        }

        [Test]
        public void SmallMap_EdgeCellSelectsAndDeploysWhileOutsidePointsAreRejected()
        {
            using (InputFixture fixture = CreateInputFixtureForSession(
                LevelTestSessionFactory.CreateSmallSession(), 8f))
            {
                fixture.Input.BeginPlacement();
                Assert.That(fixture.Input.TrySelectScreenPosition(
                    ScreenCenter(fixture.Camera, fixture.Session, new GridCoord(0, 0))), Is.True);
                Assert.That(fixture.Input.TrySelectScreenPosition(
                    fixture.Camera.WorldToScreenPoint(new Vector3(3.5f, 0f, 0f))), Is.False);
                Assert.That(fixture.Input.TrySelectScreenPosition(
                    fixture.Camera.WorldToScreenPoint(new Vector3(-3.5f, 0f, 0f))), Is.False);

                fixture.Directions[(int)GridDirection.North].onClick.Invoke();
                fixture.Session.Tick();

                Assert.That(fixture.Session.State.Pathfinder.IsDeployed, Is.True);
                Assert.That(fixture.Session.State.Pathfinder.Cell, Is.EqualTo(new GridCoord(0, 0)));
            }
        }

        [Test]
        public void LargeMap_FarEdgeCellSelectsAndDeploys()
        {
            using (InputFixture fixture = CreateInputFixtureForSession(
                LevelTestSessionFactory.CreateLargeSession(), 14f))
            {
                fixture.Input.BeginPlacement();
                Assert.That(fixture.Input.TrySelectScreenPosition(
                    ScreenCenter(fixture.Camera, fixture.Session, new GridCoord(15, 11))), Is.True);
                fixture.Directions[(int)GridDirection.West].onClick.Invoke();
                fixture.Session.Tick();

                Assert.That(fixture.Session.State.Pathfinder.IsDeployed, Is.True);
                Assert.That(fixture.Session.State.Pathfinder.Cell, Is.EqualTo(new GridCoord(15, 11)));
            }
        }

        [Test]
        public void PathfinderView_UsesSessionMapGeometryForRendering()
        {
            BattleSession session = LevelTestSessionFactory.CreateLargeSession();
            Assert.That(session.TryQueueDeploy(new GridCoord(8, 6), GridDirection.East), Is.True);
            session.Tick();
            Assert.That(session.State.Pathfinder.IsDeployed, Is.True);

            var root = new GameObject("PathfinderViewGeometryFixture");
            var view = root.AddComponent<PathfinderView>();
            view.Bind(session.State.Pathfinder, 0.2f, session.Rules.Map.Grid, null);

            Float2 expected = session.Rules.Map.Grid.GetWorldCenter(new GridCoord(8, 6));
            Assert.That(root.transform.position.x, Is.EqualTo(expected.X).Within(0.0001f));
            Assert.That(root.transform.position.z, Is.EqualTo(expected.Y).Within(0.0001f));

            Object.DestroyImmediate(root);
        }

        [UnityTest]
        public IEnumerator AuthoredBootstrap_ShowsTelegraphDeploysNonDefaultCellAndReachesVictory()
        {
            const string screenshotPath =
                "Assets/Screenshots/phase-2j-multi-cell-deployment.png";
            foreach (BattlePrototypeInstaller existingInstaller in
                     Object.FindObjectsOfType<BattlePrototypeInstaller>())
                Object.Destroy(existingInstaller.gameObject);
            foreach (GameBootstrap existingBootstrap in
                     Object.FindObjectsOfType<GameBootstrap>())
                Object.Destroy(existingBootstrap.gameObject);
            if (File.Exists(screenshotPath)) File.Delete(screenshotPath);
            yield return null;

            UnityEngine.SceneManagement.SceneManager.LoadScene(
                "Bootstrap", UnityEngine.SceneManagement.LoadSceneMode.Single);
            float loadDeadline = Time.realtimeSinceStartup + 5f;
            while ((UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "BattlePrototype" ||
                    Object.FindObjectOfType<BattlePrototypeInstaller>() == null) &&
                   Time.realtimeSinceStartup < loadDeadline)
                yield return null;

            BattlePrototypeInstaller installer =
                Object.FindObjectOfType<BattlePrototypeInstaller>();
            BattleRunner runner = Object.FindObjectOfType<BattleRunner>();
            DeploymentInputController input =
                Object.FindObjectOfType<DeploymentInputController>();
            RouteTelegraphView telegraph =
                Object.FindObjectOfType<RouteTelegraphView>();
            Assert.That(installer, Is.Not.Null);
            Assert.That(installer.enabled, Is.True);
            Assert.That(runner, Is.Not.Null);
            Assert.That(runner.IsInitialized, Is.True);
            Assert.That(runner.IsFaulted, Is.False);
            Assert.That(input, Is.Not.Null);
            Assert.That(telegraph, Is.Not.Null);
            BattleSession session = GetField<BattleSession>(installer, "_session");
            Assert.That(session, Is.Not.Null);

            Screen.SetResolution(1920, 1080, false);
            float resolutionDeadline = Time.realtimeSinceStartup + 3f;
            while ((Screen.width != 1920 || Screen.height != 1080) &&
                   Time.realtimeSinceStartup < resolutionDeadline)
                yield return null;
            Assert.That(Screen.width, Is.EqualTo(1920));
            Assert.That(Screen.height, Is.EqualTo(1080));

            input.BeginPlacement();
            GameObject[] hints = GetField<GameObject[]>(input, "legalCellHints");
            LineRenderer routeBase = GetField<LineRenderer>(telegraph, "baseLineRenderer");
            LineRenderer routePulse = GetField<LineRenderer>(telegraph, "pulseLineRenderer");
            float telegraphDeadline = Time.realtimeSinceStartup + 5f;
            while ((CountActive(hints) != 42 || !telegraph.IsVisible ||
                    routeBase.positionCount < 2 || routePulse.positionCount < 2 ||
                    telegraph.NormalizedProgress < 0.35f) &&
                   Time.realtimeSinceStartup < telegraphDeadline)
                yield return null;
            Assert.That(CountActive(hints), Is.EqualTo(42));
            Assert.That(telegraph.IsVisible, Is.True);
            Assert.That(routeBase.positionCount, Is.GreaterThanOrEqualTo(2));
            Assert.That(routePulse.positionCount, Is.GreaterThanOrEqualTo(2));
            Assert.That(telegraph.NormalizedProgress, Is.GreaterThanOrEqualTo(0.35f));

            DateTime screenshotRequestUtc = DateTime.UtcNow;
            ScreenCapture.CaptureScreenshot(screenshotPath);

            Camera camera = GetField<Camera>(input, "battleCamera");
            var selectedCell = new GridCoord(3, 3);
            Float2 center = session.Rules.Map.Grid.GetWorldCenter(selectedCell);
            Vector2 screen = camera.WorldToScreenPoint(new Vector3(center.X, 0f, center.Y));
            Assert.That(input.TrySelectScreenPosition(screen), Is.True);
            GetField<Button[]>(input, "directionButtons")[(int)GridDirection.West]
                .onClick.Invoke();

            float deployDeadline = Time.realtimeSinceStartup + 5f;
            while ((!session.State.Pathfinder.IsDeployed ||
                    session.State.Pathfinder.Cell != selectedCell) &&
                   session.State.Outcome == BattleOutcome.Running &&
                   Time.realtimeSinceStartup < deployDeadline)
                yield return null;
            Assert.That(session.State.Pathfinder.IsDeployed, Is.True,
                DescribeBattle(runner, session));
            Assert.That(session.State.Pathfinder.Cell, Is.EqualTo(selectedCell));

            bool observedBlocked = false;
            bool queuedSkill = false;
            float outcomeDeadline = Time.realtimeSinceStartup + 45f;
            while (session.State.Outcome == BattleOutcome.Running &&
                   Time.realtimeSinceStartup < outcomeDeadline)
            {
                for (int index = 0; index < session.State.Enemies.Count; index++)
                    observedBlocked |= session.State.Enemies[index].IsBlocked;
                if (!queuedSkill && session.State.Pathfinder.IsDeployed &&
                    session.State.Pathfinder.Skill.Lifecycle == SkillLifecycleState.Ready &&
                    session.State.Pathfinder.HitPoints < session.State.Pathfinder.MaxHitPoints)
                {
                    queuedSkill = session.TryQueueSkillActivation();
                }
                yield return null;
            }

            Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Victory),
                DescribeBattle(runner, session));
            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Completed));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(7));
            Assert.That(session.State.SettledEnemyCount, Is.EqualTo(7));
            Assert.That(session.State.Life, Is.GreaterThan(0));
            Assert.That(observedBlocked, Is.True);
            Assert.That(runner.IsFaulted, Is.False);
            Assert.That(telegraph.IsVisible, Is.False);
            Assert.That(CountActive(hints), Is.Zero);

            float screenshotDeadline = Time.realtimeSinceStartup + 3f;
            while ((!File.Exists(screenshotPath) ||
                    File.GetLastWriteTimeUtc(screenshotPath) < screenshotRequestUtc) &&
                   Time.realtimeSinceStartup < screenshotDeadline)
                yield return null;
            Assert.That(File.Exists(screenshotPath), Is.True);
            Assert.That(File.GetLastWriteTimeUtc(screenshotPath),
                Is.GreaterThanOrEqualTo(screenshotRequestUtc));

            Object.Destroy(installer.gameObject);
            GameBootstrap cleanupBootstrap = Object.FindObjectOfType<GameBootstrap>();
            if (cleanupBootstrap != null)
                Object.Destroy(cleanupBootstrap.gameObject);
            yield return null;
        }

        private static int CountActive(GameObject[] objects)
        {
            int count = 0;
            for (int index = 0; index < objects.Length; index++)
                if (objects[index] != null && objects[index].activeSelf)
                    count++;
            return count;
        }

        private static T GetField<T>(object target, string name) =>
            (T)target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);

        private static string DescribeBattle(BattleRunner runner, BattleSession session)
        {
            PathfinderRuntimeState pathfinder = session.State.Pathfinder;
            return $"runnerTick={runner?.CurrentTick}, sessionTick={session.State.CurrentTick}, " +
                $"cooldown={pathfinder.RemainingRedeployTicks}, deployed={pathfinder.IsDeployed}, " +
                $"cell={pathfinder.Cell}, hp={pathfinder.HitPoints}/{pathfinder.MaxHitPoints}, " +
                $"cp={session.State.CommandPoints}, phase={session.State.WavePhase}, " +
                $"wave={session.State.CurrentWaveIndex}, spawned={session.State.SpawnedEnemyCount}, " +
                $"settled={session.State.SettledEnemyCount}, life={session.State.Life}, " +
                $"outcome={session.State.Outcome}";
        }

        private static void AssertPlacementHidden(InputFixture fixture)
        {
            Assert.That(fixture.Surface.gameObject.activeSelf, Is.False);
            Assert.That(fixture.Highlight.activeSelf, Is.False);
            foreach (GameObject hint in fixture.Hints)
                Assert.That(hint.activeSelf, Is.False);
            foreach (Button direction in fixture.Directions)
                Assert.That(direction.gameObject.activeSelf, Is.False);
            foreach (GameObject preview in fixture.Previews)
                Assert.That(preview.activeSelf, Is.False);
        }

        private static Vector3 WorldCenter(BattleSession session, float y, GridCoord cell)
        {
            Float2 center = session.Rules.Map.Grid.GetWorldCenter(cell);
            return new Vector3(center.X, y, center.Y);
        }

        private static Vector2 ScreenCenter(Camera camera, BattleSession session, GridCoord cell) =>
            camera.WorldToScreenPoint(WorldCenter(session, 0f, cell));

        private static InputFixture CreateInputFixture() =>
            CreateInputFixtureForSession(LevelTestSessionFactory.CreateCanonicalSession(), 10f);

        private static InputFixture CreateInputFixtureForSession(BattleSession session, float orthographicSize)
        {
            var root = new GameObject("MultiCellInputFixture");
            root.SetActive(false);
            var input = root.AddComponent<DeploymentInputController>();

            Camera camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            camera.transform.SetPositionAndRotation(
                new Vector3(0f, 10f, 0f), Quaternion.Euler(90f, 0f, 0f));
            camera.orthographic = true;
            camera.orthographicSize = orthographicSize;

            GameObject canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(root.transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            GameObject surfaceObject = new GameObject("BattlefieldInputSurface",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            surfaceObject.transform.SetParent(canvasObject.transform, false);
            surfaceObject.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);
            var surface = surfaceObject.AddComponent<BattlefieldInputSurface>();

            Button hudButton = new GameObject("HudButton", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image), typeof(Button)).GetComponent<Button>();
            hudButton.transform.SetParent(canvasObject.transform, false);

            Transform selectionRoot = new GameObject("Selection").transform;
            selectionRoot.SetParent(root.transform, false);
            GameObject highlight = new GameObject("Highlight");
            highlight.transform.SetParent(root.transform, false);
            Button[] directions =
            {
                CreateButton("North", root.transform),
                CreateButton("East", root.transform),
                CreateButton("South", root.transform),
                CreateButton("West", root.transform)
            };
            GameObject[] previews =
            {
                new GameObject("RangePreview0"),
                new GameObject("RangePreview1")
            };
            previews[0].transform.SetParent(root.transform, false);
            previews[1].transform.SetParent(root.transform, false);
            var grid = session.Rules.Map.Grid;
            int legalCount = 0;
            for (int z = 0; z < grid.Height; z++)
                for (int x = 0; x < grid.Width; x++)
                    if (session.Rules.Map.IsPathfinderLegal(new GridCoord(x, z))) legalCount++;
            GameObject[] hints = new GameObject[legalCount];
            int hintIndex = 0;
            for (int z = 0; z < grid.Height; z++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    var cell = new GridCoord(x, z);
                    if (!session.Rules.Map.IsPathfinderLegal(cell)) continue;
                    hints[hintIndex++] = new GameObject("Hint_" + cell.X + "_" + cell.Z);
                    hints[hintIndex - 1].transform.SetParent(root.transform, false);
                    hints[hintIndex - 1].SetActive(false);
                }
            }

            SetField(input, "battlefieldInputSurface", surface);
            SetField(input, "legalCellHints", hints);
            SetField(input, "selectionRoot", selectionRoot);
            SetField(input, "directionButtons", directions);
            SetField(input, "battleCamera", camera);
            SetField(input, "highlight", highlight);
            SetField(input, "rangePreviews", previews);

            root.SetActive(true);
            input.Bind(session, camera);
            return new InputFixture(root, input, session, surface, camera, canvas, hudButton,
                selectionRoot, highlight, directions, previews, hints);
        }

        private static Button CreateButton(string name, Transform parent)
        {
            Button value = new GameObject(name, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image), typeof(Button)).GetComponent<Button>();
            value.transform.SetParent(parent, false);
            return value;
        }

        private static void SetField<T>(object target, string name, T value) =>
            target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

        private sealed class InputFixture : IDisposable
        {
            public InputFixture(GameObject root, DeploymentInputController input,
                BattleSession session, BattlefieldInputSurface surface, Camera camera,
                Canvas canvas, Button hudButton, Transform selection, GameObject highlight,
                Button[] directions, GameObject[] previews, GameObject[] hints)
            {
                Root = root;
                Input = input;
                Session = session;
                Surface = surface;
                Camera = camera;
                Canvas = canvas;
                HudButton = hudButton;
                Selection = selection;
                Highlight = highlight;
                Directions = directions;
                Previews = previews;
                Hints = hints;
            }

            public GameObject Root { get; }
            public DeploymentInputController Input { get; }
            public BattleSession Session { get; }
            public BattlefieldInputSurface Surface { get; }
            public Camera Camera { get; }
            public Canvas Canvas { get; }
            public Button HudButton { get; }
            public Transform Selection { get; }
            public GameObject Highlight { get; }
            public Button[] Directions { get; }
            public GameObject[] Previews { get; }
            public GameObject[] Hints { get; }

            public void Dispose() => Object.DestroyImmediate(Root);
        }
    }
}