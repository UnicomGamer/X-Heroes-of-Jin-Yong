using System.Collections.Generic;
using Game.Core.Scripting;

namespace Game.Core
{
	/// <summary>
	/// 脚本业务入口：负责配置读取缓存与 Call 语义封装，不引用 xLua 类型。
	/// 具体的 LuaEnv 生命周期、加载器与原始调用由 Game.Core.Scripting.LuaScriptRuntime 承担；
	/// 未来切换 HybridCLR 时主要替换运行时封装层。
	/// </summary>
	public static class LuaManager
	{
		private static Dictionary<string, object> _luaConfig;

		public static void Reload()
		{
			_luaConfig = null;
			Init(true);
		}

		public static void Init(bool forceReset = false)
		{
			if (forceReset)
			{
				_luaConfig = null;
			}
			LuaScriptRuntime.Init(forceReset);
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

		public static T GetConfig<T>(string key)
		{
			if (_luaConfig == null)
			{
				_luaConfig = LuaScriptRuntime.ReadGlobalTable("ROOT_getConfigList");
			}
			object obj = _luaConfig[key];
			return (T)obj;
		}

		public static string GetConfig(string key)
		{
			return GetConfig<string>(key);
		}

		public static int GetConfigInt(string key)
		{
			return System.Convert.ToInt32(GetConfig<object>(key));
		}

		public static double GetConfigDouble(string key)
		{
			return System.Convert.ToDouble(GetConfig<object>(key));
		}
	}
}
