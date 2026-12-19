using Game.Combat;
using Game.Core;
using Game.Items;
using Game.Quest;
using Game.Roles;

namespace Game.Mod.Abstraction
{
	/// <summary>战斗休息结算后的生命/内力恢复量。</summary>
	public struct BattleRestResult
	{
		public int HpRecover;

		public int MpRecover;

		public BattleRestResult(int hpRecover, int mpRecover)
		{
			HpRecover = hpRecover;
			MpRecover = mpRecover;
		}
	}

	/// <summary>
	/// 战斗流程扩展。对应旧脚本 battle.lua 的 BATTLE_* 回调；
	/// 内置默认实现为 DefaultBattleExtension，旧 Mod 覆写由 LuaExtensionAdapter 兼容。
	/// </summary>
	public interface IBattleExtension
	{
		/// <summary>对应旧回调 BATTLE_BeforeRoleAction：角色开始行动前调用。</summary>
		void BeforeRoleAction(BattleField battlefield, BattleSprite sprite);

		/// <summary>对应旧回调 BATTLE_BeforeSkillAnimation：命中判定后、播放技能动画前调用。</summary>
		void BeforeSkillAnimation(BattleField battlefield, BattleSprite sprite, SkillBox skill, int hitNumber);

		/// <summary>对应旧回调 BATTLE_AfterSkillAnimation：技能攻击动画播放完毕后调用。</summary>
		void AfterSkillAnimation(BattleField battlefield, BattleSprite sprite, SkillBox skill, int hitNumber);

		/// <summary>对应旧回调 BATTLE_Die：角色濒死时调用；返回 true 表示免死，跳过后续死亡逻辑。</summary>
		bool PreventDeath(BattleField battlefield, BattleSprite sprite, AttackResult result);

		/// <summary>对应旧回调 BATTLE_Rest：角色休息时调用，返回修正后的恢复量。</summary>
		BattleRestResult OnRest(BattleField battlefield, BattleSprite sprite, int hpRecover, int mpRecover);
	}

	/// <summary>
	/// 攻击公式扩展。对应旧脚本 AttackLogic.lua 的 AttackLogic_extend* 回调；
	/// 内置默认实现为 DefaultAttackExtension。
	/// </summary>
	public interface IAttackExtension
	{
		/// <summary>对应旧回调 AttackLogic_extendSpecialSkill：特殊技能结算，返回结算后的 result。</summary>
		AttackResult ExtendSpecialSkill(AttackResult result, SkillBox skill, BattleSprite sourceSprite, BattleSprite targetSprite, BattleField battlefield);

		/// <summary>对应旧回调 AttackLogic_extendTalents：参与 AI 预估的天赋加成（只改 result）。</summary>
		void ExtendTalents(BattleSprite sourceSprite, BattleSprite targetSprite, SkillBox skill, BattleField battlefield, AttackResult result);

		/// <summary>对应旧回调 AttackLogic_extendTalents2：立即结算的天赋效果。</summary>
		void ExtendTalents2(BattleSprite sourceSprite, BattleSprite targetSprite, SkillBox skill, BattleField battlefield, AttackResult result);

		/// <summary>对应旧回调 AttackLogic_extendTalents3：参与公式计算的天赋修正（改 formula）。</summary>
		void ExtendTalents3(BattleSprite sourceSprite, BattleSprite targetSprite, SkillBox skill, BattleField battlefield, AttackResult result, AttackFormula formula);
	}

	/// <summary>BUFF 每回合效果扩展。对应旧脚本 buff.lua 的 BUFF_OnRoundBuff。</summary>
	public interface IBuffExtension
	{
		/// <summary>对应旧回调 BUFF_OnRoundBuff：未内置处理的 BUFF 每回合执行。</summary>
		void OnRoundBuff(BuffInstance buff, RoundBuffResult result);
	}

	/// <summary>技能范围扩展。对应旧脚本 skill.lua 的 SKILL_getSize / SKILL_getCastSize。</summary>
	public interface ISkillExtension
	{
		/// <summary>对应旧回调 SKILL_getSize：技能覆盖范围。</summary>
		int GetSize(SkillBox skill, Role owner, int size);

		/// <summary>对应旧回调 SKILL_getCastSize：技能施展范围。</summary>
		int GetCastSize(SkillBox skill, Role owner, int size);
	}

	/// <summary>战斗 AI 扩展。对应旧脚本 AI.lua 的 AI_GetAIResult。</summary>
	public interface IAIExtension
	{
		/// <summary>对应旧回调 AI_GetAIResult：返回新的 AI 决策；返回 null 表示使用内置 AI。</summary>
		AIResult GetAIResult(BattleAI battleAI, AIResult result);
	}

	/// <summary>
	/// 物品逻辑扩展。对应旧脚本 item.lua 的 ITEM_On* 回调；
	/// 扩展数据沿用 ItemResult.data 作为 C#/Lua 之间的传参容器。
	/// </summary>
	public interface IItemExtension
	{
		/// <summary>对应旧回调 ITEM_OnTryUse：物品词条解析（写入 itemResult.data 等）。</summary>
		void OnTryUse(Role sourceRole, Role targetRole, Trigger itemTrigger, ItemResult itemResult);

		/// <summary>对应旧回调 ITEM_OnItemResultRun：战斗中使用物品后的结算。</summary>
		void OnItemResultRun(ItemResult result, BattleSprite targetSprite, BattleField battleField);

		/// <summary>对应旧回调 ITEM_OnUseUpgradeItem：使用永久提升类物品后的结算。</summary>
		void OnUseUpgradeItem(ItemResult result, Role role);
	}

	/// <summary>
	/// 引擎/剧情/条件/成就面板的扩展点。对应旧脚本 GameEngine.lua、triggerlogic.lua 与 main.lua 初始化回调。
	/// </summary>
	public interface IStoryExtension
	{
		/// <summary>对应旧回调 ROOT_onInitedResources：资源表初始化完成。</summary>
		void OnResourcesInitialized();

		/// <summary>对应旧回调 GameEngine_extendConsole：控制台扩展指令；返回 true 表示已消费。</summary>
		bool HandleConsole(GameEngine gameEngine, string type, string value);

		/// <summary>对应旧回调 GameEngine_extendStoryAction：未内置处理的剧情动作；返回 true 表示已消费。</summary>
		bool HandleStoryAction(MapUI mapUI, StoryAction action, string[] paras, CommonSettings.VoidCallBack callback);

		/// <summary>对应旧回调 GameEngine_jianghuContent：江湖历练面板文本。</summary>
		string GetJianghuContent(AchievementPanelUI panel);

		/// <summary>对应旧回调 TriggerLogic_getExtensionConditions：扩展剧情条件名列表。</summary>
		string[] GetExtensionConditions();

		/// <summary>对应旧回调 TriggerLogic_judge：判定扩展剧情条件。</summary>
		bool JudgeCondition(Condition condition);
	}
}
