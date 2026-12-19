using System;
using Game.Combat;
using Game.Core;
using Game.Core.Scripting;
using Game.Items;
using Game.Mod.Abstraction;
using Game.Quest;
using Game.Roles;

namespace Game.Mod.Adapters
{
	/// <summary>
	/// 过渡期旧 Mod 兼容层：把 7 组扩展接口原样转发回旧 Lua 回调（jygame/*.lua，含 Mod 覆盖）。
	/// MOD_MODE 下由 ExtensionRegistry.InstallForEnvironment 安装；xLua 移除（R6）后随旧 Mod 兼容决策处理。
	/// </summary>
	public class LuaExtensionAdapter : IBattleExtension, IAttackExtension, IBuffExtension, ISkillExtension, IAIExtension, IItemExtension, IStoryExtension
	{
		public void BeforeRoleAction(BattleField battlefield, BattleSprite sprite)
		{
			LuaManager.Call("BATTLE_BeforeRoleAction", battlefield, sprite);
		}

		public void BeforeSkillAnimation(BattleField battlefield, BattleSprite sprite, SkillBox skill, int hitNumber)
		{
			LuaManager.Call("BATTLE_BeforeSkillAnimation", battlefield, sprite, skill, hitNumber);
		}

		public void AfterSkillAnimation(BattleField battlefield, BattleSprite sprite, SkillBox skill, int hitNumber)
		{
			LuaManager.Call("BATTLE_AfterSkillAnimation", battlefield, sprite, skill, hitNumber);
		}

		public bool PreventDeath(BattleField battlefield, BattleSprite sprite, AttackResult result)
		{
			return LuaManager.Call<bool>("BATTLE_Die", battlefield, sprite, result);
		}

		public BattleRestResult OnRest(BattleField battlefield, BattleSprite sprite, int hpRecover, int mpRecover)
		{
			string text = LuaManager.Call<string>("BATTLE_Rest", battlefield, sprite, hpRecover, mpRecover);
			string[] parts = text.Split(',');
			return new BattleRestResult(Convert.ToInt32(parts[0]), Convert.ToInt32(parts[1]));
		}

		public AttackResult ExtendSpecialSkill(AttackResult result, SkillBox skill, BattleSprite sourceSprite, BattleSprite targetSprite, BattleField battlefield)
		{
			return LuaManager.Call<AttackResult>("AttackLogic_extendSpecialSkill", result, skill, sourceSprite, targetSprite, battlefield);
		}

		public void ExtendTalents(BattleSprite sourceSprite, BattleSprite targetSprite, SkillBox skill, BattleField battlefield, AttackResult result)
		{
			LuaManager.Call("AttackLogic_extendTalents", sourceSprite, targetSprite, skill, battlefield, result);
		}

		public void ExtendTalents2(BattleSprite sourceSprite, BattleSprite targetSprite, SkillBox skill, BattleField battlefield, AttackResult result)
		{
			LuaManager.Call("AttackLogic_extendTalents2", sourceSprite, targetSprite, skill, battlefield, result);
		}

		public void ExtendTalents3(BattleSprite sourceSprite, BattleSprite targetSprite, SkillBox skill, BattleField battlefield, AttackResult result, AttackFormula formula)
		{
			LuaManager.Call("AttackLogic_extendTalents3", sourceSprite, targetSprite, skill, battlefield, result, formula);
		}

		public void OnRoundBuff(BuffInstance buff, RoundBuffResult result)
		{
			LuaManager.Call("BUFF_OnRoundBuff", buff, result);
		}

		public int GetSize(SkillBox skill, Role owner, int size)
		{
			return LuaManager.CallWithIntReturn("SKILL_getSize", skill, owner, size);
		}

		public int GetCastSize(SkillBox skill, Role owner, int size)
		{
			return LuaManager.CallWithIntReturn("SKILL_getCastSize", skill, owner, size);
		}

		public AIResult GetAIResult(BattleAI battleAI, AIResult result)
		{
			return LuaManager.Call<AIResult>("AI_GetAIResult", battleAI, result);
		}

		public void OnTryUse(Role sourceRole, Role targetRole, Trigger itemTrigger, ItemResult itemResult)
		{
			using (LuaScriptRuntime.BeginItemResultView(itemResult, out object luaResult))
			{
				LuaManager.Call("ITEM_OnTryUse", sourceRole, targetRole, itemTrigger, luaResult);
			}
		}

		public void OnItemResultRun(ItemResult result, BattleSprite targetSprite, BattleField battleField)
		{
			using (LuaScriptRuntime.BeginItemResultView(result, out object luaResult))
			{
				LuaManager.Call("ITEM_OnItemResultRun", luaResult, targetSprite, battleField);
			}
		}

		public void OnUseUpgradeItem(ItemResult result, Role role)
		{
			using (LuaScriptRuntime.BeginItemResultView(result, out object luaResult))
			{
				LuaManager.Call("ITEM_OnUseUpgradeItem", luaResult, role);
			}
		}

		public void OnResourcesInitialized()
		{
			LuaManager.Call("ROOT_onInitedResources");
		}

		public bool HandleConsole(GameEngine gameEngine, string type, string value)
		{
			return LuaManager.Call<bool>("GameEngine_extendConsole", gameEngine, type, value);
		}

		public bool HandleStoryAction(MapUI mapUI, StoryAction action, string[] paras, CommonSettings.VoidCallBack callback)
		{
			return LuaManager.Call<bool>("GameEngine_extendStoryAction", mapUI, action, paras, callback);
		}

		public string GetJianghuContent(AchievementPanelUI panel)
		{
			return LuaManager.Call<string>("GameEngine_jianghuContent", panel);
		}

		public string[] GetExtensionConditions()
		{
			return LuaManager.Call<string[]>("TriggerLogic_getExtensionConditions");
		}

		public bool JudgeCondition(Condition condition)
		{
			return LuaManager.Call<bool>("TriggerLogic_judge", condition);
		}
	}
}
