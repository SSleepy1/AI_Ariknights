using System;
using System.Collections;
using System.Reflection;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Pathing;
using Bastion.Runtime.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Bastion.Tests.PlayMode
{
    public sealed class MinimalCombatPlayModeTests
    {
        [Test]
        public void PathfinderView_RefreshesGridCenterAndCardinalRotation()
        {
            var state = new PathfinderRuntimeState();
            var gameObject = new GameObject("PathfinderViewTest");
            var view = gameObject.AddComponent<PathfinderView>();

            try
            {
                foreach (GridDirection direction in Enum.GetValues(typeof(GridDirection)))
                {
                    state.Deploy(new GridCoord(3, 2), direction, 0);
                    view.Bind(state, 0.4f);
                    view.Refresh();

                    Float2 center = BattleGrid.GetWorldCenter(state.Cell);
                    Assert.That(gameObject.transform.position,
                        Is.EqualTo(new Vector3(center.X, 0.4f, center.Y)));
                    Assert.That(gameObject.transform.eulerAngles.y,
                        Is.EqualTo((int)direction * 90f).Within(0.01f));
                }
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [UnityTest]
        public IEnumerator Installer_DisablesItselfWhenCombatReferencesAreMissing()
        {
            LogAssert.Expect(LogType.Error,
                "BattlePrototypeInstaller requires enemy root, agent root, Drifter prefab, and Pathfinder prefab.");
            var gameObject = new GameObject("InstallerTest");
            gameObject.AddComponent<BattlePrototypeInstaller>();

            yield return null;

            Assert.That(gameObject.GetComponent<BattlePrototypeInstaller>().enabled, Is.False);
            Object.Destroy(gameObject);
        }
    }
}
