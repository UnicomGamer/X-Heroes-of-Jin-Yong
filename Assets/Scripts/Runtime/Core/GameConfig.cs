using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Game.Core.Scripting;

namespace Game.Core
{
	/// <summary>
	/// 类型化游戏配置（R4）：原 main.lua 的 ROOT_getConfigList 逐键移植为强类型属性。
	/// 默认值以内置 main.lua 为准；MOD_MODE 下仍会在 Lua 初始化后读取 Mod 的 main.lua
	/// 覆盖同名键，以兼容旧 Mod 的数值配置覆写（原 randomBattleMusics 等旧键名仅在此保留）。
	/// </summary>
	public static class GameConfig
	{
		private static int? _maxXiangziItemCountOverride;

		/// <summary>主菜单音乐（MAINMENU_MUSIC）。</summary>
		public static string MainMenuMusic { get; private set; }

		/// <summary>主菜单背景（MAINMENU_BG，地图.*，走 AB）。</summary>
		public static string MainMenuBg { get; private set; }

		/// <summary>开场剧情（gamestart_story）。</summary>
		public static string GameStartStory { get; private set; }

		/// <summary>开场地点（gamestart_location）。</summary>
		public static string GameStartLocation { get; private set; }

		/// <summary>每周目敌人增加攻击力比例（ZHOUMU_ATTACK_ADD）。</summary>
		public static double ZhoumuAttackAdd { get; private set; }

		/// <summary>每周目敌人增加防御力比例（ZHOUMU_DEFENCE_ADD）。</summary>
		public static double ZhoumuDefenceAdd { get; private set; }

		/// <summary>每周目敌人增加血量比例（ZHOUMU_HP_ADD）。</summary>
		public static double ZhoumuHpAdd { get; private set; }

		/// <summary>每周目敌人增加内力比例（ZHOUMU_MP_ADD）。</summary>
		public static double ZhoumuMpAdd { get; private set; }

		/// <summary>多少个周目提高一级武功等级上限（PER_MAXLEVEL_ADD_BY_ZHOUMU）。</summary>
		public static int PerMaxLevelAddByZhoumu { get; private set; }

		/// <summary>NPC 多少个周目提高所有武功等级 1 级（NPC_SKILL_LEVEL_ADD_BY_ZHOUMU）。</summary>
		public static int NpcSkillLevelAddByZhoumu { get; private set; }

		/// <summary>默认最大战斗时间（DEFAULT_MAX_GAME_SPTIME）。</summary>
		public static int DefaultMaxGameSptime { get; private set; }

		/// <summary>是否在游戏中开启控制台（CONSOLE，仅 MOD_MODE 读取）。</summary>
		public static bool Console { get; private set; }

		/// <summary>最大内功数量（MAX_INTERNALSKILL_COUNT）。</summary>
		public static int MaxInternalSkillCount { get; private set; }

		/// <summary>最大外功数量（MAX_SKILL_COUNT）。</summary>
		public static int MaxSkillCount { get; private set; }

		/// <summary>最大可分点属性值（MAX_ATTRIBUTE）。</summary>
		public static int MaxAttribute { get; private set; }

		/// <summary>最大外功等级（MAX_SKILL_LEVEL）。</summary>
		public static int MaxSkillLevel { get; private set; }

		/// <summary>最大内功等级（MAX_INTERNALSKILL_LEVEL）。</summary>
		public static int MaxInternalSkillLevel { get; private set; }

		/// <summary>战斗元宝掉率（YUANBAO_DROP_RATE）。</summary>
		public static double YuanbaoDropRate { get; private set; }

		/// <summary>最大血内上限基数（MAX_HPMP，另加 (Round-1) * MaxHpMpPerRound）。</summary>
		public static int MaxHpMp { get; private set; }

		/// <summary>每周目增长血内上限（MAX_HPMP_PER_ROUND）。</summary>
		public static int MaxHpMpPerRound { get; private set; }

		/// <summary>人物等级上限（MAX_LEVEL）。</summary>
		public static int MaxLevel { get; private set; }

		/// <summary>箱子物品上限（MAX_XIANGZI_ITEM_COUNT，默认 8 + Round * 6，可被旧 Mod 覆盖）。</summary>
		public static int MaxXiangziItemCount
		{
			get
			{
				return _maxXiangziItemCountOverride ?? (8 + RuntimeData.Instance.Round * 6);
			}
		}

		/// <summary>困难难度残章掉率（HARD_MODE_CANZHANG_DROPRATE）。</summary>
		public static double HardModeCanzhangDropRate { get; private set; }

		/// <summary>炼狱以上难度残章基础掉率（CRAZY_MODE_CANZHANG_DROPRATE）。</summary>
		public static double CrazyModeCanzhangDropRate { get; private set; }

		/// <summary>炼狱以上难度残章基础掉率每周目递增（CRAZY_MODE_CANZHANG_DROPRATE_PER_ROUND）。</summary>
		public static double CrazyModeCanzhangDropRatePerRound { get; private set; }

		/// <summary>外功最大掉落残章的武学难度值（CANZHANG_MAX_HARD_SKILL，不含）。</summary>
		public static int CanzhangMaxHardSkill { get; private set; }

		/// <summary>内功最大掉落残章的武学难度值（CANZHANG_MAX_HARD_INTERNALSKILL，不含）。</summary>
		public static int CanzhangMaxHardInternalSkill { get; private set; }

		/// <summary>外功残章掉率是内功的倍数（CANZHANG_DROP_RATE_INTERNAL_RATE）。</summary>
		public static double CanzhangDropRateInternalRate { get; private set; }

		/// <summary>随机战斗音乐（旧键 randomBattleMusics，C# 统一 PascalCase）。</summary>
		public static string[] RandomBattleMusics { get; private set; }

		/// <summary>困难难度 NPC 随机天赋池（EnemyRandomTalentsList）。</summary>
		public static string[] EnemyRandomTalentsList { get; private set; }

		/// <summary>炼狱/无悔难度 NPC 随机天赋池 1（EnemyRandomTalentListCrazy1）。</summary>
		public static string[] EnemyRandomTalentListCrazy1 { get; private set; }

		/// <summary>炼狱/无悔难度 NPC 随机天赋池 2（EnemyRandomTalentListCrazy2）。</summary>
		public static string[] EnemyRandomTalentListCrazy2 { get; private set; }

		/// <summary>炼狱/无悔难度 NPC 随机天赋池 3（EnemyRandomTalentListCrazy3）。</summary>
		public static string[] EnemyRandomTalentListCrazy3 { get; private set; }

		/// <summary>同福客栈小游戏属性上限（SMALLGAME_MAX_ATTRIBUTE）。</summary>
		public static int SmallGameMaxAttribute { get; private set; }

		/// <summary>奥义呐喊（女声）（AOYI_SOUND_FEMALE）。</summary>
		public static string[] AoyiSoundFemale { get; private set; }

		/// <summary>奥义呐喊（男声）（AOYI_SOUND_MALE）。</summary>
		public static string[] AoyiSoundMale { get; private set; }

		/// <summary>奥义音效（AOYI_EFFECT）。</summary>
		public static string[] AoyiEffect { get; private set; }

		/// <summary>珍珑棋局随机掉落武器（ZHENLONG_WUQI）。</summary>
		public static string[] ZhenlongWuqi { get; private set; }

		/// <summary>珍珑棋局防具（ZHENLONG_FANGJU）。</summary>
		public static string[] ZhenlongFangju { get; private set; }

		/// <summary>珍珑棋局饰品（ZHENLONG_SHIPIN）。</summary>
		public static string[] ZhenlongShipin { get; private set; }

		/// <summary>BUFF 列表（BUFF_LIST）。</summary>
		public static string[] BuffList { get; private set; }

		/// <summary>DEBUFF 列表（DEBUFF_LIST）。</summary>
		public static string[] DebuffList { get; private set; }

		/// <summary>游戏战斗加速倍速（BATTLE_SPEEDUP_RATE）。</summary>
		public static double BattleSpeedupRate { get; private set; }

		/// <summary>战斗场景 X 坐标格数（BATTLE_MOVEBLOCK_MAX_X）。</summary>
		public static int BattleMoveBlockMaxX { get; private set; }

		/// <summary>战斗场景 Y 坐标格数（BATTLE_MOVEBLOCK_MAX_Y）。</summary>
		public static int BattleMoveBlockMaxY { get; private set; }

		/// <summary>战斗场景格子长度（BATTLE_MOVEBLOCK_LENGTH）。</summary>
		public static int BattleMoveBlockLength { get; private set; }

		/// <summary>战斗场景格子宽度（BATTLE_MOVEBLOCK_WIDTH）。</summary>
		public static int BattleMoveBlockWidth { get; private set; }

		/// <summary>战斗场景右边距，单位格数（BATTLE_MOVEBLOCK_MARGIN_RIGHT）。</summary>
		public static int BattleMoveBlockMarginRight { get; private set; }

		/// <summary>战斗场景上边距，单位格数（BATTLE_MOVEBLOCK_MARGIN_TOP）。</summary>
		public static int BattleMoveBlockMarginTop { get; private set; }

		/// <summary>战斗场景格子大小修正倍数（BATTLE_MOVEBLOCK_SCALE）。</summary>
		public static double BattleMoveBlockScale { get; private set; }

		static GameConfig()
		{
			ResetToDefaults();
		}

		/// <summary>恢复为内置 main.lua 的默认值（Init/Reload 与测试清理时调用）。</summary>
		public static void ResetToDefaults()
		{
			_maxXiangziItemCountOverride = null;
			MainMenuMusic = "音乐.武侠回忆";
			MainMenuBg = "地图.桃花岛";
			GameStartStory = "新手村_出生";
			GameStartLocation = "南贤居";
			ZhoumuAttackAdd = 0.1;
			ZhoumuDefenceAdd = 0.08;
			ZhoumuHpAdd = 0.15;
			ZhoumuMpAdd = 0.15;
			PerMaxLevelAddByZhoumu = 2;
			NpcSkillLevelAddByZhoumu = 2;
			DefaultMaxGameSptime = 3000;
			Console = true;
			MaxInternalSkillCount = 5;
			MaxSkillCount = 10;
			MaxAttribute = 200;
			MaxSkillLevel = 20;
			MaxInternalSkillLevel = 20;
			YuanbaoDropRate = 0.005;
			MaxHpMp = 10000;
			MaxHpMpPerRound = 1000;
			MaxLevel = 30;
			HardModeCanzhangDropRate = 0.015;
			CrazyModeCanzhangDropRate = 0.03;
			CrazyModeCanzhangDropRatePerRound = 0.005;
			CanzhangMaxHardSkill = 8;
			CanzhangMaxHardInternalSkill = 8;
			CanzhangDropRateInternalRate = 2.0;
			RandomBattleMusics = new string[10]
			{
				"战斗音乐.云狐之战",
				"战斗音乐.暮云出击",
				"战斗音乐.山谷行进",
				"战斗音乐.山谷行进2",
				"战斗音乐.2",
				"战斗音乐.3",
				"战斗音乐.4",
				"战斗音乐.5",
				"音乐.天龙八部.紧张感3",
				"音乐.天龙八部.紧张感4"
			};
			EnemyRandomTalentsList = new string[26]
			{
				"飘然", "斗魂", "哀歌", "奋战", "百足之虫", "真气护体", "暴躁",
				"金钟罩", "诸般封印", "刀封印", "剑封印", "奇门封印", "拳掌封印",
				"自我主义", "大小姐", "破甲", "好色", "瘸子", "白内障", "左手剑",
				"右臂有伤", "拳掌增益", "剑法增益", "刀法增益", "奇门增益", "锐眼"
			};
			EnemyRandomTalentListCrazy1 = new string[12]
			{
				"百足之虫", "真气护体", "金钟罩", "苦命儿", "老江湖", "暴躁",
				"灵心慧质", "精打细算", "白内障", "右臂有伤", "神经病", "鲁莽"
			};
			EnemyRandomTalentListCrazy2 = new string[19]
			{
				"斗魂", "奋战", "暴躁", "自我主义", "破甲", "铁拳无双", "素心神剑",
				"左右互搏", "博览群书", "阴谋家", "琴胆剑心", "追魂", "铁口直断",
				"左手剑", "拳掌增益", "剑法增益", "刀法增益", "奇门增益", "锐眼"
			};
			EnemyRandomTalentListCrazy3 = new string[13]
			{
				"刀封印", "剑封印", "奇门封印", "拳掌封印", "清心", "哀歌", "幽居",
				"金刚", "嗜血狂魔", "清风", "御风", "轻功高超", "瘸子"
			};
			SmallGameMaxAttribute = 70;
			AoyiSoundFemale = new string[4]
			{
				"音效.女", "音效.女2", "音效.女3", "音效.女4"
			};
			AoyiSoundMale = new string[6]
			{
				"音效.男", "音效.男2", "音效.男3", "音效.男4", "音效.男5", "音效.男-哼"
			};
			AoyiEffect = new string[8]
			{
				"音效.内功攻击4", "音效.打雷", "音效.奥义1", "音效.奥义2",
				"音效.奥义3", "音效.奥义4", "音效.奥义5", "音效.奥义6"
			};
			ZhenlongWuqi = new string[9]
			{
				"真.天龙宝剑", "玄铁剑", "冷月宝刀", "被诅咒的木刀", "真.倚天剑",
				"真.屠龙刀", "真.打狗棒", "真.灭仙爪", "打狗棒"
			};
			ZhenlongFangju = new string[8]
			{
				"黄金重甲", "幽梦衣", "霓裳羽衣", "岳飞的重铠",
				"千变魔女的披风", "华裳", "乌蚕衣", "三清袍"
			};
			ZhenlongShipin = new string[6]
			{
				"橙色灯戒", "铂金戒指", "蓝宝戒指", "水晶护符", "魔神信物", "神奇戒指"
			};
			BuffList = new string[17]
			{
				"恢复", "集气", "攻击强化", "飘渺", "左右互搏", "神速攻击", "醉酒",
				"溜须拍马", "易容", "狂战", "坚守", "沾衣十八跌", "圣战", "轻身",
				"防御强化", "魔神降临", "神行"
			};
			DebuffList = new string[17]
			{
				"中毒", "内伤", "致盲", "缓速", "晕眩", "攻击弱化", "诸般封印",
				"剑封印", "刀封印", "拳掌封印", "奇门封印", "伤害加深", "重伤",
				"定身", "封穴", "点穴", "诅咒"
			};
			BattleSpeedupRate = 1.5;
			BattleMoveBlockMaxX = 11;
			BattleMoveBlockMaxY = 4;
			BattleMoveBlockLength = 80;
			BattleMoveBlockWidth = 80;
			BattleMoveBlockMarginRight = 5;
			BattleMoveBlockMarginTop = 2;
			BattleMoveBlockScale = 1.25;
		}

		/// <summary>MOD_MODE 下读取 Mod 的 main.lua（ROOT_getConfigList）覆盖同名键；非 Mod 仅使用内置默认值。</summary>
		internal static void LoadLegacyLuaOverridesIfNeeded()
		{
			if (!CommonSettings.MOD_MODE)
			{
				return;
			}
			Dictionary<string, object> values = LuaScriptRuntime.ReadGlobalTable("ROOT_getConfigList");
			if (values == null || values.Count == 0)
			{
				return;
			}
			ApplyLegacyOverrides(values);
		}

		private static void ApplyLegacyOverrides(Dictionary<string, object> values)
		{
			MainMenuMusic = OverrideString(values, "MAINMENU_MUSIC", MainMenuMusic);
			MainMenuBg = OverrideString(values, "MAINMENU_BG", MainMenuBg);
			GameStartStory = OverrideString(values, "gamestart_story", GameStartStory);
			GameStartLocation = OverrideString(values, "gamestart_location", GameStartLocation);
			ZhoumuAttackAdd = OverrideDouble(values, "ZHOUMU_ATTACK_ADD", ZhoumuAttackAdd);
			ZhoumuDefenceAdd = OverrideDouble(values, "ZHOUMU_DEFENCE_ADD", ZhoumuDefenceAdd);
			ZhoumuHpAdd = OverrideDouble(values, "ZHOUMU_HP_ADD", ZhoumuHpAdd);
			ZhoumuMpAdd = OverrideDouble(values, "ZHOUMU_MP_ADD", ZhoumuMpAdd);
			PerMaxLevelAddByZhoumu = OverrideInt(values, "PER_MAXLEVEL_ADD_BY_ZHOUMU", PerMaxLevelAddByZhoumu);
			NpcSkillLevelAddByZhoumu = OverrideInt(values, "NPC_SKILL_LEVEL_ADD_BY_ZHOUMU", NpcSkillLevelAddByZhoumu);
			DefaultMaxGameSptime = OverrideInt(values, "DEFAULT_MAX_GAME_SPTIME", DefaultMaxGameSptime);
			Console = OverrideBool(values, "CONSOLE", Console);
			MaxInternalSkillCount = OverrideInt(values, "MAX_INTERNALSKILL_COUNT", MaxInternalSkillCount);
			MaxSkillCount = OverrideInt(values, "MAX_SKILL_COUNT", MaxSkillCount);
			MaxAttribute = OverrideInt(values, "MAX_ATTRIBUTE", MaxAttribute);
			MaxSkillLevel = OverrideInt(values, "MAX_SKILL_LEVEL", MaxSkillLevel);
			MaxInternalSkillLevel = OverrideInt(values, "MAX_INTERNALSKILL_LEVEL", MaxInternalSkillLevel);
			YuanbaoDropRate = OverrideDouble(values, "YUANBAO_DROP_RATE", YuanbaoDropRate);
			MaxHpMp = OverrideInt(values, "MAX_HPMP", MaxHpMp);
			MaxHpMpPerRound = OverrideInt(values, "MAX_HPMP_PER_ROUND", MaxHpMpPerRound);
			MaxLevel = OverrideInt(values, "MAX_LEVEL", MaxLevel);
			if (values.TryGetValue("MAX_XIANGZI_ITEM_COUNT", out object maxXiangzi) && maxXiangzi != null)
			{
				_maxXiangziItemCountOverride = TryConvertInt(maxXiangzi, "MAX_XIANGZI_ITEM_COUNT", MaxXiangziItemCount);
			}
			HardModeCanzhangDropRate = OverrideDouble(values, "HARD_MODE_CANZHANG_DROPRATE", HardModeCanzhangDropRate);
			CrazyModeCanzhangDropRate = OverrideDouble(values, "CRAZY_MODE_CANZHANG_DROPRATE", CrazyModeCanzhangDropRate);
			CrazyModeCanzhangDropRatePerRound = OverrideDouble(values, "CRAZY_MODE_CANZHANG_DROPRATE_PER_ROUND", CrazyModeCanzhangDropRatePerRound);
			CanzhangMaxHardSkill = OverrideInt(values, "CANZHANG_MAX_HARD_SKILL", CanzhangMaxHardSkill);
			CanzhangMaxHardInternalSkill = OverrideInt(values, "CANZHANG_MAX_HARD_INTERNALSKILL", CanzhangMaxHardInternalSkill);
			CanzhangDropRateInternalRate = OverrideDouble(values, "CANZHANG_DROP_RATE_INTERNAL_RATE", CanzhangDropRateInternalRate);
			RandomBattleMusics = OverrideStringArray(values, "randomBattleMusics", RandomBattleMusics);
			EnemyRandomTalentsList = OverrideStringArray(values, "EnemyRandomTalentsList", EnemyRandomTalentsList);
			EnemyRandomTalentListCrazy1 = OverrideStringArray(values, "EnemyRandomTalentListCrazy1", EnemyRandomTalentListCrazy1);
			EnemyRandomTalentListCrazy2 = OverrideStringArray(values, "EnemyRandomTalentListCrazy2", EnemyRandomTalentListCrazy2);
			EnemyRandomTalentListCrazy3 = OverrideStringArray(values, "EnemyRandomTalentListCrazy3", EnemyRandomTalentListCrazy3);
			SmallGameMaxAttribute = OverrideInt(values, "SMALLGAME_MAX_ATTRIBUTE", SmallGameMaxAttribute);
			AoyiSoundFemale = OverrideStringArray(values, "AOYI_SOUND_FEMALE", AoyiSoundFemale);
			AoyiSoundMale = OverrideStringArray(values, "AOYI_SOUND_MALE", AoyiSoundMale);
			AoyiEffect = OverrideStringArray(values, "AOYI_EFFECT", AoyiEffect);
			ZhenlongWuqi = OverrideStringArray(values, "ZHENLONG_WUQI", ZhenlongWuqi);
			ZhenlongFangju = OverrideStringArray(values, "ZHENLONG_FANGJU", ZhenlongFangju);
			ZhenlongShipin = OverrideStringArray(values, "ZHENLONG_SHIPIN", ZhenlongShipin);
			BuffList = OverrideStringArray(values, "BUFF_LIST", BuffList);
			DebuffList = OverrideStringArray(values, "DEBUFF_LIST", DebuffList);
			BattleSpeedupRate = OverrideDouble(values, "BATTLE_SPEEDUP_RATE", BattleSpeedupRate);
			BattleMoveBlockMaxX = OverrideInt(values, "BATTLE_MOVEBLOCK_MAX_X", BattleMoveBlockMaxX);
			BattleMoveBlockMaxY = OverrideInt(values, "BATTLE_MOVEBLOCK_MAX_Y", BattleMoveBlockMaxY);
			BattleMoveBlockLength = OverrideInt(values, "BATTLE_MOVEBLOCK_LENGTH", BattleMoveBlockLength);
			BattleMoveBlockWidth = OverrideInt(values, "BATTLE_MOVEBLOCK_WIDTH", BattleMoveBlockWidth);
			BattleMoveBlockMarginRight = OverrideInt(values, "BATTLE_MOVEBLOCK_MARGIN_RIGHT", BattleMoveBlockMarginRight);
			BattleMoveBlockMarginTop = OverrideInt(values, "BATTLE_MOVEBLOCK_MARGIN_TOP", BattleMoveBlockMarginTop);
			BattleMoveBlockScale = OverrideDouble(values, "BATTLE_MOVEBLOCK_SCALE", BattleMoveBlockScale);
		}

		private static string OverrideString(Dictionary<string, object> values, string key, string fallback)
		{
			if (!values.TryGetValue(key, out object value) || value == null)
			{
				return fallback;
			}
			return Convert.ToString(value, CultureInfo.InvariantCulture);
		}

		private static int OverrideInt(Dictionary<string, object> values, string key, int fallback)
		{
			if (!values.TryGetValue(key, out object value) || value == null)
			{
				return fallback;
			}
			return TryConvertInt(value, key, fallback);
		}

		private static int TryConvertInt(object value, string key, int fallback)
		{
			try
			{
				return Convert.ToInt32(value, CultureInfo.InvariantCulture);
			}
			catch (Exception ex)
			{
				Debug.LogWarning("GameConfig 键 " + key + " 类型不匹配，沿用默认值: " + ex.Message);
				return fallback;
			}
		}

		private static double OverrideDouble(Dictionary<string, object> values, string key, double fallback)
		{
			if (!values.TryGetValue(key, out object value) || value == null)
			{
				return fallback;
			}
			try
			{
				return Convert.ToDouble(value, CultureInfo.InvariantCulture);
			}
			catch (Exception ex)
			{
				Debug.LogWarning("GameConfig 键 " + key + " 类型不匹配，沿用默认值: " + ex.Message);
				return fallback;
			}
		}

		private static bool OverrideBool(Dictionary<string, object> values, string key, bool fallback)
		{
			if (!values.TryGetValue(key, out object value) || value == null)
			{
				return fallback;
			}
			if (value is bool flag)
			{
				return flag;
			}
			try
			{
				return Convert.ToBoolean(value, CultureInfo.InvariantCulture);
			}
			catch (Exception ex)
			{
				Debug.LogWarning("GameConfig 键 " + key + " 类型不匹配，沿用默认值: " + ex.Message);
				return fallback;
			}
		}

		private static string[] OverrideStringArray(Dictionary<string, object> values, string key, string[] fallback)
		{
			if (!values.TryGetValue(key, out object value) || value == null)
			{
				return fallback;
			}
			if (value is string[] array)
			{
				return (string[])array.Clone();
			}
			if (value is IEnumerable enumerable && !(value is string))
			{
				List<string> list = new List<string>();
				foreach (object item in enumerable)
				{
					list.Add(Convert.ToString(item, CultureInfo.InvariantCulture));
				}
				return list.ToArray();
			}
			Debug.LogWarning("GameConfig 键 " + key + " 类型不匹配（期望字符串数组），沿用默认值");
			return fallback;
		}
	}
}
