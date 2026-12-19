using System;
using Game.Combat;
using Game.Core;
using Game.Mod.Abstraction;

namespace Game.Mod.Defaults
{
	/// <summary>
	/// AttackLogic.lua 默认示例行为的内联实现（原版数据未使用这些示例天赋/特殊技能）。
	/// </summary>
	public class DefaultAttackExtension : IAttackExtension
	{
		public AttackResult ExtendSpecialSkill(AttackResult result, SkillBox skill, IBattleSprite sourceSprite, IBattleSprite targetSprite, IBattleField battlefield)
		{
			// 扩展特殊攻击：扳手腕
			if (skill.Name == "扳手腕")
			{
				result.AddCastInfo(sourceSprite, new string[2] { "喝啊！", "比比谁的力气大！！" });
				// 原 Lua 为 math.abs(a, b)，math.abs 只取第一个参数；保持行为等价，只取攻击者臂力。
				int deltaBili = Math.Abs(sourceSprite.Role.AttributesFinal["bili"]);
				result.Hp = 100 + Tools.GetRandomInt(0, 50 * deltaBili);
			}
			return result;
		}

		public void ExtendTalents(IBattleSprite sourceSprite, IBattleSprite targetSprite, SkillBox skill, IBattleField battlefield, AttackResult result)
		{
			// 天赋：大力士，每次攻击附加臂力的50%的伤害
			if (sourceSprite.Role.HasTalent("大力士"))
			{
				result.Hp = result.Hp + (int)(sourceSprite.Role.AttributesFinal["bili"] * 0.5);
				result.AddCastInfo(sourceSprite, new string[2] { "受死吧，小不点！", "大力士就是我！" });
			}
		}

		public void ExtendTalents2(IBattleSprite sourceSprite, IBattleSprite targetSprite, SkillBox skill, IBattleField battlefield, AttackResult result)
		{
			// 天赋：神.化功大法，20%概率直接将对手内力打空
			if (sourceSprite.Role.HasTalent("神.化功大法") && Tools.ProbabilityTest(0.2))
			{
				targetSprite.Mp = 0;
				battlefield.Log(sourceSprite.Role.Name + "天赋【神.化功大法】发动！直接打空" + targetSprite.Role.Name + "的内力!");
				sourceSprite.Say("见识见识让人闻风丧胆的化功大法吧！");
			}
			// 天赋：诅咒，100%叠加诅咒BUFF(等级5，持续5回合)
			if (sourceSprite.Role.HasTalent("诅咒"))
			{
				// 原 Lua 写作 AddBuff("诅咒",5,5)，C# 实际三参方法名是 Addbuff
				targetSprite.Addbuff("诅咒", 5, 5);
			}
		}

		public void ExtendTalents3(IBattleSprite sourceSprite, IBattleSprite targetSprite, SkillBox skill, IBattleField battlefield, AttackResult result, AttackFormula formula)
		{
			// 天赋：不稳定的野球拳（最小攻击降低50%，最大攻击提高50%）
			if (sourceSprite.Role.HasTalent("不稳定的野球拳") && skill.Name == "野球拳")
			{
				formula.attackLow = formula.attackLow * 0.5;
				if (formula.attackLow < 0.0)
				{
					formula.attackLow = 0.0;
				}
				formula.attackUp = formula.attackUp * 1.5;
			}
		}
	}
}
