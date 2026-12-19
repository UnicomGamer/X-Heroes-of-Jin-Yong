using System;
using System.Collections.Generic;
using System.IO;
using Game.Core;
using Game.Core.Scripting;
using Game.Save;
using NUnit.Framework;

namespace Game.Tests
{
    public class GameConfigTests
    {
        private ModInfo _previousMod;
        private Dictionary<string, string> _savedKeyValues;
        private string _tempModKey;

        [SetUp]
        public void SetUp()
        {
            _previousMod = GlobalData.CurrentMod;
            _savedKeyValues = new Dictionary<string, string>(RuntimeData.Instance.KeyValues);
            _tempModKey = null;
        }

        [TearDown]
        public void TearDown()
        {
            if (_tempModKey != null)
            {
                string dir = Path.Combine(CommonSettings.persistentDataPath, "modcache", _tempModKey);
                if (Directory.Exists(dir))
                {
                    Directory.Delete(dir, true);
                }
            }
            GlobalData.CurrentMod = _previousMod;
            LuaManager.Reload();
            RuntimeData.Instance.KeyValues.Clear();
            foreach (KeyValuePair<string, string> pair in _savedKeyValues)
            {
                RuntimeData.Instance.KeyValues.Add(pair.Key, pair.Value);
            }
        }

        [Test]
        public void DefaultsMatchLegacyMainLuaTable()
        {
            GlobalData.CurrentMod = null;
            RuntimeData.Instance.KeyValues.Clear();
            RuntimeData.Instance.Round = 1;
            LuaManager.Reload();

            Dictionary<string, object> raw = LuaScriptRuntime.ReadGlobalTable("ROOT_getConfigList");
            Assert.That(raw.Count, Is.EqualTo(50));

            AssertString(raw, "MAINMENU_MUSIC", GameConfig.MainMenuMusic);
            AssertString(raw, "MAINMENU_BG", GameConfig.MainMenuBg);
            AssertString(raw, "gamestart_story", GameConfig.GameStartStory);
            AssertString(raw, "gamestart_location", GameConfig.GameStartLocation);
            AssertDouble(raw, "ZHOUMU_ATTACK_ADD", GameConfig.ZhoumuAttackAdd);
            AssertDouble(raw, "ZHOUMU_DEFENCE_ADD", GameConfig.ZhoumuDefenceAdd);
            AssertDouble(raw, "ZHOUMU_HP_ADD", GameConfig.ZhoumuHpAdd);
            AssertDouble(raw, "ZHOUMU_MP_ADD", GameConfig.ZhoumuMpAdd);
            AssertInt(raw, "PER_MAXLEVEL_ADD_BY_ZHOUMU", GameConfig.PerMaxLevelAddByZhoumu);
            AssertInt(raw, "NPC_SKILL_LEVEL_ADD_BY_ZHOUMU", GameConfig.NpcSkillLevelAddByZhoumu);
            AssertInt(raw, "DEFAULT_MAX_GAME_SPTIME", GameConfig.DefaultMaxGameSptime);
            AssertBool(raw, "CONSOLE", GameConfig.Console);
            AssertInt(raw, "MAX_INTERNALSKILL_COUNT", GameConfig.MaxInternalSkillCount);
            AssertInt(raw, "MAX_SKILL_COUNT", GameConfig.MaxSkillCount);
            AssertInt(raw, "MAX_ATTRIBUTE", GameConfig.MaxAttribute);
            AssertInt(raw, "MAX_SKILL_LEVEL", GameConfig.MaxSkillLevel);
            AssertInt(raw, "MAX_INTERNALSKILL_LEVEL", GameConfig.MaxInternalSkillLevel);
            AssertDouble(raw, "YUANBAO_DROP_RATE", GameConfig.YuanbaoDropRate);
            AssertInt(raw, "MAX_HPMP", GameConfig.MaxHpMp);
            AssertInt(raw, "MAX_HPMP_PER_ROUND", GameConfig.MaxHpMpPerRound);
            AssertInt(raw, "MAX_LEVEL", GameConfig.MaxLevel);
            AssertInt(raw, "MAX_XIANGZI_ITEM_COUNT", GameConfig.MaxXiangziItemCount);
            AssertDouble(raw, "HARD_MODE_CANZHANG_DROPRATE", GameConfig.HardModeCanzhangDropRate);
            AssertDouble(raw, "CRAZY_MODE_CANZHANG_DROPRATE", GameConfig.CrazyModeCanzhangDropRate);
            AssertDouble(raw, "CRAZY_MODE_CANZHANG_DROPRATE_PER_ROUND", GameConfig.CrazyModeCanzhangDropRatePerRound);
            AssertInt(raw, "CANZHANG_MAX_HARD_SKILL", GameConfig.CanzhangMaxHardSkill);
            AssertInt(raw, "CANZHANG_MAX_HARD_INTERNALSKILL", GameConfig.CanzhangMaxHardInternalSkill);
            AssertDouble(raw, "CANZHANG_DROP_RATE_INTERNAL_RATE", GameConfig.CanzhangDropRateInternalRate);
            AssertArray(raw, "randomBattleMusics", GameConfig.RandomBattleMusics);
            AssertArray(raw, "EnemyRandomTalentsList", GameConfig.EnemyRandomTalentsList);
            AssertArray(raw, "EnemyRandomTalentListCrazy1", GameConfig.EnemyRandomTalentListCrazy1);
            AssertArray(raw, "EnemyRandomTalentListCrazy2", GameConfig.EnemyRandomTalentListCrazy2);
            AssertArray(raw, "EnemyRandomTalentListCrazy3", GameConfig.EnemyRandomTalentListCrazy3);
            AssertInt(raw, "SMALLGAME_MAX_ATTRIBUTE", GameConfig.SmallGameMaxAttribute);
            AssertArray(raw, "AOYI_SOUND_FEMALE", GameConfig.AoyiSoundFemale);
            AssertArray(raw, "AOYI_SOUND_MALE", GameConfig.AoyiSoundMale);
            AssertArray(raw, "AOYI_EFFECT", GameConfig.AoyiEffect);
            AssertArray(raw, "ZHENLONG_WUQI", GameConfig.ZhenlongWuqi);
            AssertArray(raw, "ZHENLONG_FANGJU", GameConfig.ZhenlongFangju);
            AssertArray(raw, "ZHENLONG_SHIPIN", GameConfig.ZhenlongShipin);
            AssertArray(raw, "BUFF_LIST", GameConfig.BuffList);
            AssertArray(raw, "DEBUFF_LIST", GameConfig.DebuffList);
            AssertDouble(raw, "BATTLE_SPEEDUP_RATE", GameConfig.BattleSpeedupRate);
            AssertInt(raw, "BATTLE_MOVEBLOCK_MAX_X", GameConfig.BattleMoveBlockMaxX);
            AssertInt(raw, "BATTLE_MOVEBLOCK_MAX_Y", GameConfig.BattleMoveBlockMaxY);
            AssertInt(raw, "BATTLE_MOVEBLOCK_LENGTH", GameConfig.BattleMoveBlockLength);
            AssertInt(raw, "BATTLE_MOVEBLOCK_WIDTH", GameConfig.BattleMoveBlockWidth);
            AssertInt(raw, "BATTLE_MOVEBLOCK_MARGIN_RIGHT", GameConfig.BattleMoveBlockMarginRight);
            AssertInt(raw, "BATTLE_MOVEBLOCK_MARGIN_TOP", GameConfig.BattleMoveBlockMarginTop);
            AssertDouble(raw, "BATTLE_MOVEBLOCK_SCALE", GameConfig.BattleMoveBlockScale);

            RuntimeData.Instance.Round = 3;
            Assert.That(GameConfig.MaxXiangziItemCount, Is.EqualTo(8 + 3 * 6));
        }

        [Test]
        public void ModModeOverridesTypedConfigFromLegacyMainLua()
        {
            _tempModKey = "__gameconfig_test_mod__";
            string modDir = Path.Combine(CommonSettings.persistentDataPath, "modcache", _tempModKey, "lua");
            Directory.CreateDirectory(modDir);
            File.WriteAllText(Path.Combine(modDir, "main.lua"), @"
function ROOT_getLuaFiles()
    return {}
end
function ROOT_getConfigList()
    return {
        MAINMENU_MUSIC = '音乐.测试',
        MAX_SKILL_COUNT = 7,
        CONSOLE = false,
        BATTLE_MOVEBLOCK_SCALE = 2.5,
        AOYI_EFFECT = CS.Game.Core.LuaTool.MakeStringArray({'音效.测试1', '音效.测试2'}),
        EnemyRandomTalentListCrazy2 = CS.Game.Core.LuaTool.MakeStringArray({'测试天赋'}),
    }
end
");
            File.WriteAllText(Path.Combine(modDir, "test.lua"), "function test() end");
            GlobalData.CurrentMod = new ModInfo { key = _tempModKey };
            LuaManager.Reload();

            Assert.That(GameConfig.MainMenuMusic, Is.EqualTo("音乐.测试"));
            Assert.That(GameConfig.MaxSkillCount, Is.EqualTo(7));
            Assert.That(GameConfig.Console, Is.False);
            Assert.That(GameConfig.BattleMoveBlockScale, Is.EqualTo(2.5));
            Assert.That(GameConfig.AoyiEffect, Is.EqualTo(new[] { "音效.测试1", "音效.测试2" }));
            Assert.That(GameConfig.EnemyRandomTalentListCrazy2, Is.EqualTo(new[] { "测试天赋" }));
            Assert.That(GameConfig.MainMenuBg, Is.EqualTo("地图.桃花岛"));
            Assert.That(GameConfig.MaxInternalSkillCount, Is.EqualTo(5));
        }

        private static void AssertString(Dictionary<string, object> raw, string key, string actual)
        {
            Assert.That(actual, Is.EqualTo(Convert.ToString(raw[key])), key);
        }

        private static void AssertInt(Dictionary<string, object> raw, string key, int actual)
        {
            Assert.That(actual, Is.EqualTo(Convert.ToInt32(raw[key])), key);
        }

        private static void AssertDouble(Dictionary<string, object> raw, string key, double actual)
        {
            Assert.That(actual, Is.EqualTo(Convert.ToDouble(raw[key])).Within(1e-12), key);
        }

        private static void AssertBool(Dictionary<string, object> raw, string key, bool actual)
        {
            Assert.That(actual, Is.EqualTo(Convert.ToBoolean(raw[key])), key);
        }

        private static void AssertArray(Dictionary<string, object> raw, string key, string[] actual)
        {
            string[] expected = raw[key] as string[];
            Assert.That(expected, Is.Not.Null, key + " 原始值类型应为 string[]，实际为 " + (raw[key] == null ? "null" : raw[key].GetType().FullName));
            CollectionAssert.AreEqual(expected, actual, key);
        }
    }
}
