using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Items;
using Game.Core;
using Game.Minigame;
using Game.Mod;
using Game.Assets;
using Game.Data;

namespace Game.Roles
{
	public class BonusLogic : IBattleBonus
	{
		private Battle _battle;

		public int Yuanbao;

		public int Money;

		public List<ItemInstance> Items = new List<ItemInstance>();

		public int Exp;

		int IBattleBonus.Money => Money;

		int IBattleBonus.Exp => Exp;

		int IBattleBonus.Yuanbao => Yuanbao;

		List<ItemInstance> IBattleBonus.Items => Items;

		public BonusLogic(Battle battle)
		{
			_battle = battle;
			CalcMoney();
			CalcItems();
			CalcExp();
			CalcYuanbao();
		}

		private void CalcYuanbao()
		{
			if (DataHooks.BattleType == BattleType.Zhenlongqiju)
			{
				Yuanbao = ModData.ZhenlongqijuLevel / 2 + 1;
			}
			else if (Tools.ProbabilityTest(CommonSettings.YUANBAO_DROP_RATE))
			{
				Yuanbao = 1;
			}
		}

		private void CalcMoney()
		{
			Money = 0;
			if (!_battle.Bonus)
			{
				return;
			}
			foreach (BattleRole role in _battle.Roles)
			{
				if (role.Team != 1)
				{
					Money += (int)Math.Pow(1.2, role.role.Level);
				}
			}
			if (Money < 10)
			{
				Money = 10;
			}
		}

		private void CalcItems()
		{
			Items.Clear();
			if (DataHooks.BattleType == BattleType.Zhenlongqiju)
			{
				ZhenlongqijuLogic.CalcItems(Items);
			}
			else
			{
				if (!_battle.Bonus)
				{
					return;
				}
				foreach (BattleRole role2 in _battle.Roles)
				{
					if (role2.Team == 1)
					{
						continue;
					}
					List<Item> list = new List<Item>();
					Role role = role2.role;
					if (role != null)
					{
						int level = role.Level;
						foreach (Item item in DataRegistry.GetAll<Item>())
						{
							if (item.drop && level >= (item.level - 1) * 5)
							{
								list.Add(item);
							}
						}
					}
					if (list.Count > 0 && Tools.ProbabilityTest(0.1))
					{
						Items.Add(list[Tools.GetRandomInt(0, list.Count - 1)].Generate(true));
					}
					double num = 2.0;
					if (role != null)
					{
						num += (double)role.Level / 3.0;
						if (role.Level >= GameConfig.MaxLevel)
						{
							num = 99999.0;
						}
					}
					double num2 = 0.0;
					if (DataHooks.GameMode == "hard")
					{
						num2 = GameConfig.HardModeCanzhangDropRate;
					}
					else if (DataHooks.GameMode == "crazy")
					{
						num2 = GameConfig.CrazyModeCanzhangDropRate + (double)(DataHooks.Round - 1) * GameConfig.CrazyModeCanzhangDropRatePerRound;
					}
					if (Tools.ProbabilityTest(num2))
					{
						Skill skill = null;
						int num3 = 0;
						while (num3 < 100)
						{
							num3++;
							skill = DataRegistry.GetRandom<Skill>();
							if ((role != null && role.Level >= 30 && skill.Hard < 5f) || (role != null && role.Level >= 20 && skill.Hard < 3f) || skill.Hard >= (float)GameConfig.CanzhangMaxHardSkill || !((double)skill.Hard < num))
							{
								continue;
							}
							break;
						}
						Items.Add(Item.GetItem(skill.Name + "残章").Generate());
					}
					if (Tools.ProbabilityTest(num2 / GameConfig.CanzhangDropRateInternalRate))
					{
						InternalSkill internalSkill = null;
						do
						{
							internalSkill = DataRegistry.GetRandom<InternalSkill>();
						}
						while (internalSkill.Hard >= (float)GameConfig.CanzhangMaxHardInternalSkill || !((double)internalSkill.Hard < num));
						Items.Add(Item.GetItem(internalSkill.Name + "残章").Generate());
					}
				}
			}
		}

		private void CalcExp()
		{
			int num = 0;
			double num2 = 0.0;
			foreach (BattleRole role in _battle.Roles)
			{
				if (role.Team == 1)
				{
					num++;
				}
				else
				{
					num2 += (double)role.role.LevelupExp / 15.0;
				}
			}
			double num3 = num2 / (double)num;
			if (num3 < 5.0)
			{
				num3 = 5.0;
			}
			Exp = (int)num3;
		}

		public void Run()
		{
			if (!_battle.Bonus)
			{
				return;
			}
			int exp = Exp;
			int num = 0;
			foreach (BattleRole role in _battle.Roles)
			{
				if (role.Team == 1)
				{
					role.role.AddExp(exp);
				}
				else
				{
					num++;
				}
			}
			ModData.ParamAdd("total_kill", num);
			foreach (ItemInstance item in Items)
			{
				if (item.Type != ItemType.Canzhang)
				{
					DataHooks.AddItem(item);
					continue;
				}
				DataHooks.AddItem(item, -1);
				string canzhangSkill = item.CanzhangSkill;
				int num2 = ModData.AddSkillMaxLevel(canzhangSkill, 1, string.Empty);
				AudioManager.Instance.PlayEffect("音效.升级");
			}
			DataHooks.AddMoney(Money);
			DataHooks.AddYuanbao(Yuanbao);
		}
	}
}
