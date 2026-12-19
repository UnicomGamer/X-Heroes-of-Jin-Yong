using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using XLua;
using Game.Core;
using Game.Items;
using Game.Mod;
using Game.Save;
using Game.Assets;

namespace Game.Core.Scripting
{
	/// <summary>
	/// xLua 运行时封装层：只负责 LuaEnv 生命周期、模块加载器、原始调用与表/函数转换。
	/// 业务入口在 Game.Core.LuaManager；Core/Scripting 之外的本体代码不应直接引用 xLua 类型。
	/// 未来切换 HybridCLR / 移除 xLua 时替换本层实现即可。
	/// </summary>
	public static class LuaScriptRuntime
	{
		private static readonly string[] files = new string[2] { "main.lua", "test.lua" };

		private static bool _inited = false;

		private static LuaEnv _lua;

		/// <summary>当前 LuaEnv；未初始化时为 null（与拆分前的 LuaManager._lua 语义一致）。</summary>
		internal static LuaEnv Env
		{
			get
			{
				return _lua;
			}
		}

		public static bool IsInitialized
		{
			get
			{
				return _inited;
			}
		}

		public static byte[] JyGameLuaLoader(ref string path)
		{
			if (CommonSettings.MOD_MODE && path.StartsWith("jygame/", StringComparison.Ordinal))
			{
				string file = Path.Combine(ModManager.ModBaseUrlPath, "lua", path.Substring("jygame/".Length));
				string source = File.ReadAllText(file);
				return Encoding.UTF8.GetBytes(GlobalData.CurrentMod.enc ? SaveManager.crcm(source) : source);
			}
			TextAsset script = Resources.Load<TextAsset>("textassets/lua/" + path);
			return script == null ? null : script.bytes;
		}

		public static void Init(bool forceReset = false)
		{
			if (forceReset)
			{
				_inited = false;
				_lua?.Dispose();
				_lua = null;
			}
			if (_inited)
			{
				return;
			}
			_lua = new LuaEnv();
			_lua.AddLoader(JyGameLuaLoader);
			try
			{
				foreach (string file in files)
				{
					_lua.DoString($"require 'jygame/{file}'");
				}
				_inited = true;
				using (LuaTable scripts = Call<LuaTable>("ROOT_getLuaFiles"))
				{
					scripts.ForEach<object, string>((key, file) => _lua.DoString($"require 'jygame/{file}'"));
				}
			}
			catch
			{
				_inited = false;
				_lua.Dispose();
				_lua = null;
				throw;
			}
		}

		public static object[] Call(string functionName, params object[] paras)
		{
			if (!_inited)
			{
				Init();
			}
			LuaFunction luaFunction = _lua.Global.Get<LuaFunction>(functionName);
			if (luaFunction == null)
			{
				Debug.LogError("调用了未定义的lua 函数:" + functionName);
				return null;
			}
			return luaFunction.Call(paras);
		}

		public static T Call<T>(string functionName, params object[] paras)
		{
			if (!_inited)
			{
				Init();
			}
			LuaFunction luaFunction = _lua.Global.Get<LuaFunction>(functionName);
			if (luaFunction == null)
			{
				Debug.LogError("调用了未定义的lua 函数:" + functionName);
				return default(T);
			}
			object[] array = luaFunction.Call(paras);
			if (array.Length == 0 || (array[0] is bool && !(bool)array[0]))
			{
				return default(T);
			}
			return (T)array[0];
		}

		public static int CallWithIntReturn(string functionName, params object[] paras)
		{
			if (!_inited)
			{
				Init();
			}
			LuaFunction luaFunction = _lua.Global.Get<LuaFunction>(functionName);
			if (luaFunction == null)
			{
				Debug.LogError("调用了未定义的lua 函数:" + functionName);
				return -1;
			}
			object[] array = luaFunction.Call(paras);
			return Convert.ToInt32(array[0]);
		}

		/// <summary>调用返回 Lua 表的全局函数并展开为 C# 字典（配置表等字符串键数据）。</summary>
		public static Dictionary<string, object> ReadGlobalTable(string functionName)
		{
			using (LuaTable table = Call<LuaTable>(functionName))
			{
				Dictionary<string, object> dictionary = new Dictionary<string, object>();
				if (table == null)
				{
					return dictionary;
				}
				table.ForEach(delegate(object key, object value)
				{
					Debug.Log(key + " : " + value);
					dictionary.Add(key.ToString(), value);
				});
				return dictionary;
			}
		}

		public static bool HasGlobalFunction(string functionName)
		{
			if (!_inited)
			{
				Init();
			}
			using (LuaFunction function = _lua.Global.Get<LuaFunction>(functionName))
			{
				return function != null;
			}
		}

		/// <summary>把 C# 可枚举对象转成真实 Lua 表（以 object 返回，避免调用方接触 xLua 类型）。</summary>
		public static object CreateScriptTable(IEnumerable items)
		{
			return LuaTool.CreateLuaTable(items);
		}

		/// <summary>把 Lua 传入的选项表读取为字符串列表（RollRoleUI.LoadSelection 的 Lua 兼容入口）。</summary>
		public static List<string> ReadStringList(object scriptTable)
		{
			if (scriptTable is LuaTable table)
			{
				return new List<string>(LuaTool.MakeStringArray(table));
			}
			throw new ArgumentException("期望 LuaTable，实际为 " + (scriptTable == null ? "null" : scriptTable.GetType().FullName));
		}

		/// <summary>把 Lua 传入的回调函数包装为 C# 回调委托（RollRoleUI.LoadSelection 的 Lua 兼容入口）。</summary>
		public static CommonSettings.IntCallBack MakeIntCallback(object scriptFunction)
		{
			if (scriptFunction is LuaFunction function)
			{
				return LuaTool.MakeIntCallBack(function);
			}
			throw new ArgumentException("期望 LuaFunction，实际为 " + (scriptFunction == null ? "null" : scriptFunction.GetType().FullName));
		}

		/// <summary>
		/// 创建 ItemResult 的 Lua 兼容视图：传给旧 Mod Lua 回调，回调结束后自动同步回 ItemResult。
		/// </summary>
		public static IDisposable BeginItemResultView(ItemResult result, out object luaResult)
		{
			LuaItemResultView view = new LuaItemResultView(result);
			luaResult = view;
			return view;
		}
	}
}
