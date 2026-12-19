using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Data
{
	/// <summary>
	/// 领域资源表的统一内存注册表（R5 从 ResourceManager 下沉）：
	/// Data 层类型只依赖本类，Resource/ResourceManager 负责加载 XML/AB 并写入这里。
	/// </summary>
	public static class DataRegistry
	{
		private static readonly Dictionary<Type, Dictionary<string, object>> _values = new Dictionary<Type, Dictionary<string, object>>();

		public static T Get<T>(string key)
		{
			foreach (Type key2 in _values.Keys)
			{
				if (typeof(T) == key2 && _values[key2].ContainsKey(key))
				{
					return (T)_values[key2][key];
				}
			}
			return default(T);
		}

		public static IEnumerable<T> GetAll<T>()
		{
			if (_values.ContainsKey(typeof(T)))
			{
				return _values[typeof(T)].Values.Cast<T>();
			}
			return null;
		}

		public static T GetRandom<T>()
		{
			return (T)_values[typeof(T)].Values.ToList()[Tools.GetRandomInt(0, _values[typeof(T)].Count - 1)];
		}

		public static T GetRandomInCondition<T>(CommonSettings.JudgeCallback judgeCallback, int retryTime = 100)
		{
			int num = 0;
			T random;
			do
			{
				num++;
				if (num > retryTime)
				{
					return default(T);
				}
				random = GetRandom<T>();
			}
			while (!judgeCallback(random));
			return random;
		}

		public static void Add<T>(string pk, object obj)
		{
			Dictionary<string, object> dictionary = ((!_values.ContainsKey(typeof(T))) ? new Dictionary<string, object>() : _values[typeof(T)]);
			dictionary[pk] = obj;
			if (!_values.ContainsKey(typeof(T)))
			{
				_values.Add(typeof(T), dictionary);
			}
		}

		public static bool Contains<T>(string pk)
		{
			return _values.ContainsKey(typeof(T)) && _values[typeof(T)].ContainsKey(pk);
		}

		public static void Clear()
		{
			_values.Clear();
		}
	}
}
