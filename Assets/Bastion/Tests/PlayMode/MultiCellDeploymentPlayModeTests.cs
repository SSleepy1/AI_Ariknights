using System;
using System.Collections;
using System.Reflection;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Pathing;
using Bastion.Runtime.Battle;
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
                    ScreenCenter(fixture.Camera, new GridCoord(1, 1))), Is.True);
                Assert.That(fixture.Highlight.activeSelf, Is.True);
                foreach (Button direction in fixture.Directions)
                    Assert.That(direction.gameObject.activeSelf, Is.True);
                Assert.That(fixture.Selection.position,
                    Is.EqualTo(WorldCenter(fixture.Selection.position.y, new GridCoord(1, 1))));

                Assert.That(fixture.Input.TrySelectScreenPosition(
                    ScreenCenter(fixture.Camera, new GridCoord(6, 3))), Is.True);
                Assert.That(fixture.Selection.position,
                    Is.EqualTo(WorldCenter(fixture.Selection.position.y, new GridCoord(6, 3))));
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
                    ScreenCenter(fixture.Camera, new GridCoord(3, 3))), Is.True);
                Vector3 selected = fixture.Selection.position;
                int commandPoints = fixture.Session.State.CommandPoints;

                Assert.That(fixture.Input.TrySelectScreenPosition(
                    fixture.Camera.WorldToScreenPoint(new Vector3(-7f, 0f, -3f))), Is.False);
                Assert.That(fixture.Input.TrySelectScreenPosition(
                    ScreenCenter(fixture.Camera, new GridCoord(0, 2))), Is.False);
                Assert.That(fixture.Input.TrySelectScreenPosition(
                    ScreenCenter(fixture.Camera, new GridCoord(2, 1))), Is.False);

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
                    ScreenCenter(fixture.Camera, new GridCoord(1, 1))), Is.True);

                fixture.Input.ShowRange(GridDirection.North);
                GridCoord[] expected = fixture.Session.Rules.AttackRange.GetCells(
                    new GridCoord(1, 1), GridDirection.North);
                for (int index = 0; index < expected.Length; index++)
                {
                    var center = BattleGrid.GetWorldCenter(expected[index]);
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
                    ScreenCenter(fixture.Camera, new GridCoord(3, 3))), Is.True);
                fixture.Directions[(int)GridDirection.West].onClick.Invoke();
                fixture.Session.Tick();
                yield return null;

                Assert.That(fixture.Session.State.Pathfinder.IsDeployed, Is.True);
                Assert.That(fixture.Session.State.Pathfinder.Cell,
                    Is.EqualTo(new GridCoord(3, 3)));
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
                    ScreenCenter(fixture.Camera, new GridCoord(3, 3)));
                fixture.Input.ShowRange(GridDirection.North);
                fixture.Input.CancelPlacement();
                AssertPlacementHidden(fixture);

                fixture.Input.BeginPlacement();
                fixture.Input.TrySelectScreenPosition(
                    ScreenCenter(fixture.Camera, new GridCoord(3, 3)));
                fixture.Session.State.Outcome = BattleOutcome.Victory;
                fixture.Input.SetInteractionEnabled(false);
                AssertPlacementHidden(fixture);
            }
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

        private static Vector3 WorldCenter(float y, GridCoord cell)
        {
            Float2 center = BattleGrid.GetWorldCenter(cell);
            return new Vector3(center.X, y, center.Y);
        }

        private static Vector2 ScreenCenter(Camera camera, GridCoord cell) =>
            camera.WorldToScreenPoint(WorldCenter(0f, cell));

        private static InputFixture CreateInputFixture()
        {
            var root = new GameObject("MultiCellInputFixture");
            root.SetActive(false);
            BattleSession session = BattleSession.CreateWithoutAutomaticWavesForTests(
                BattleRules.CreatePrototype(PrototypeBattleMap.CreatePath()));
            var input = root.AddComponent<DeploymentInputController>();

            Camera camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            camera.transform.SetPositionAndRotation(
                new Vector3(0f, 10f, 0f), Quaternion.Euler(90f, 0f, 0f));
            camera.orthographic = true;
            camera.orthographicSize = 10f;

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
            GameObject[] hints = new GameObject[42];
            int hintIndex = 0;
            foreach (PrototypeCellDefinition definition in session.Rules.Map.Cells)
            {
                if (!definition.IsPathfinderLegal) continue;
                hints[hintIndex++] = new GameObject("Hint_" + definition.Cell.X + "_" + definition.Cell.Z);
                hints[hintIndex - 1].transform.SetParent(root.transform, false);
                hints[hintIndex - 1].SetActive(false);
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
