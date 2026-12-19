using System;
using System.Globalization;
using Game.Combat;
using Game.Items;
using Game.Mod.Abstraction;
using Game.Quest;
using Game.Roles;
using UnityEngine;

namespace Game.Mod.Defaults
{
	/// <summary>
	/// item.lua 默认示例行为的内联实现。
	/// 扩展词条数据沿用 ItemResult.data（LuaTable）传递，R3 去掉 xLua 类型依赖时再替换容器。
	/// </summary>
	public class DefaultItemExtension : IItemExtension
	{
		public void OnTryUse(Role sourceRole, Role targetRole, Trigger itemTrigger, ItemResult itemResult)
		{
			if (itemTrigger.Name == "提升定力")
			{
				itemResult.data.Set<string, double>("dingli", double.Parse(itemTrigger.Argvs[0], CultureInfo.InvariantCulture));
			}
			else if (itemTrigger.Name == "清除所有BUFF")
			{
				itemResult.data.Set<string, bool>("clearbuffs", true);
			}
		}

		public void OnItemResultRun(ItemResult result, BattleSprite targetSprite, BattleField battleField)
		{
			if (result.data.ContainsKey("clearbuffs"))
			{
				targetSprite.Buffs.Clear();
				targetSprite.AttackInfo("清除所有BUFF", Color.red);
				targetSprite.Refresh();
			}
		}

		public void OnUseUpgradeItem(ItemResult result, Role role)
		{
			if (result.data.ContainsKey("dingli"))
			{
				object value = result.data.Get<string, object>("dingli");
				role.dingli = (int)(role.dingli + Convert.ToDouble(value, CultureInfo.InvariantCulture));
			}
		}
	}
}
