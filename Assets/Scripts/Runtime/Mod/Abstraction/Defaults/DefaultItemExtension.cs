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
	/// 扩展词条数据走 ItemResult.data（R3 已从 LuaTable 替换为 C# ItemResultData 容器）。
	/// </summary>
	public class DefaultItemExtension : IItemExtension
	{
		public void OnTryUse(Role sourceRole, Role targetRole, Trigger itemTrigger, ItemResult itemResult)
		{
			if (itemTrigger.Name == "提升定力")
			{
				itemResult.data.Set("dingli", double.Parse(itemTrigger.Argvs[0], CultureInfo.InvariantCulture));
			}
			else if (itemTrigger.Name == "清除所有BUFF")
			{
				itemResult.data.Set("clearbuffs", true);
			}
		}

		public void OnItemResultRun(ItemResult result, IBattleSprite targetSprite, IBattleField battleField)
		{
			if (result.data.ContainsKey("clearbuffs"))
			{
				targetSprite.ClearBuffs();
				targetSprite.AttackInfo("清除所有BUFF", Color.red);
				targetSprite.Refresh();
			}
		}

		public void OnUseUpgradeItem(ItemResult result, Role role)
		{
			if (result.data.ContainsKey("dingli"))
			{
				object value = result.data.Get("dingli");
				role.dingli = (int)(role.dingli + Convert.ToDouble(value, CultureInfo.InvariantCulture));
			}
		}
	}
}
