using System;
using Game.Core;
using Game.Data;
using Game.Roles;

namespace Game.Combat
{
	/// <summary>
	/// 战斗数值纯函数层（R5 / D-002）：只接收显式数值参数并返回结果，
	/// 不读取 Role / BattleSprite / 场景对象 / Lua / DataHooks。
	/// AttackLogic 负责收集输入并继续处理天赋、Buff、表现与扩展回调。
	/// </summary>
	public static class BattleSimulation
	{
		public struct AttackCoreInput
		{
			public float SkillPower;
			public bool SkillTiaohe;
			public float SkillSuit;

			/// <summary>与技能类型对应的角色最终属性（拳掌/剑法/刀法/奇门/根骨）。</summary>
			public int SourceSkillAttribute;
			public int SourceBili;
			public int SourceFuyuan;
			public double SourceCriticalProbabilityAdd;

			public int SourceInternalYin;
			public int SourceInternalYang;
			public float SourceInternalAttack;
			public float SourceInternalCritical;

			public int TargetDingli;
			public int TargetGengu;
			public float TargetInternalDefence;

			public int SourceTeam;
			public int TargetTeam;
			public int Round;
			public bool IsZhenlongqijuBattle;
		}

		public struct AttackCoreResult
		{
			/// <summary>招式阴阳/调和适性加成（原 num6）。</summary>
			public double ElementBonus;
			/// <summary>周目攻击倍率（原 num7）。</summary>
			public double RoundAttackMultiplier;
			/// <summary>周目防御倍率（原 num8）。</summary>
			public double RoundDefenceMultiplier;
			/// <summary>攻击下限（原 num9）。</summary>
			public double MinAttack;
			/// <summary>攻击上限（原 num10）。</summary>
			public double MaxAttack;
			/// <summary>暴击率（原 num11）。</summary>
			public double CriticalRate;
			/// <summary>目标有效防御（原 num12）。</summary>
			public double TargetDefence;
		}

		/// <summary>技能类型 → 角色属性键；未知类型返回 null。</summary>
		public static string SkillTypeAttributeName(int skillType)
		{
			switch (skillType)
			{
			case 0:
				return "quanzhang";
			case 1:
				return "jianfa";
			case 2:
				return "daofa";
			case 3:
				return "qimen";
			case 4:
				return "gengu";
			default:
				return null;
			}
		}

		/// <summary>内功阴阳适性对招式的加成。</summary>
		public static double ElementBonus(bool tiaohe, float suit, int yin, int yang)
		{
			if (tiaohe)
			{
				return (float)Math.Max(yin, yang) / 100f;
			}
			if (suit > 0f)
			{
				return suit * (float)yang / 100f;
			}
			if (0f + suit < 0f)
			{
				return (0f - suit) * (float)yin / 100f;
			}
			return 0.0;
		}

		/// <summary>周目攻击/防御倍率；珍珑棋局战斗不享受周目缩放。</summary>
		public static void RoundMultipliers(bool isZhenlongqijuBattle, int round, out double attackMultiplier, out double defenceMultiplier)
		{
			attackMultiplier = 1.0;
			defenceMultiplier = 1.0;
			if (!isZhenlongqijuBattle)
			{
				attackMultiplier += CommonSettings.ZHOUMU_ATTACK_ADD * (double)(round - 1);
				defenceMultiplier += CommonSettings.ZHOUMU_DEFENCE_ADD * (double)(round - 1);
			}
		}

		/// <summary>普通攻击核心数值（技能属性/元素/周目/攻防/暴击/队伍缩放）。</summary>
		public static AttackCoreResult ComputeAttackCore(AttackCoreInput input)
		{
			double elementBonus = ElementBonus(input.SkillTiaohe, input.SkillSuit, input.SourceInternalYin, input.SourceInternalYang);
			double attackMultiplier;
			double defenceMultiplier;
			RoundMultipliers(input.IsZhenlongqijuBattle, input.Round, out attackMultiplier, out defenceMultiplier);
			double minAttack = (double)input.SkillPower * (2.0 + (double)input.SourceSkillAttribute / 200.0) * 2.5 * (4.0 + (double)input.SourceBili / 120.0) * (1.0 + elementBonus);
			double maxAttack = (double)input.SkillPower * (2.0 + (double)input.SourceSkillAttribute / 200.0) * 2.5 * (4.0 + (double)input.SourceBili / 120.0) * (1.0 + elementBonus) * (double)(1f + input.SourceInternalAttack);
			double criticalRate = (double)input.SourceFuyuan / 50.0 / 20.0 * (double)(1f + input.SourceInternalCritical) * (1.0 + elementBonus);
			criticalRate += input.SourceCriticalProbabilityAdd;
			double targetDefence = 150.0 + (10.0 + (double)input.TargetDingli / 40.0 + (double)input.TargetGengu / 70.0) * 8.0 * (double)(1f + input.TargetInternalDefence);
			if (input.SourceTeam == 2)
			{
				minAttack *= attackMultiplier;
				maxAttack *= attackMultiplier;
			}
			if (input.TargetTeam == 2)
			{
				targetDefence *= defenceMultiplier;
			}
			AttackCoreResult result;
			result.ElementBonus = elementBonus;
			result.RoundAttackMultiplier = attackMultiplier;
			result.RoundDefenceMultiplier = defenceMultiplier;
			result.MinAttack = minAttack;
			result.MaxAttack = maxAttack;
			result.CriticalRate = criticalRate;
			result.TargetDefence = targetDefence;
			return result;
		}

		/// <summary>目标防御换算为减伤比例（与 Role.DefenceDescAttack 同一公式）。</summary>
		public static double DamageReduction(double targetDefence)
		{
			return Role.DefenceDescAttack(targetDefence);
		}
	}
}
