using NUnit.Framework;
using UnityEngine;
using XLua;

namespace Game.Tests
{
    public class RollRoleLuaTests
    {
        [TestCase(1, false, 0, "normal", false)]
        [TestCase(1, false, 1, "hard", false)]
        [TestCase(1, false, 2, "crazy", false)]
        [TestCase(1, false, 3, "crazy", true)]
        [TestCase(2, false, 0, "hard", false)]
        [TestCase(2, false, 1, "crazy", false)]
        [TestCase(2, true, 0, "crazy", true)]
        public void ResetGeneratesCharacterForAvailableDifficulties(int round, bool autoSaveOnly, int choice, string mode, bool expectedAutoSave)
        {
            using (var lua = new LuaEnv())
            {
                lua.Global.Set("testRound", round);
                lua.Global.Set("testAutoSave", autoSaveOnly);
                lua.Global.Set("testChoice", choice);
                // Isolate C# and UI side effects while executing the real creation and reroll functions.
                lua.DoString(@"
local runtime = { Round = testRound, AutoSaveOnly = testAutoSave, maleName = 'Test' }
CS = { Game = {
    Core = {
        RuntimeData = { Instance = runtime },
        AudioManager = { Instance = { Play = function() end } },
        LuaTool = {},
        CommonSettings = { adjustAttr = function(role, key, value) role[key] = role[key] + value end }
    },
    Items = { Item = { GetItem = function(key) return key end } },
    Roles = { Role = { Generate = function()
        return setmetatable({ TalentValue = '' }, { __index = function() return 0 end })
    end } }
}, UnityEngine = { Debug = {} } }
local toggle = { SetActive = function(self, value) self.active = value end }
subject = {
    results = { [0]=0, 0, 0, 0, 0, 0, 0, 0, testChoice, Clear = function() end },
    selectHeadKey = '头像.主角',
    LoadSelection = function() end,
    GenerateEmptyItems = function()
        return { Clear = function() end, Add = function(self, item) table.insert(self, item) end }
    end,
    MakeZhoumuAndShilianBonus = function(self) self.bonusApplied = true end,
    RoleConfirmButtonObj = toggle, RoleResetButtonObj = toggle,
    rolePanelObj = { transform = { Find = function() return { gameObject = toggle } end } },
    rolePanel = { Show = function(self, role) self.shownRole = role end }
}
");
                lua.DoString(Resources.Load<TextAsset>("textassets/lua/jygame/rollrole.lua").text, "jygame/rollrole.lua");
                var result = lua.DoString(@"
ROLLROLE_start(subject)
ROLLROLE_Reset(subject)
return CS.Game.Core.RuntimeData.Instance.GameMode,
       CS.Game.Core.RuntimeData.Instance.AutoSaveOnly,
       CS.Game.Core.RuntimeData.Instance.FriendlyFire,
       subject.makeMoney,
       subject.bonusApplied,
       subject.rolePanel.shownRole == subject.makeRole
");
                Assert.That(result[0], Is.EqualTo(mode));
                Assert.That(result[1], Is.EqualTo(expectedAutoSave));
                Assert.That(result[2], Is.EqualTo(mode != "normal"));
                Assert.That(System.Convert.ToInt32(result[3]), Is.EqualTo(6100));
                Assert.That(result[4], Is.True);
                Assert.That(result[5], Is.True);
            }
        }
    }
}
