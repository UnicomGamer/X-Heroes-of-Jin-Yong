using System;
using Game.Combat;
using Game.Core;
using Game.Mod.Abstraction;
using UnityEngine;

namespace Game.Mod.Defaults
{
	/// <summary>
	/// battle.lua 默认示例行为的内联实现（原版数据未使用这些示例天赋，数值按原脚本逐行对译）。
	/// </summary>
	public class DefaultBattleExtension : IBattleExtension
	{
		public void BeforeRoleAction(IBattleField battlefield, IBattleSprite sprite)
		{
			// 例子天赋：战神，每回合一定概率自动叠加攻击强化BUFF
			if (sprite.Role.HasTalent("战神") && Tools.ProbabilityTest(0.3))
			{
				// 原 Lua 写作 AddBuff("攻击强化",5,5)，C# 实际三参方法名是 Addbuff
				sprite.Addbuff("攻击强化", 5, 5);
			}
		}

		public void BeforeSkillAnimation(IBattleField battlefield, IBattleSprite sprite, SkillBox skill, int hitNumber)
		{
			// 例子天赋：空挥狂魔，没有打中人的情况下，自动攻击最近的敌人
			if (!(sprite.Role.HasTalent("空挥狂魔") && hitNumber == 0))
			{
				return;
			}
			int minDist = 9999;
			IBattleSprite target = null;
			foreach (IBattleSprite other in battlefield.Sprites)
			{
				if (other.Team != sprite.Team)
				{
					int dist = Math.Abs(sprite.X - other.X) + Math.Abs(sprite.Y - other.Y);
					if (dist < minDist)
					{
						minDist = dist;
						target = other;
					}
				}
			}
			if (target != null)
			{
				battlefield.Attack(sprite, skill, target.X, target.Y);
			}
		}

		public void AfterSkillAnimation(IBattleField battlefield, IBattleSprite sprite, SkillBox skill, int hitNumber)
		{
			// 例子天赋：赚便宜，如果同时打中4个人以上，恢复最大生命的10%
			if (sprite.Role.HasTalent("赚便宜") && hitNumber >= 4)
			{
				int hpAdd = (int)Math.Ceiling(sprite.MaxHp * 0.1);
				sprite.Hp = sprite.Hp + hpAdd;
				sprite.AttackInfo("+" + hpAdd, Color.green);
				sprite.RandomSay(new string[2] { "哈哈，这便宜赚得爽!", "有便宜就要赚！" });
			}
		}

		public bool PreventDeath(IBattleField battlefield, IBattleSprite sprite, AttackResult result)
		{
			// 天赋“不死”，80%概率不死，剩1滴血
			if (sprite.Role.HasTalent("不死") && Tools.ProbabilityTest(0.8))
			{
				sprite.Say("就是死不了，你打我啊");
				sprite.Hp = 1;
				return true;
			}
			return false;
		}

		public BattleRestResult OnRest(IBattleField battlefield, IBattleSprite sprite, int hpRecover, int mpRecover)
		{
			// 例子天赋：懒虫，休息时多恢复100点生命，但有一定概率晕眩
			if (sprite.Role.HasTalent("懒虫"))
			{
				hpRecover += 100;
				if (Tools.ProbabilityTest(0.1))
				{
					sprite.Addbuff("晕眩", 2, 5);
					sprite.Say("啊。。好好睡一觉");
				}
			}
			return new BattleRestResult(hpRecover, mpRecover);
		}
	}
}
