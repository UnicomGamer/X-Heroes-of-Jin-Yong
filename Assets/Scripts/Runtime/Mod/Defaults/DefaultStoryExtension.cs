using System;
using Game.Combat;
using Game.Core;
using Game.Mod.Abstraction;
using Game.Quest;
using UnityEngine;

namespace Game.Mod.Defaults
{
	/// <summary>
	/// GameEngine.lua / triggerlogic.lua / main.lua 初始化回调的默认实现（原版默认行为逐行对译）。
	/// </summary>
	public class DefaultStoryExtension : IStoryExtension
	{
		private static readonly string[] ExtensionConditions = new string[1] { "is_zhujue_name" };

		public void OnResourcesInitialized()
		{
			FileLogger.instance.Log("game started..");
		}

		public bool HandleConsole(GameEngine gameEngine, string type, string value)
		{
			if (type == "test")
			{
				Debug.Log(value);
				return true;
			}
			if (type == "get_money")
			{
				RuntimeData.Instance.Money = RuntimeData.Instance.Money + int.Parse(value);
				AudioManager.Instance.PlayEffect("音效.升级");
				// 原 Lua 为 RuntimeData.Instance.MapUI（不存在该大小写成员），此处按真实字段 mapUI 访问
				RuntimeData.Instance.mapUI?.RefreshRoleState();
				return true;
			}
			if (type == "play_music")
			{
				AudioManager.Instance.Play(value);
				return true;
			}
			return false;
		}

		public bool HandleStoryAction(MapUI mapUI, StoryAction action, string[] paras, CommonSettings.VoidCallBack callback)
		{
			if (action.type == "TEST_PRINT")
			{
				Debug.Log(action.value);
				mapUI.ExecuteNextStoryAction(callback);
				return true;
			}
			return false;
		}

		public string GetJianghuContent(AchievementPanelUI panel)
		{
			string result = "道德：<color='red'>" + RuntimeData.Instance.Daode + "</color>\n";
			result = result + "女主角好感：<color='red'>" + RuntimeData.Instance.getHaogan() + "</color>\n";
			result = result + "本周目生命、内力上限：<color='red'>" + CommonSettings.MAX_HPMP + "</color>\n";
			result = result + "松鼠旅馆箱子存储量：<color='red'>" + RuntimeData.Instance.XiangziCount + "/" + RuntimeData.Instance.MaxXiangziItemCount + "</color>\n";
			result = result + "\n";
			result = result + "亲爱的大侠，您在金X的世界中一共：\n";
			result = result + "  死亡：<color='red'>" + ModData.GetParam(ModData.DEAD_KEY) + "次</color>\n";
			result = result + "  存档：<color='red'>" + ModData.GetParam(ModData.SAVE_KEY) + "次</color>\n";
			result = result + "  击杀：<color='red'>" + ModData.GetParam(ModData.TOTALKILL_KEY) + "个</color>\n";
			result = result + "  通关次数：<color='red'>" + ModData.GetParam(ModData.END_COUNT_KEY) + "</color>\n";
			result = result + "  最高周目：<color='red'>" + Math.Max(RuntimeData.Instance.Round, ModData.GetParam(ModData.MAX_ROUND_KEY)) + "</color>\n";
			return result;
		}

		public string[] GetExtensionConditions()
		{
			return ExtensionConditions;
		}

		public bool JudgeCondition(Condition condition)
		{
			if (condition.type == "is_zhujue_name")
			{
				return RuntimeData.Instance.Team.Count > 0 && RuntimeData.Instance.Team[0].Name == condition.value;
			}
			return false;
		}
	}
}
