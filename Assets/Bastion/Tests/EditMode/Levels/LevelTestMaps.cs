using System;
using Bastion.Gameplay.Levels;
using Bastion.Runtime.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Bastion.Tests.EditMode.Levels
{
    internal static class LevelTestMaps
    {
        public static BattleMapDefinition CanonicalPrototype() =>
            CompileLoaded("Assets/Bastion/Levels/Level_BattlePrototype.asset");

        public static BattleMapDefinition Small4x4() =>
            CompileLoaded("Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2K_Small.asset");

        public static BattleMapDefinition Large16x12() =>
            CompileLoaded("Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2K_Large.asset");

        private static BattleMapDefinition CompileLoaded(string path)
        {
            LevelDefinitionAsset asset = AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(path);
            Assert.That(asset, Is.Not.Null, "Missing fixture asset: " + path);
            LevelDefinitionData data = asset.ToData();
            LevelValidationResult result = LevelDefinitionValidator.Validate(data, Array.Empty<string>());
            Assert.That(result.HasErrors, Is.False, () => string.Join("; ", result.Errors));
            return LevelDefinitionCompiler.Compile(data, result);
        }
    }
}
