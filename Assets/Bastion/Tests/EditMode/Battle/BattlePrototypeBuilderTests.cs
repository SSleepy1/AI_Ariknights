using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;

namespace Bastion.Tests.EditMode.Battle
{
    public sealed class BattlePrototypeBuilderTests
    {
        [Test]
        public void Rebuild_IsExposedAsAnEditorMenuCommand()
        {
            Type builderType = Type.GetType(
                "Bastion.Editor.Battle.BattlePrototypeBuilder, Bastion.Editor");
            Assert.That(
                builderType,
                Is.Not.Null,
                "Expected Bastion.Editor.Battle.BattlePrototypeBuilder in Bastion.Editor.");

            MethodInfo rebuild = builderType.GetMethod(
                "Rebuild",
                BindingFlags.Static | BindingFlags.NonPublic,
                binder: null,
                types: Type.EmptyTypes,
                modifiers: null);
            Assert.That(rebuild, Is.Not.Null, "Expected private static Rebuild method.");
            Assert.That(rebuild.IsPrivate, Is.True, "Expected Rebuild to be private.");
            Assert.That(rebuild.ReturnType, Is.EqualTo(typeof(void)), "Expected Rebuild to return void.");
            MenuItem menuItem = rebuild.GetCustomAttribute<MenuItem>();
            Assert.That(menuItem, Is.Not.Null, "Expected Rebuild to have a MenuItem attribute.");
            Assert.That(
                menuItem.menuItem,
                Is.EqualTo("Bastion/Battle/Rebuild Movement Prototype"),
                "Expected Rebuild to use the movement prototype menu path.");
        }
    }
}
