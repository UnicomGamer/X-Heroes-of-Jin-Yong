using Game.Assets;
using Game.Core;
using Game.Roles;
using Game.Save;
using NUnit.Framework;

namespace Game.Tests
{
    public class ResourceCatalogTests
    {
        [Test]
        public void EditorLoadsBuiltinRoleAndMapCatalogWithoutAssetBundles()
        {
            var previousMod = GlobalData.CurrentMod;
            try
            {
                GlobalData.CurrentMod = null;
                LuaManager.Reload();
                ResourceManager.ResetInitFlag();
                ResourceManager.Init();
                Assert.That(ResourceManager.Get<Role>("主角"), Is.Not.Null);
                Assert.That(ResourceManager.GetAll<Game.Maps.Map>(), Is.Not.Empty);
            }
            finally
            {
                GlobalData.CurrentMod = previousMod;
                LuaManager.Reload();
                ResourceManager.ResetInitFlag();
            }
        }
    }
}
