using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Levels;
using Bastion.Runtime.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Bastion.Tests.PlayMode
{
    public sealed class SpawnGroupAuthoringPlayModeTests
    {
        [Test]
        public void SavedPhase2MAsset_LoadsValidatesAndCompilesOrderedGroups()
        {
            const string path = "Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2M_RusherGroups.asset";
            LevelDefinitionAsset asset = AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(path);
            Assert.That(asset, Is.Not.Null);

            LevelDefinitionData data = asset.ToData();
            LevelValidationResult validation = LevelDefinitionValidator.Validate(
                data, System.Array.Empty<string>());
            Assert.That(validation.HasErrors, Is.False,
                () => string.Join("; ", validation.Errors));

            BattleRules rules = LevelDefinitionCompiler.CompileRules(data, validation);
            Assert.That(rules.Waves.Count, Is.EqualTo(2));
            Assert.That(rules.Waves[0].SpawnGroups.Count, Is.EqualTo(1));
            Assert.That(rules.Waves[0].SpawnGroups[0].EnemyKind, Is.EqualTo(EnemyKind.Drifter));
            Assert.That(rules.Waves[1].SpawnGroups.Count, Is.EqualTo(2));
            Assert.That(rules.Waves[1].SpawnGroups[0].EnemyKind, Is.EqualTo(EnemyKind.Drifter));
            Assert.That(rules.Waves[1].SpawnGroups[0].DelayAfterPreviousGroupTicks, Is.Zero);
            Assert.That(rules.Waves[1].SpawnGroups[1].EnemyKind, Is.EqualTo(EnemyKind.Rusher));
            Assert.That(rules.Waves[1].SpawnGroups[1].DelayAfterPreviousGroupTicks, Is.EqualTo(30));
        }
    }
}
