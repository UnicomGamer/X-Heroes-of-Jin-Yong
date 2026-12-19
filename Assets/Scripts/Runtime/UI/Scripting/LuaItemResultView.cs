using System;
using System.Collections.Generic;
using XLua;
using Game.Combat;
using Game.Items;

namespace Game.Core.Scripting
{
	/// <summary>
	/// 旧 Mod Lua 的 ItemResult 兼容视图：ItemResult.data 已从 LuaTable 改为 C# ItemResultData，
	/// 视图把字段与 data 展开成 Lua 侧可读写形态（data 为真实 Lua 表），回调结束后同步回原对象。
	/// </summary>
	internal sealed class LuaItemResultView : IDisposable
	{
		private readonly ItemResult target;

		public int Hp;

		public int Mp;

		public int DescPoisonLevel;

		public int DescPoisonDuration;

		public int Balls;

		public int MaxHp;

		public int MaxMp;

		public string UpgradeSkill;

		public string UpgradeInternalSkill;

		public IEnumerable<Buff> Buffs;

		public LuaTable data;

		public LuaItemResultView(ItemResult target)
		{
			this.target = target;
			Hp = target.Hp;
			Mp = target.Mp;
			DescPoisonLevel = target.DescPoisonLevel;
			DescPoisonDuration = target.DescPoisonDuration;
			Balls = target.Balls;
			MaxHp = target.MaxHp;
			MaxMp = target.MaxMp;
			UpgradeSkill = target.UpgradeSkill;
			UpgradeInternalSkill = target.UpgradeInternalSkill;
			Buffs = target.Buffs;
			if (!LuaScriptRuntime.IsInitialized)
			{
				LuaScriptRuntime.Init();
			}
			data = LuaTool.CreateLuaTable();
			if (target.data != null)
			{
				foreach (KeyValuePair<string, object> entry in target.data.Entries)
				{
					data.Set<string, object>(entry.Key, entry.Value);
				}
			}
		}

		public void Dispose()
		{
			target.Hp = Hp;
			target.Mp = Mp;
			target.DescPoisonLevel = DescPoisonLevel;
			target.DescPoisonDuration = DescPoisonDuration;
			target.Balls = Balls;
			target.MaxHp = MaxHp;
			target.MaxMp = MaxMp;
			target.UpgradeSkill = UpgradeSkill;
			target.UpgradeInternalSkill = UpgradeInternalSkill;
			target.Buffs = Buffs;
			if (target.data == null)
			{
				return;
			}
			target.data.Clear();
			if (data == null)
			{
				return;
			}
			data.ForEach(delegate(object key, object value)
			{
				if (key != null)
				{
					target.data.Set(key.ToString(), value);
				}
			});
		}
	}
}
