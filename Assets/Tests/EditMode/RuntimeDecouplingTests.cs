using System.Collections.Generic;
using Game.Core;
using Game.Core.Scripting;
using Game.Items;
using Game.Mod.Adapters;
using Game.Quest;
using Game.Save;
using NUnit.Framework;
using XLua;

namespace Game.Tests
{
    public class RuntimeDecouplingTests
    {
        [Test]
        public void ItemResultDataWorksWithoutLuaInitialized()
        {
            var result = new ItemResult();
            result.data.Set("dingli", 5.0);
            Assert.That(result.data.ContainsKey("dingli"), Is.True);
            Assert.That(result.data["dingli"], Is.EqualTo(5.0));
            result.data["dingli"] = null;
            Assert.That(result.data.ContainsKey("dingli"), Is.False);
        }

        [Test]
        public void LuaScriptRuntimeBridgesObjectTypedSelectionArguments()
        {
            using (var lua = new LuaEnv())
            {
                var table = (LuaTable)lua.DoString("return {'选项一', '选项二'}")[0];
                Assert.That(LuaScriptRuntime.ReadStringList(table), Is.EqualTo(new[] { "选项一", "选项二" }));
                var function = (LuaFunction)lua.DoString("return function(index) chosen = index end")[0];
                var callback = LuaScriptRuntime.MakeIntCallback(function);
                callback(1);
                Assert.That(System.Convert.ToInt32(lua.Global.Get<object>("chosen")), Is.EqualTo(1));
            }
        }

        [Test]
        public void LuaScriptRuntimeCreatesRealLuaTableForBattleSprites()
        {
            var previousMod = GlobalData.CurrentMod;
            try
            {
                GlobalData.CurrentMod = null;
                LuaManager.Reload();
                object table = LuaScriptRuntime.CreateScriptTable(new List<string> { "甲", "乙" });
                Assert.That(table, Is.InstanceOf<LuaTable>());
                var luaTable = (LuaTable)table;
                Assert.That(luaTable.ContainsKey("0"), Is.True);
                Assert.That(luaTable.Get<string, string>("0"), Is.EqualTo("甲"));
                Assert.That(luaTable.Get<string, string>("1"), Is.EqualTo("乙"));
                luaTable.Dispose();
            }
            finally
            {
                GlobalData.CurrentMod = previousMod;
                LuaManager.Reload();
            }
        }

        [Test]
        public void LuaAdapterItemCallbacksSyncThroughCSharpContainer()
        {
            var previousMod = GlobalData.CurrentMod;
            try
            {
                GlobalData.CurrentMod = null;
                LuaManager.Reload();
                var adapter = new LuaExtensionAdapter();
                var result = new ItemResult();
                adapter.OnTryUse(null, null, new Trigger { Name = "清除所有BUFF", ArgvsString = "" }, result);
                Assert.That(result.data.ContainsKey("clearbuffs"), Is.True);
                Assert.That(result.data.Get("clearbuffs"), Is.EqualTo(true));
            }
            finally
            {
                GlobalData.CurrentMod = previousMod;
                LuaManager.Reload();
            }
        }
    }
}
