using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Combat;
using Game.Core;
using Game.Items;
using Game.Quest;
using Game.Roles;

namespace Game.Data
{
	/// <summary>
	/// Data 层向上层暴露的钩子集合：会话状态读取、Data 层内扩展回调入口与资源解析委托。
	/// 由 RuntimeData / GlobalData / Mod.Abstraction / Resource 在初始化时注册；
	/// 所有钩子都有安全的默认值，保证 EditMode 单测与未初始化路径可用。
	/// </summary>
	public static class DataHooks
	{
		// ---- 会话状态（由 Gameplay 的 RuntimeData 注册）----
		public static Func<int> RoundProvider;
		public static Func<string> FemaleNameProvider;
		public static Func<string> MaleNameProvider;
		public static Func<string> GameModeProvider;
		public static Func<string, bool> IsStoryFinishedProvider;
		public static Func<IEnumerable<Role>> TeamProvider;
		public static Func<Dictionary<string, string>> SessionKeyValuesProvider;
		public static Func<bool> AutoSaveOnlyProvider;
		public static Action MapScaleChanged;
		public static Action EnsureSessionInitialized;

		// ---- Mod 模式（由 Save 的 GlobalData 注册）----
		public static Func<bool> ModModeProvider;

		// ---- 音频开关（由 Resource 的 AudioManager 注册；Configer 也会直接调用）----
		public static Action<bool> MusicMuteHandler;
		public static Action<bool> EffectMuteHandler;

		// ---- 扩展回调（由 Game.Mod.Abstraction 安装默认实现/Lua 适配器）----
		public static Func<SkillBox, Role, int, int> SkillGetSizeHandler;
		public static Func<SkillBox, Role, int, int> SkillGetCastSizeHandler;
		public static Action<Role, Role, Trigger, ItemResult> ItemOnTryUseHandler;
		public static Func<string, int> SkillMaxLevelProvider;
		public static Func<Condition, bool> JudgeConditionHandler;

		// ---- 战斗会话状态/事件（由 Gameplay 的 RuntimeData 注册）----
		public static Func<Battle> GeneratedBattleProvider;
		public static Action<Battle> GeneratedBattleSetter;
		public static Action<string> BattleResultCallbackHandler;
		public static Func<BattleType> BattleTypeProvider;
		public static Func<ItemType, Dictionary<ItemInstance, int>> GetItemsProvider;
		public static Action<ItemInstance, int> AddItemHandler;
		public static Func<bool> FriendlyFireProvider;
		public static Action<int> AddMoneyHandler;
		public static Action<int> AddYuanbaoHandler;
		public static Func<Battle, IBattleBonus> BattleBonusFactory;

		// ---- 资源解析（由 Game.Resource 注册）----
		public static Func<string, Sprite> ModSpriteProvider;
		public static Func<string, Sprite> MapSpriteProvider;
		public static Func<string, Sprite> BattleBgProvider;
		public static Func<string, bool> ModHasAudioProvider;
		public static Action<string, Action<AudioClip>> ModAudioProvider;
		public static Action<string, Action<AudioClip>> AudioProvider;

		private static readonly Dictionary<string, string> EmptyKeyValues = new Dictionary<string, string>();

		public static int Round => RoundProvider != null ? RoundProvider() : 1;

		public static string FemaleName => FemaleNameProvider != null ? FemaleNameProvider() : "铃兰";

		public static string MaleName => MaleNameProvider != null ? MaleNameProvider() : "小虾米";

		public static string GameMode => GameModeProvider != null ? GameModeProvider() : "normal";

		public static bool IsModMode => ModModeProvider != null && ModModeProvider();

		public static bool IsStoryFinished(string storyName)
		{
			return IsStoryFinishedProvider != null && IsStoryFinishedProvider(storyName);
		}

		public static IEnumerable<Role> Team => TeamProvider != null ? TeamProvider() : Array.Empty<Role>();

		public static Dictionary<string, string> SessionKeyValues =>
			SessionKeyValuesProvider != null ? SessionKeyValuesProvider() : EmptyKeyValues;

		public static bool AutoSaveOnly => AutoSaveOnlyProvider != null && AutoSaveOnlyProvider();

		public static int SkillGetSize(SkillBox skill, Role owner, int size)
		{
			return SkillGetSizeHandler != null ? SkillGetSizeHandler(skill, owner, size) : size;
		}

		public static int SkillGetCastSize(SkillBox skill, Role owner, int size)
		{
			return SkillGetCastSizeHandler != null ? SkillGetCastSizeHandler(skill, owner, size) : size;
		}

		public static void ItemOnTryUse(Role sourceRole, Role targetRole, Trigger itemTrigger, ItemResult itemResult)
		{
			if (ItemOnTryUseHandler != null)
			{
				ItemOnTryUseHandler(sourceRole, targetRole, itemTrigger, itemResult);
				return;
			}
			DefaultItemTryUse(sourceRole, targetRole, itemTrigger, itemResult);
		}

		/// <summary>与 DefaultItemExtension.OnTryUse 等价的兜底实现（扩展注册表尚未初始化时）。</summary>
		private static void DefaultItemTryUse(Role sourceRole, Role targetRole, Trigger itemTrigger, ItemResult itemResult)
		{
			if (itemTrigger.Name == "提升定力")
			{
				itemResult.data.Set("dingli", double.Parse(itemTrigger.Argvs[0], System.Globalization.CultureInfo.InvariantCulture));
			}
			else if (itemTrigger.Name == "清除所有BUFF")
			{
				itemResult.data.Set("clearbuffs", true);
			}
		}

		public static int GetSkillMaxLevel(string skillName)
		{
			if (SkillMaxLevelProvider != null)
			{
				return SkillMaxLevelProvider(skillName);
			}
			int num = Round / CommonSettings.PER_MAXLEVEL_ADD_BY_ZHOUMU;
			return Math.Min(10 + num, CommonSettings.MAX_SKILL_LEVEL);
		}

		public static bool JudgeCondition(Condition condition)
		{
			return JudgeConditionHandler != null && JudgeConditionHandler(condition);
		}

		public static Battle GeneratedBattle
		{
			get
			{
				return GeneratedBattleProvider != null ? GeneratedBattleProvider() : null;
			}
			set
			{
				GeneratedBattleSetter?.Invoke(value);
			}
		}

		public static BattleType BattleType => BattleTypeProvider != null ? BattleTypeProvider() : BattleType.Common;

		public static bool FriendlyFire => FriendlyFireProvider != null && FriendlyFireProvider();

		public static Dictionary<ItemInstance, int> GetItems(ItemType type)
		{
			return GetItemsProvider != null ? GetItemsProvider(type) : new Dictionary<ItemInstance, int>();
		}

		public static void AddItem(ItemInstance item, int number = 1)
		{
			AddItemHandler?.Invoke(item, number);
		}

		public static void NotifyBattleResult(string result)
		{
			BattleResultCallbackHandler?.Invoke(result);
		}

		public static void AddMoney(int amount)
		{
			AddMoneyHandler?.Invoke(amount);
		}

		public static void AddYuanbao(int amount)
		{
			AddYuanbaoHandler?.Invoke(amount);
		}

		public static IBattleBonus CreateBattleBonus(Battle battle)
		{
			return BattleBonusFactory != null ? BattleBonusFactory(battle) : null;
		}
	}
}
