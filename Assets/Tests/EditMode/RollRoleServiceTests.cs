using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Assets;
using Game.Core;
using Game.Items;
using Game.Roles;
using Game.Save;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using XLua;

namespace Game.Tests
{
    public class RollRoleServiceTests
    {
        private ModInfo _previousMod;
        private Dictionary<string, string> _savedKeyValues;

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            _previousMod = GlobalData.CurrentMod;
            GlobalData.CurrentMod = null;
            ResourceManager.ResetInitFlag();
            ResourceManager.Init();
        }

        [OneTimeTearDown]
        public void OneTimeTearDown()
        {
            GlobalData.CurrentMod = _previousMod;
            LuaManager.Reload();
            ResourceManager.ResetInitFlag();
        }

        [SetUp]
        public void SetUp()
        {
            _savedKeyValues = new Dictionary<string, string>(RuntimeData.Instance.KeyValues);
            EnsureResourceData();
            ResetRuntime(1, false);
        }

        [TearDown]
        public void TearDown()
        {
            RuntimeData.Instance.KeyValues.Clear();
            foreach (KeyValuePair<string, string> pair in _savedKeyValues)
            {
                RuntimeData.Instance.KeyValues.Add(pair.Key, pair.Value);
            }
        }

        [TestCase(1, false, 0, "normal", false)]
        [TestCase(1, false, 1, "hard", false)]
        [TestCase(1, false, 2, "crazy", false)]
        [TestCase(1, false, 3, "crazy", true)]
        [TestCase(2, false, 0, "hard", false)]
        [TestCase(2, false, 1, "crazy", false)]
        [TestCase(2, true, 0, "crazy", true)]
        public void ResetGeneratesCharacterForAvailableDifficulties(int round, bool autoSaveOnly, int choice, string mode, bool expectedAutoSave)
        {
            ResetRuntime(round, autoSaveOnly);
            RollRoleService service = new RollRoleService();
            service.SelectHeadKey = "头像.主角";
            service.Start(round, autoSaveOnly);
            for (int i = 0; i <= 9; i++)
            {
                service.Results.Add(i == 8 ? choice : 0);
            }

            service.MakeBeginningCondition();
            service.MakeRandomCondition();

            Assert.That(RuntimeData.Instance.GameMode, Is.EqualTo(mode));
            Assert.That(RuntimeData.Instance.AutoSaveOnly, Is.EqualTo(expectedAutoSave));
            Assert.That(RuntimeData.Instance.FriendlyFire, Is.EqualTo(mode != "normal"));
            Assert.That(service.MakeMoney, Is.EqualTo(6100));
            Assert.That(service.MakeRole, Is.Not.Null);
            Assert.That(service.MakeRole.Name, Is.EqualTo("测试侠"));
            Assert.That(service.MakeRole.Head, Is.EqualTo("头像.主角"));
            Assert.That(service.MakeItems, Is.Not.Null);
            bool bonusApplied = service.MakeItems.Any(item => item.Name == "新手礼包-大蟠桃");
            Assert.That(bonusApplied, Is.EqualTo(round == 1 && mode == "normal"));
        }

        [Test]
        public void DifficultyOptionsMatchLuaForRoundAndAutoSaveBranches()
        {
            string[] roundOne = new[]
            {
                "简单（新手推荐，仅一周目可选）",
                "<color='yellow'>进阶（难度较高）</color>",
                "<color='red'>炼狱（极度变态狂选这个..请慎重)</color>",
                "<color='magenta'>无悔(变态+实时存档，仅周目一可选)</color>"
            };
            CollectionAssert.AreEqual(roundOne, RollRoleService.BuildDifficultyOptions(1, false));
            CollectionAssert.AreEqual(roundOne, RollRoleService.BuildDifficultyOptions(1, true));

            string[] laterRound = new[]
            {
                "<color='yellow'>进阶（难度较高）</color>",
                "<color='red'>炼狱（极度变态狂选这个..请慎重)</color>"
            };
            CollectionAssert.AreEqual(laterRound, RollRoleService.BuildDifficultyOptions(2, false));

            string[] autoSaveOnly = new[]
            {
                "<color='magenta'>无悔(变态+实时存档)</color>"
            };
            CollectionAssert.AreEqual(autoSaveOnly, RollRoleService.BuildDifficultyOptions(2, true));
            CollectionAssert.AreEqual(autoSaveOnly, RollRoleService.BuildDifficultyOptions(5, true));
        }

        [Test]
        public void QuestionDataMatchesLuaTables()
        {
            RollRoleService service = new RollRoleService();
            service.Start(1, false);

            string[] titles = new[]
            {
                "在来到这个世界之前，请允许询问您几个问题",
                "你希望你在武侠小说中的出身是",
                "以下你觉得最宝贵的是",
                "以下你觉得最可恶的行为是",
                "你最喜欢的兵刃是",
                "以下女性角色你最喜欢的是",
                "以下男性角色你最喜欢的是",
                "以下你觉得最牛的人是",
                "选择你的游戏难度",
                "请输入你的名字"
            };
            string[][] options = new string[][]
            {
                new[] { "继续.." },
                new[] { "商人的儿子", "大草原上长大的孩子", "名门世家", "市井流浪的汉子", "疯子", "书香门第" },
                new[] { "无尽的财宝", "永恒的爱情", "坚强的意志", "自由", "至高无上的权力" },
                new[] { "调戏妇女", "欺软怕硬", "偷奸耍滑", "切JJ练神功", "有美女不泡" },
                new[] { "拳", "剑", "刀", "暗器" },
                new[] { "黄蓉", "小龙女", "郭襄", "梅超风", "周芷若" },
                new[] { "张无忌", "郭靖", "杨过", "令狐冲", "林平之" },
                new[] { "乔峰", "韦小宝", "金庸先生", "东方不败", "汉家松鼠", "半瓶神仙醋" },
                RollRoleService.BuildDifficultyOptions(1, false).ToArray(),
                new[] { "继续.." }
            };

            Assert.That(RollRoleService.QuestionCount, Is.EqualTo(10));
            for (int i = 0; i < RollRoleService.QuestionCount; i++)
            {
                Assert.That(service.TryGetQuestion(i, out string title, out List<string> opts), Is.True, "question " + i);
                Assert.That(title, Is.EqualTo(titles[i]), "title " + i);
                CollectionAssert.AreEqual(options[i], opts, "options " + i);
            }
            Assert.That(service.TryGetQuestion(-1, out _, out _), Is.False);
            Assert.That(service.TryGetQuestion(10, out _, out _), Is.False);

            string[] expectedHeads = new[]
            {
                "头像.主角", "头像.主角3", "头像.主角4", "头像.魔君", "头像.全冠清", "头像.李白", "头像.林平之瞎", "头像.侠客2",
                "头像.归辛树", "头像.狄云", "头像.独孤求败", "头像.陈近南", "头像.石中玉",
                "头像.商宝震", "头像.尹志平", "头像.流浪汉", "头像.梁发", "头像.卓一航", "头像.烟霞神龙",
                "头像.双手开碑", "头像.流星赶月", "头像.盖七省", "头像.公子1", "头像.主角2"
            };
            CollectionAssert.AreEqual(expectedHeads, RollRoleService.HeadList);

            CollectionAssert.IsEmpty(RollRoleService.GetBonusRole(0));
            CollectionAssert.AreEqual(new[]
            {
                "鲁连荣", "冲虚道长", "方证大师", "灭绝师太", "张翠山", "宋远桥", "韦一笑",
                "仪清", "何太冲", "哑仆", "温方达", "温方义", "温方山", "温方施", "温方悟", "安小慧", "阿九"
            }, RollRoleService.GetBonusRole(1));
            CollectionAssert.AreEqual(new[]
            {
                "紫衫龙王", "白眉鹰王", "商剑鸣", "杨逍", "范遥", "霍都", "孙不二", "龙岛主", "木岛主", "善勇"
            }, RollRoleService.GetBonusRole(2));
            CollectionAssert.AreEqual(new[]
            {
                "白自在", "向问天", "丁春秋", "成昆", "段延庆", "丘处机", "欧阳锋"
            }, RollRoleService.GetBonusRole(3));
            CollectionAssert.AreEqual(new[]
            {
                "任我行", "王重阳", "林朝英", "归辛树", "玉真子", "慕容博", "卓一航", "谢逊", "虚竹"
            }, RollRoleService.GetBonusRole(4));
            CollectionAssert.IsEmpty(RollRoleService.GetBonusRole(5));
        }

        [Test]
        public void BeginningConditionMatchesLuaAcrossEveryBranch()
        {
            Role baseRole = Role.Generate("主角");
            using (LuaEnv lua = new LuaEnv())
            {
                lua.DoString(BuildLuaHarness(baseRole), "rollrole_test_env");
                lua.DoString(Resources.Load<TextAsset>("textassets/lua/jygame/rollrole.lua").text, "jygame/rollrole.lua");
                LuaFunction runCase = lua.Global.Get<LuaFunction>("runCase");

                int[] optionCounts = { 0, 6, 5, 5, 4, 5, 5, 6 };
                for (int question = 1; question <= 7; question++)
                {
                    for (int option = 0; option < optionCounts[question]; option++)
                    {
                        int[] answers = new int[8];
                        answers[question] = option;
                        CompareCase(runCase, 1, false, 1, answers, "q" + question + "-opt" + option, true);
                    }
                }

                CompareCase(runCase, 1, false, 1, new[] { 0, 1, 4, 4, 0, 0, 0, 0 }, "talent-combo", true);
                CompareCase(runCase, 1, false, 1, new[] { 0, 4, 4, 4, 3, 4, 4, 5 }, "crazy-combo", true);

                var difficultyCases = new (int round, bool autoSave, int choice)[]
                {
                    (1, false, 0), (1, false, 1), (1, false, 2), (1, false, 3),
                    (1, true, 0), (1, true, 3),
                    (2, false, 0), (2, false, 1),
                    (2, true, 0), (2, true, 1),
                    (3, false, 0), (3, false, 1)
                };
                foreach (var item in difficultyCases)
                {
                    bool compareItems = item.round == 1 && item.choice != 0;
                    CompareCase(runCase, item.round, item.autoSave, item.choice, new int[8],
                        "round" + item.round + "-autosave" + item.autoSave + "-choice" + item.choice, compareItems);
                }
                runCase.Dispose();
            }
        }

        [Test]
        public void MakeZhoumuAndShilianBonusMatchesRanges()
        {
            ResetRuntime(1, false);
            RuntimeData.Instance.GameMode = "normal";
            RuntimeData.Instance.TrialRoles = string.Empty;
            List<Item> items = new List<Item>();
            RollRoleService.MakeZhoumuAndShilianBonus(items);
            CollectionAssert.AreEqual(Enumerable.Repeat("新手礼包-大蟠桃", 5).ToArray(), items.Select(i => i.Name).ToArray());

            ResetRuntime(1, false);
            RuntimeData.Instance.GameMode = "hard";
            items = new List<Item>();
            RollRoleService.MakeZhoumuAndShilianBonus(items);
            CollectionAssert.IsEmpty(items);

            AssertTrialBonus(2, new string[0]);
            AssertTrialBonus(3, new[] { "王母蟠桃", "道家仙丹" });
            AssertTrialBonus(5, new[] { "王母蟠桃", "道家仙丹" });
            AssertTrialBonus(6, new[] { "灵心慧质", "妙手仁心" });
            AssertTrialBonus(8, new[] { "灵心慧质", "妙手仁心" });
            AssertTrialBonus(9, new[] { "素心神剑心得", "太极心得手抄本", "乾坤大挪移心法" });
            AssertTrialBonus(11, new[] { "素心神剑心得", "太极心得手抄本", "乾坤大挪移心法" });
            AssertTrialBonus(12, new[] { "沾衣十八跌", "易筋经", "厚黑学" });
            AssertTrialBonus(14, new[] { "沾衣十八跌", "易筋经", "厚黑学" });
            AssertTrialBonus(15, new[] { "武穆遗书", "笑傲江湖曲" });
            AssertTrialBonus(19, new[] { "武穆遗书", "笑傲江湖曲" });
            AssertTrialBonus(20, new[] { "真葵花宝典" });

            ResetRuntime(2, false);
            RuntimeData.Instance.GameMode = "hard";
            items = new List<Item>();
            RollRoleService.MakeZhoumuAndShilianBonus(items);
            Assert.That(items.Count, Is.EqualTo(2));
            Assert.That(new[] { "佛光普照", "百变千幻云雾十三式秘籍", "反两仪刀法", "伏魔杖法" }, Has.Member(items[0].Name));
            Assert.That(new[] { "灭仙爪", "倚天剑", "屠龙刀", "打狗棒" }, Has.Member(items[1].Name));

            ResetRuntime(3, false);
            RuntimeData.Instance.GameMode = "hard";
            items = new List<Item>();
            RollRoleService.MakeZhoumuAndShilianBonus(items);
            Assert.That(items.Count, Is.EqualTo(2));
            Assert.That(new[] { "隔空取物", "妙手仁心", "飞向天际", "血刀" }, Has.Member(items[0].Name));
            Assert.That(new[] { "仙丽雅的项链", "李延宗的项链", "王语嫣的武学概要", "神木王鼎" }, Has.Member(items[1].Name));

            ResetRuntime(4, false);
            RuntimeData.Instance.GameMode = "hard";
            items = new List<Item>();
            RollRoleService.MakeZhoumuAndShilianBonus(items);
            Assert.That(items.Count, Is.EqualTo(2));
            Assert.That(new[] { "碎裂的怒吼", "沾衣十八跌", "灵心慧质", "不老长春功法" }, Has.Member(items[0].Name));
            Assert.That(new[] { "仙丽雅的项链", "李延宗的项链", "王语嫣的武学概要", "神木王鼎" }, Has.Member(items[1].Name));
        }

        [Test]
        public void MakeRandomConditionAddsFortyPointsAcrossTenAttributes()
        {
            Role role = Role.Generate("主角");
            int before = SumAttributes(role);
            RollRoleService.MakeRandomCondition(role);
            int after = SumAttributes(role);
            Assert.That(after - before, Is.EqualTo(3 * 10 + 10 * 1));
        }

        private static int SumAttributes(Role role)
        {
            return role.gengu + role.bili + role.fuyuan + role.shenfa + role.dingli + role.wuxing
                + role.quanzhang + role.jianfa + role.daofa + role.qimen;
        }

        private static void AssertTrialBonus(int roleCount, string[] expectedBonus)
        {
            ResetRuntime(1, false);
            RuntimeData.Instance.GameMode = "hard";
            RuntimeData.Instance.TrialRoles = string.Join("#", Enumerable.Repeat("角色", roleCount));
            List<Item> items = new List<Item>();
            RollRoleService.MakeZhoumuAndShilianBonus(items);
            CollectionAssert.AreEqual(expectedBonus, items.Select(i => i.Name).ToArray(), "trial count " + roleCount);
        }

        private static void ResetRuntime(int round, bool autoSaveOnly)
        {
            RuntimeData.Instance.KeyValues.Clear();
            RuntimeData.Instance.Round = round;
            RuntimeData.Instance.AutoSaveOnly = autoSaveOnly;
            RuntimeData.Instance.GameMode = "normal";
            RuntimeData.Instance.FriendlyFire = false;
            RuntimeData.Instance.maleName = "测试侠";
            RuntimeData.Instance.TrialRoles = string.Empty;
        }

        private static void EnsureResourceData()
        {
            if (ResourceManager.Get<Role>("主角") != null)
            {
                return;
            }
            ModInfo previous = GlobalData.CurrentMod;
            GlobalData.CurrentMod = null;
            ResourceManager.ResetInitFlag();
            ResourceManager.Init();
            GlobalData.CurrentMod = previous;
        }

        private static void CompareCase(LuaFunction runCase, int round, bool autoSaveOnly, int difficultyChoice, int[] answers, string label, bool compareItems)
        {
            RollRoleService service = new RollRoleService();
            ResetRuntime(round, autoSaveOnly);
            service.SelectHeadKey = "头像.主角";
            service.Start(round, autoSaveOnly);
            for (int i = 0; i <= 9; i++)
            {
                service.Results.Add(0);
            }
            for (int i = 1; i <= 7; i++)
            {
                service.Results[i] = answers[i];
            }
            service.Results[8] = difficultyChoice;
            service.MakeBeginningCondition();

            object[] results = runCase.Call(round, autoSaveOnly, difficultyChoice,
                answers[1], answers[2], answers[3], answers[4], answers[5], answers[6], answers[7]);
            LuaTable lua = (LuaTable)results[0];
            try
            {
                Role role = service.MakeRole;
                Assert.That(role.hp, Is.EqualTo(GetInt(lua, "hp")), label + " hp");
                Assert.That(role.maxhp, Is.EqualTo(GetInt(lua, "maxhp")), label + " maxhp");
                Assert.That(role.mp, Is.EqualTo(GetInt(lua, "mp")), label + " mp");
                Assert.That(role.maxmp, Is.EqualTo(GetInt(lua, "maxmp")), label + " maxmp");
                Assert.That(role.gengu, Is.EqualTo(GetInt(lua, "gengu")), label + " gengu");
                Assert.That(role.bili, Is.EqualTo(GetInt(lua, "bili")), label + " bili");
                Assert.That(role.fuyuan, Is.EqualTo(GetInt(lua, "fuyuan")), label + " fuyuan");
                Assert.That(role.shenfa, Is.EqualTo(GetInt(lua, "shenfa")), label + " shenfa");
                Assert.That(role.dingli, Is.EqualTo(GetInt(lua, "dingli")), label + " dingli");
                Assert.That(role.wuxing, Is.EqualTo(GetInt(lua, "wuxing")), label + " wuxing");
                Assert.That(role.quanzhang, Is.EqualTo(GetInt(lua, "quanzhang")), label + " quanzhang");
                Assert.That(role.jianfa, Is.EqualTo(GetInt(lua, "jianfa")), label + " jianfa");
                Assert.That(role.daofa, Is.EqualTo(GetInt(lua, "daofa")), label + " daofa");
                Assert.That(role.qimen, Is.EqualTo(GetInt(lua, "qimen")), label + " qimen");
                Assert.That(service.MakeMoney, Is.EqualTo(GetInt(lua, "money")), label + " money");
                Assert.That(role.TalentValue, Is.EqualTo(GetString(lua, "talent")), label + " talent");
                Assert.That(role.Animation, Is.EqualTo(GetString(lua, "animation")), label + " animation");
                Assert.That(role.Head, Is.EqualTo(GetString(lua, "head")), label + " head");
                Assert.That(role.Name, Is.EqualTo(GetString(lua, "name")), label + " name");
                Assert.That(role.InternalSkills[0].level, Is.EqualTo(GetInt(lua, "internalLevel")), label + " internalLevel");
                Assert.That(RuntimeData.Instance.GameMode, Is.EqualTo(GetString(lua, "mode")), label + " mode");
                Assert.That(RuntimeData.Instance.FriendlyFire, Is.EqualTo(GetBool(lua, "friendly")), label + " friendly");
                Assert.That(RuntimeData.Instance.AutoSaveOnly, Is.EqualTo(GetBool(lua, "autosave")), label + " autosave");
                if (compareItems)
                {
                    string[] expectedItems = GetString(lua, "items").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    string[] actualItems = service.MakeItems.Select(i => i.Name).ToArray();
                    CollectionAssert.AreEqual(expectedItems, actualItems, label + " items");
                }
            }
            finally
            {
                lua.Dispose();
            }
        }

        private static int GetInt(LuaTable table, string key)
        {
            return Convert.ToInt32(table.Get<string, object>(key), CultureInfo.InvariantCulture);
        }

        private static string GetString(LuaTable table, string key)
        {
            return table.Get<string, string>(key) ?? string.Empty;
        }

        private static bool GetBool(LuaTable table, string key)
        {
            return table.Get<string, bool>(key);
        }

        private static string EscapeLuaString(string text)
        {
            return (text ?? string.Empty).Replace("\\", "\\\\").Replace("'", "\\'");
        }

        private static string BuildLuaHarness(Role baseRole)
        {
            string script = @"
baseRole = {
  hp = __HP__, maxhp = __MAXHP__, mp = __MP__, maxmp = __MAXMP__,
  gengu = __GENGU__, bili = __BILI__, fuyuan = __FUYUAN__, shenfa = __SHENFA__,
  dingli = __DINGLI__, wuxing = __WUXING__, quanzhang = __QUANZHANG__,
  jianfa = __JIANFA__, daofa = __DAofa__, qimen = __QIMEN__,
  TalentValue = '__TALENT__', Animation = '__ANIMATION__', Head = '', Name = '',
  InternalSkills = { [0] = { level = __INTERNAL_LEVEL__, SetLevel = function(self, lv) self.level = lv end } }
}
local function newRole()
  local r = {}
  for k, v in pairs(baseRole) do
    if k == 'InternalSkills' then
      r[k] = { [0] = { level = baseRole.InternalSkills[0].level, SetLevel = function(self, lv) self.level = lv end } }
    else
      r[k] = v
    end
  end
  return r
end
local runtime = { Round = 1, AutoSaveOnly = false, GameMode = 'normal', FriendlyFire = false, maleName = '测试侠' }
CS = { Game = {
  Core = {
    RuntimeData = { Instance = runtime },
    AudioManager = { Instance = { Play = function() end } },
    LuaTool = {},
    CommonSettings = { adjustAttr = function(role, key, value) role[key] = (role[key] or 0) + value end }
  },
  Items = { Item = { GetItem = function(key) return key end } },
  Roles = { Role = { Generate = function() return newRole() end } }
}, UnityEngine = { Debug = {} } }
subject = {
  results = { Clear = function() end },
  LoadSelection = function() end,
  selectHeadKey = '头像.主角',
  GenerateEmptyItems = function()
    return { Clear = function() end, Add = function(self, item) table.insert(self, item) end }
  end,
  MakeZhoumuAndShilianBonus = function() end
}
function runCase(round, autoSaveOnly, difficultyChoice, a1, a2, a3, a4, a5, a6, a7)
  runtime.Round = round
  runtime.AutoSaveOnly = autoSaveOnly
  runtime.GameMode = 'normal'
  runtime.FriendlyFire = false
  runtime.maleName = '测试侠'
  subject.results = { Clear = function() end }
  ROLLROLE_start(subject)
  subject.results = { [0] = 0, a1, a2, a3, a4, a5, a6, a7, difficultyChoice, 0 }
  ROLLROLE_MakeBeginningCondition(subject)
  local r = subject.makeRole
  return {
    hp = r.hp, maxhp = r.maxhp, mp = r.mp, maxmp = r.maxmp,
    gengu = r.gengu, bili = r.bili, fuyuan = r.fuyuan, shenfa = r.shenfa,
    dingli = r.dingli, wuxing = r.wuxing, quanzhang = r.quanzhang,
    jianfa = r.jianfa, daofa = r.daofa, qimen = r.qimen,
    money = subject.makeMoney,
    talent = r.TalentValue,
    animation = r.Animation,
    head = r.Head,
    name = r.Name,
    internalLevel = r.InternalSkills[0].level,
    items = table.concat(subject.makeItems, '\n'),
    mode = runtime.GameMode,
    friendly = runtime.FriendlyFire,
    autosave = runtime.AutoSaveOnly
  }
end
";
            script = script.Replace("__HP__", baseRole.hp.ToString(CultureInfo.InvariantCulture));
            script = script.Replace("__MAXHP__", baseRole.maxhp.ToString(CultureInfo.InvariantCulture));
            script = script.Replace("__MP__", baseRole.mp.ToString(CultureInfo.InvariantCulture));
            script = script.Replace("__MAXMP__", baseRole.maxmp.ToString(CultureInfo.InvariantCulture));
            script = script.Replace("__GENGU__", baseRole.gengu.ToString(CultureInfo.InvariantCulture));
            script = script.Replace("__BILI__", baseRole.bili.ToString(CultureInfo.InvariantCulture));
            script = script.Replace("__FUYUAN__", baseRole.fuyuan.ToString(CultureInfo.InvariantCulture));
            script = script.Replace("__SHENFA__", baseRole.shenfa.ToString(CultureInfo.InvariantCulture));
            script = script.Replace("__DINGLI__", baseRole.dingli.ToString(CultureInfo.InvariantCulture));
            script = script.Replace("__WUXING__", baseRole.wuxing.ToString(CultureInfo.InvariantCulture));
            script = script.Replace("__QUANZHANG__", baseRole.quanzhang.ToString(CultureInfo.InvariantCulture));
            script = script.Replace("__JIANFA__", baseRole.jianfa.ToString(CultureInfo.InvariantCulture));
            script = script.Replace("__DAofa__", baseRole.daofa.ToString(CultureInfo.InvariantCulture));
            script = script.Replace("__QIMEN__", baseRole.qimen.ToString(CultureInfo.InvariantCulture));
            script = script.Replace("__TALENT__", EscapeLuaString(baseRole.TalentValue));
            script = script.Replace("__ANIMATION__", EscapeLuaString(baseRole.Animation));
            script = script.Replace("__INTERNAL_LEVEL__", baseRole.InternalSkills[0].level.ToString(CultureInfo.InvariantCulture));
            return script;
        }
    }
}
