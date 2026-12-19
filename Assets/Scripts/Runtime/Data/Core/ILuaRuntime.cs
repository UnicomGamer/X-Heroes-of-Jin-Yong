using System;
using System.Collections;
using System.Collections.Generic;
using Game.Items;

namespace Game.Core
{
	/// <summary>
	/// Data 层的脚本运行时抽象：业务入口 LuaManager 通过它转发到具体实现（当前 xLua 适配器位于 Game.UI 的 Core/Scripting）。
	/// </summary>
	public interface ILuaRuntime
	{
		void Init(bool forceReset);

		object[] Call(string functionName, params object[] paras);

		T Call<T>(string functionName, params object[] paras);

		int CallWithIntReturn(string functionName, params object[] paras);

		Dictionary<string, object> ReadGlobalTable(string functionName);

		bool HasGlobalFunction(string functionName);

		object CreateScriptTable(IEnumerable items);

		List<string> ReadStringList(object scriptTable);

		CommonSettings.IntCallBack MakeIntCallback(object scriptFunction);

		IDisposable BeginItemResultView(ItemResult result, out object luaResult);
	}
}
