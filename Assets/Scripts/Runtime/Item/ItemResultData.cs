using System.Collections.Generic;

namespace Game.Items
{
	/// <summary>
	/// 物品扩展词条数据容器（原 ItemResult.data 的 LuaTable）。
	/// 只承载扩展回调之间传递的键值数据；C# 默认实现与旧 Mod Lua 适配器共用同一份语义。
	/// </summary>
	public class ItemResultData
	{
		private readonly Dictionary<string, object> values = new Dictionary<string, object>();

		public int Count
		{
			get
			{
				return values.Count;
			}
		}

		public IEnumerable<KeyValuePair<string, object>> Entries
		{
			get
			{
				return values;
			}
		}

		public object this[string key]
		{
			get
			{
				values.TryGetValue(key, out object value);
				return value;
			}
			set
			{
				if (value == null)
				{
					values.Remove(key);
				}
				else
				{
					values[key] = value;
				}
			}
		}

		public void Set(string key, object value)
		{
			this[key] = value;
		}

		public object Get(string key)
		{
			return this[key];
		}

		public bool ContainsKey(string key)
		{
			return values.ContainsKey(key);
		}

		public void Clear()
		{
			values.Clear();
		}
	}
}
