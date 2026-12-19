using Game.Core;
using Game.Save;

namespace Game.Assets
{
	/// <summary>Mod 资源根路径（R5 从 Game.Mod.ModManager 内联，避免 Resource 层依赖 Mod.Loader）。</summary>
	public static class ResourcePaths
	{
		public static string ModBaseUrl
		{
			get
			{
				return "file:///" + CommonSettings.persistentDataPath + "/modcache/" + GlobalData.CurrentMod.key + "/";
			}
		}

		public static string ModBaseUrlPath
		{
			get
			{
				return CommonSettings.persistentDataPath + "/modcache/" + GlobalData.CurrentMod.key + "/";
			}
		}
	}
}
