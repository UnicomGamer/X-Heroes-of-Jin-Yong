using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;

using UnityEngine;
using XLua;
using Game.Mod;
using Game.Save;
using Game.Assets;

namespace Game.Core
{
	public static class LuaManager
	{
		private static string[] files = new string[2] { "main.lua", "test.lua" };

		private static bool _inited = false;

		public static LuaEnv _lua;

		private static Dictionary<string, object> _luaConfig;

		public static byte[] JyGameLuaLoader(ref string path)
		{
			if (CommonSettings.MOD_MODE && path.StartsWith("jygame/", StringComparison.Ordinal))
			{
				string file = Path.Combine(ModManager.ModBaseUrlPath, "lua", path.Substring("jygame/".Length));
				string source = File.ReadAllText(file);
				return Encoding.UTF8.GetBytes(GlobalData.CurrentMod.enc ? SaveManager.crcm(source) : source);
			}
			var script = Resources.Load<TextAsset>("textassets/lua/" + path);
			return script == null ? null : script.bytes;
		}

		public static void Reload()
		{
			_luaConfig = null;
			Init(true);
		}

		public static void Init(bool forceReset = false)
		{
			if (forceReset)
			{
				_inited = false;
				_luaConfig = null;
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

		public static T GetConfig<T>(string key)
		{
			if (_luaConfig == null)
			{
				LuaTable luaTable = Call<LuaTable>("ROOT_getConfigList", new object[0]);
				_luaConfig = new Dictionary<string, object>();
				luaTable.ForEach(delegate(object key2, object value)
				{
					Debug.Log(key2 + " : " + value);
					_luaConfig.Add(key2.ToString(), value);
				});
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
			return Convert.ToInt32(GetConfig<object>(key));
		}

		public static double GetConfigDouble(string key)
		{
			return Convert.ToDouble(GetConfig<object>(key));
		}
	}
}
