using System;
using Game.Combat;
using Game.Mod.Abstraction;
using UnityEngine;

namespace Game.Mod.Defaults
{
	/// <summary>buff.lua 默认示例行为的内联实现。</summary>
	public class DefaultBuffExtension : IBuffExtension
	{
		public void OnRoundBuff(BuffInstance buff, RoundBuffResult result)
		{
			// DEBUFF例子：诅咒，每回合掉当前生命的1% * level
			if (buff.Name == "诅咒")
			{
				int level = buff.Level;
				BattleSprite owner = buff.Owner;
				int deschp = (int)Math.Ceiling(owner.Hp * 0.01 * level);
				owner.Hp = owner.Hp - deschp;
				owner.AttackInfo("诅咒 -" + deschp, Color.red);
				owner.Refresh();
			}
		}
	}
}
