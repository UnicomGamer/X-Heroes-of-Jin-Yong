using System;
using System.Collections;
using System.Collections.Generic;
using Game.Core;
using Game.Items;

namespace Game.Core.Scripting
{
	/// <summary>
	/// ILuaRuntime 的 xLua 实现：把 Data 层的 LuaManager 转发到静态 LuaScriptRuntime。
	/// 位于含 xLua 类型引用的 Core/Scripting 目录（最终随 Game.UI 一起承载 XLua 边界）。
	/// </summary>
	public sealed class XluaScriptRuntimeAdapter : ILuaRuntime
	{
		public void Init(bool forceReset)
		{
			LuaScriptRuntime.Init(forceReset);
		}

		public object[] Call(string functionName, params object[] paras)
		{
			return LuaScriptRuntime.Call(functionName, paras);
		}

		public T Call<T>(string functionName, params object[] paras)
		{
			return LuaScriptRuntime.Call<T>(functionName, paras);
		}

		public int CallWithIntReturn(string functionName, params object[] paras)
		{
			return LuaScriptRuntime.CallWithIntReturn(functionName, paras);
		}

		public Dictionary<string, object> ReadGlobalTable(string functionName)
		{
			return LuaScriptRuntime.ReadGlobalTable(functionName);
		}

		public bool HasGlobalFunction(string functionName)
		{
			return LuaScriptRuntime.HasGlobalFunction(functionName);
		}

		public object CreateScriptTable(IEnumerable items)
		{
			return LuaScriptRuntime.CreateScriptTable(items);
		}

		public List<string> ReadStringList(object scriptTable)
		{
			return LuaScriptRuntime.ReadStringList(scriptTable);
		}

		public CommonSettings.IntCallBack MakeIntCallback(object scriptFunction)
		{
			return LuaScriptRuntime.MakeIntCallback(scriptFunction);
		}

		public IDisposable BeginItemResultView(ItemResult result, out object luaResult)
		{
			return LuaScriptRuntime.BeginItemResultView(result, out luaResult);
		}
	}
}
