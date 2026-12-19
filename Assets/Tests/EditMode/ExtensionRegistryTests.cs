using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Items;
using Game.Mod;
using Game.Mod.Abstraction;
using Game.Mod.Adapters;
using Game.Mod.Defaults;
using Game.Quest;
using Game.Roles;
using Game.Save;
using NUnit.Framework;

namespace Game.Tests
{
    public class ExtensionRegistryTests
    {
        [Test]
        public void InstallForEnvironmentSwitchesBetweenDefaultsAndLuaAdapters()
        {
            var previousMod = GlobalData.CurrentMod;
            try
            {
                GlobalData.CurrentMod = null;
                ExtensionRegistry.InstallForEnvironment();
                Assert.That(ExtensionRegistry.Battle, Is.TypeOf<DefaultBattleExtension>());
                Assert.That(ExtensionRegistry.Attack, Is.TypeOf<DefaultAttackExtension>());
                Assert.That(ExtensionRegistry.Buff, Is.TypeOf<DefaultBuffExtension>());
                Assert.That(ExtensionRegistry.Skill, Is.TypeOf<DefaultSkillExtension>());
                Assert.That(ExtensionRegistry.AI, Is.TypeOf<DefaultAIExtension>());
                Assert.That(ExtensionRegistry.Item, Is.TypeOf<DefaultItemExtension>());
                Assert.That(ExtensionRegistry.Story, Is.TypeOf<DefaultStoryExtension>());

                GlobalData.CurrentMod = new ModInfo { key = "Template" };
                ExtensionRegistry.InstallForEnvironment();
                Assert.That(ExtensionRegistry.Battle, Is.InstanceOf<LuaExtensionAdapter>());
                Assert.That(ExtensionRegistry.Attack, Is.SameAs(ExtensionRegistry.Battle));
                Assert.That(ExtensionRegistry.Buff, Is.SameAs(ExtensionRegistry.Battle));
                Assert.That(ExtensionRegistry.Skill, Is.SameAs(ExtensionRegistry.Battle));
                Assert.That(ExtensionRegistry.AI, Is.SameAs(ExtensionRegistry.Battle));
                Assert.That(ExtensionRegistry.Item, Is.SameAs(ExtensionRegistry.Battle));
                Assert.That(ExtensionRegistry.Story, Is.SameAs(ExtensionRegistry.Battle));
            }
            finally
            {
                GlobalData.CurrentMod = previousMod;
                ExtensionRegistry.InstallForEnvironment();
            }
        }

        [Test]
        public void DefaultStoryExtensionMatchesLuaDefaults()
        {
            var previousMod = GlobalData.CurrentMod;
            try
            {
                GlobalData.CurrentMod = null;
                LuaManager.Reload();
                var defaults = new DefaultStoryExtension();

                Assert.That(defaults.GetExtensionConditions(), Is.EqualTo(LuaManager.Call<string[]>("TriggerLogic_getExtensionConditions")));
                Assert.That(defaults.GetJianghuContent(null), Is.EqualTo(LuaManager.Call<string>("GameEngine_jianghuContent", new object[] { null })));
            }
            finally
            {
                GlobalData.CurrentMod = previousMod;
                LuaManager.Reload();
            }
        }

        [Test]
        public void TriggerLogicUsesRegisteredStoryExtensionForBothDefaultsAndLuaAdapter()
        {
            var previousMod = GlobalData.CurrentMod;
            var team = RuntimeData.Instance.Team;
            var savedTeam = new List<Role>(team);
            try
            {
                GlobalData.CurrentMod = null;
                LuaManager.Reload();
                team.Clear();
                team.Add(new Role { Name = "测试侠" });
                var match = new Condition { type = "is_zhujue_name", value = "测试侠" };
                var mismatch = new Condition { type = "is_zhujue_name", value = "别人" };

                ExtensionRegistry.InstallDefaults();
                Assert.That(TriggerLogic.judge(match), Is.True);
                Assert.That(TriggerLogic.judge(mismatch), Is.False);

                ExtensionRegistry.InstallLuaAdapters();
                Assert.That(TriggerLogic.judge(match), Is.True);
                Assert.That(TriggerLogic.judge(mismatch), Is.False);
            }
            finally
            {
                team.Clear();
                team.AddRange(savedTeam);
                GlobalData.CurrentMod = previousMod;
                ExtensionRegistry.InstallForEnvironment();
                LuaManager.Reload();
            }
        }

        [Test]
        public void ItemExtensionDefaultsMatchLuaAdapter()
        {
            var previousMod = GlobalData.CurrentMod;
            try
            {
                GlobalData.CurrentMod = null;
                LuaManager.Reload();
                var trigger = new Trigger { Name = "提升定力", ArgvsString = "5" };

                var defaultResult = new ItemResult();
                var defaultRole = new Role { dingli = 10 };
                var defaults = new DefaultItemExtension();
                defaults.OnTryUse(null, null, trigger, defaultResult);
                defaults.OnUseUpgradeItem(defaultResult, defaultRole);

                var adapter = new LuaExtensionAdapter();
                var adapterResult = new ItemResult();
                var adapterRole = new Role { dingli = 10 };
                adapter.OnTryUse(null, null, trigger, adapterResult);
                adapter.OnUseUpgradeItem(adapterResult, adapterRole);

                Assert.That(defaultRole.dingli, Is.EqualTo(15));
                Assert.That(adapterRole.dingli, Is.EqualTo(defaultRole.dingli));
            }
            finally
            {
                GlobalData.CurrentMod = previousMod;
                LuaManager.Reload();
            }
        }
    }
}
