using System.Collections;
using Bastion.Core.Math;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Pathing;
using Bastion.Runtime.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bastion.Tests.PlayMode
{
    public sealed class EnemyMovementPlayModeTests
    {
        [Test]
        public void EnemyView_ShowsLatestLogicalPositionWithoutChangingState()
        {
            var path = new BattlePath("view", new[]
            {
                PathNode.Move(new Float2(1f, 2f)),
                PathNode.Move(new Float2(3f, 4f))
            });
            var state = new EnemyRuntimeState(path, 1f);
            var gameObject = new GameObject("EnemyViewTest");
            var view = gameObject.AddComponent<EnemyView>();

            try
            {
                view.Bind(state, 0.2f);
                view.Refresh();

                Assert.That(gameObject.transform.position, Is.EqualTo(new Vector3(1f, 0.2f, 2f)));
                Assert.That(state.Position, Is.EqualTo(new Float2(1f, 2f)));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [UnityTest]
        public IEnumerator Installer_DisablesItselfWhenRequiredReferencesAreMissing()
        {
            LogAssert.Expect(LogType.Error, "BattlePrototypeInstaller requires an enemy root and Drifter prefab.");
            var gameObject = new GameObject("InstallerTest");
            var installer = gameObject.AddComponent<BattlePrototypeInstaller>();

            yield return null;

            Assert.That(installer.enabled, Is.False);
            Object.Destroy(gameObject);
        }
    }
}
