using Game.Core.Scripting;

namespace Game.Core
{
	/// <summary>
	/// 脚本业务入口：只负责 Call 语义封装与生命周期转发，不引用 xLua 类型。
	/// 具体的 LuaEnv 生命周期、加载器与原始调用由 Game.Core.Scripting.LuaScriptRuntime 承担；
	/// 配置读取由类型化的 GameConfig 承担；未来切换 HybridCLR 时主要替换运行时封装层。
	/// </summary>
	public static class LuaManager
	{
		public static void Reload()
		{
			Init(true);
		}

		public static void Init(bool forceReset = false)
		{
			if (forceReset)
			{
				GameConfig.ResetToDefaults();
			}
			LuaScriptRuntime.Init(forceReset);
			if (forceReset)
			{
				GameConfig.LoadLegacyLuaOverridesIfNeeded();
			}
		}

		public static object[] Call(string functionName, params object[] paras)
		{
			return LuaScriptRuntime.Call(functionName, paras);
		}

		public static T Call<T>(string functionName, params object[] paras)
		{
			return LuaScriptRuntime.Call<T>(functionName, paras);
		}

		public static int CallWithIntReturn(string functionName, params object[] paras)
		{
			return LuaScriptRuntime.CallWithIntReturn(functionName, paras);
		}
	}
}
