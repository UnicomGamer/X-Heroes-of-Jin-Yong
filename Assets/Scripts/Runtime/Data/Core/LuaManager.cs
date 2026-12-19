using System;
using System.Collections;
using System.Collections.Generic;

namespace Game.Core
{
	/// <summary>
	/// 脚本业务入口：只负责 Call 语义封装与生命周期转发，不引用 xLua 类型。
	/// 具体的 LuaEnv 生命周期、加载器与原始调用由 ILuaRuntime 实现（当前为 Game.UI 的 XluaScriptRuntimeAdapter）承担；
	/// 配置读取由类型化的 GameConfig 承担；未来切换 HybridCLR 时主要替换运行时封装层。
	/// </summary>
	public static class LuaManager
	{
		private static ILuaRuntime _runtime;

		private static ILuaRuntime Runtime
		{
			get
			{
				if (_runtime == null)
				{
					_runtime = CreateRuntime();
					if (_runtime == null)
					{
						throw new InvalidOperationException("未找到 ILuaRuntime 实现（期望 Game.Core.Scripting.XluaScriptRuntimeAdapter）");
					}
				}
				return _runtime;
			}
		}

		private static ILuaRuntime CreateRuntime()
		{
			Type type = Type.GetType("Game.Core.Scripting.XluaScriptRuntimeAdapter, Game.UI")
				?? Type.GetType("Game.Core.Scripting.XluaScriptRuntimeAdapter, Game.Legacy");
			if (type == null)
			{
				foreach (System.Reflection.Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
				{
					type = assembly.GetType("Game.Core.Scripting.XluaScriptRuntimeAdapter", false);
					if (type != null)
					{
						break;
					}
				}
			}
			return type == null ? null : (ILuaRuntime)Activator.CreateInstance(type);
		}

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
			Runtime.Init(forceReset);
			if (forceReset && CommonSettings.MOD_MODE)
			{
				Dictionary<string, object> values = Runtime.ReadGlobalTable("ROOT_getConfigList");
				if (values != null && values.Count > 0)
				{
					GameConfig.ApplyLegacyOverrides(values);
				}
			}
		}

		public static object[] Call(string functionName, params object[] paras)
		{
			return Runtime.Call(functionName, paras);
		}

		public static T Call<T>(string functionName, params object[] paras)
		{
			return Runtime.Call<T>(functionName, paras);
		}

		public static int CallWithIntReturn(string functionName, params object[] paras)
		{
			return Runtime.CallWithIntReturn(functionName, paras);
		}

		public static Dictionary<string, object> ReadGlobalTable(string functionName)
		{
			return Runtime.ReadGlobalTable(functionName);
		}

		public static bool HasGlobalFunction(string functionName)
		{
			return Runtime.HasGlobalFunction(functionName);
		}

		public static object CreateScriptTable(IEnumerable items)
		{
			return Runtime.CreateScriptTable(items);
		}

		public static List<string> ReadStringList(object scriptTable)
		{
			return Runtime.ReadStringList(scriptTable);
		}

		public static CommonSettings.IntCallBack MakeIntCallback(object scriptFunction)
		{
			return Runtime.MakeIntCallback(scriptFunction);
		}

		public static IDisposable BeginItemResultView(Items.ItemResult result, out object luaResult)
		{
			return Runtime.BeginItemResultView(result, out luaResult);
		}
	}
}
