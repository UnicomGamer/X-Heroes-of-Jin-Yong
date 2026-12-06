using Game.Core;
using Game.Save;
using NUnit.Framework;
using XLua;

namespace Game.Tests
{
    public class LuaSmokeTests
    {
        [Test]
        public void LuaCanResolveGameAndTweeningAssemblies()
        {
            Assert.That(typeof(LuaManager).Assembly.GetName().Name, Is.EqualTo("Game.Runtime"));
            Assert.That(typeof(DG.Tweening.DOTweenModuleUI).Assembly.GetName().Name, Is.EqualTo("Game.Tweening"));
            using (var lua = new LuaEnv())
            {
                var values = lua.DoString("return CS.Game.Core.CommonSettings.GAME_VERSION, typeof(CS.DG.Tweening.DOTweenModuleUI).Assembly:GetName().Name");
                Assert.That(values[0], Is.EqualTo(CommonSettings.GAME_VERSION));
                Assert.That(values[1], Is.EqualTo("Game.Tweening"));
            }
        }

        [Test]
        public void MissingLuaModuleCanFallThroughToOtherLoaders()
        {
            var previousMod = GlobalData.CurrentMod;
            try
            {
                GlobalData.CurrentMod = null;
                string module = "jygame/missing-module.lua";
                Assert.That(LuaManager.JyGameLuaLoader(ref module), Is.Null);
            }
            finally
            {
                GlobalData.CurrentMod = previousMod;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LuaManagerLoadsMainAndGameplayScripts(bool useTemplateMod)
        {
            var previousMod = GlobalData.CurrentMod;
            try
            {
                GlobalData.CurrentMod = useTemplateMod ? new ModInfo { key = "Template" } : null;
                LuaManager.Reload();
                Assert.That(LuaManager.GetConfig("MAINMENU_MUSIC"), Is.EqualTo("音乐.武侠回忆"));
                using (var files = LuaManager.Call<LuaTable>("ROOT_getLuaFiles"))
                    Assert.That(files.Length, Is.EqualTo(9));
                using (var function = LuaManager._lua.Global.Get<LuaFunction>("ROOT_getConfigList"))
                    Assert.That(function, Is.Not.Null);
            }
            finally
            {
                GlobalData.CurrentMod = previousMod;
                LuaManager.Reload();
            }
        }
    }
}
