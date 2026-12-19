using System;
using System.Linq;
using Game.Assets;
using Game.Combat;
using Game.Core;
using Game.Core.Scripting;
using Game.Mod;
using Game.Mod.Abstraction;
using Game.Quest;
using Game.Save;
using NUnit.Framework;

namespace Game.Tests
{
    public class AssemblyLayeringTests
    {
        [Test]
        public void TargetAssembliesOwnExpectedLayers()
        {
            Assert.That(typeof(GameInput).Assembly.GetName().Name, Is.EqualTo("Game.Runtime"));
            Assert.That(typeof(CommonSettings).Assembly.GetName().Name, Is.EqualTo("Game.Data"));
            Assert.That(typeof(GlobalData).Assembly.GetName().Name, Is.EqualTo("Game.Save"));
            Assert.That(typeof(ResourceManager).Assembly.GetName().Name, Is.EqualTo("Game.Resource"));
            Assert.That(typeof(BattleSimulation).Assembly.GetName().Name, Is.EqualTo("Game.Combat"));
            Assert.That(typeof(ExtensionRegistry).Assembly.GetName().Name, Is.EqualTo("Game.Mod.Abstraction"));
            Assert.That(typeof(ModManager).Assembly.GetName().Name, Is.EqualTo("Game.Mod.Loader"));
            Assert.That(typeof(RuntimeData).Assembly.GetName().Name, Is.EqualTo("Game.Gameplay"));
            Assert.That(typeof(TriggerLogic).Assembly.GetName().Name, Is.EqualTo("Game.Story"));
            Assert.That(typeof(LuaScriptRuntime).Assembly.GetName().Name, Is.EqualTo("Game.UI"));
            Assert.That(typeof(GameEngine).Assembly.GetName().Name, Is.EqualTo("Game.Bootstrap"));
            Assert.That(AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "Game.Legacy"), Is.False);
        }

        [Test]
        public void AssemblyReferencesFollowTargetLayering()
        {
            AssertNoReferences(typeof(GameInput), "Game.Data", "Game.Save", "Game.Resource", "Game.Combat", "Game.Gameplay", "Game.Story", "Game.UI", "Game.Bootstrap", "Game.Mod.Abstraction", "Game.Mod.Loader");
            AssertNoReferences(typeof(CommonSettings), "Game.Save", "Game.Resource", "Game.Combat", "Game.Gameplay", "Game.Story", "Game.UI", "Game.Bootstrap", "Game.Mod.Abstraction", "Game.Mod.Loader");
            AssertNoReferences(typeof(GlobalData), "Game.Resource", "Game.Combat", "Game.Gameplay", "Game.Story", "Game.UI", "Game.Bootstrap", "Game.Mod.Abstraction", "Game.Mod.Loader");
            AssertNoReferences(typeof(ResourceManager), "Game.Combat", "Game.Gameplay", "Game.Story", "Game.UI", "Game.Bootstrap", "Game.Mod.Loader");
            AssertNoReferences(typeof(BattleSimulation), "Game.Save", "Game.Gameplay", "Game.Story", "Game.UI", "Game.Bootstrap", "Game.Mod.Loader");
            AssertNoReferences(typeof(ExtensionRegistry), "Game.Save", "Game.Resource", "Game.Combat", "Game.Gameplay", "Game.Story", "Game.UI", "Game.Bootstrap", "Game.Mod.Loader");
            AssertNoReferences(typeof(ModManager), "Game.Combat", "Game.Gameplay", "Game.Story", "Game.UI", "Game.Bootstrap");
            AssertNoReferences(typeof(ResourceChecker), "Game.Combat", "Game.Story", "Game.UI", "Game.Bootstrap", "Game.Mod.Loader");
            AssertNoReferences(typeof(RuntimeData), "Game.Combat", "Game.Story", "Game.UI", "Game.Bootstrap", "Game.Mod.Loader");
            AssertNoReferences(typeof(TriggerLogic), "Game.UI", "Game.Bootstrap", "Game.Mod.Loader");
            AssertNoReferences(typeof(LuaScriptRuntime), "Game.Bootstrap");
        }

        private static void AssertNoReferences(Type type, params string[] forbidden)
        {
            string[] references = type.Assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();
            foreach (string name in forbidden)
            {
                Assert.That(references, Does.Not.Contain(name), type.Assembly.GetName().Name + " should not reference " + name);
            }
        }
    }
}
