using System.Collections.Generic;
using UnityEngine;
using Game.Combat;
using Game.Core;
using Game.Items;
using Game.Quest;
using Game.Roles;

namespace Game.Combat
{
	/// <summary>Data 层可访问的战斗角色表现契约，由 Game.Combat.BattleSprite 实现。</summary>
	public interface IBattleSprite
	{
		Role Role { get; }

		int Team { get; }

		int X { get; }

		int Y { get; }

		int Hp { get; set; }

		int MaxHp { get; }

		int Mp { get; set; }

		int Balls { get; set; }

		bool HasBuff(string name);

		IBuffInstance GetBuff(string name);

		int GetBuffLevel(string name);

		void Addbuff(string name, int level, int round);

		void Say(string content);

		void RandomSay(string[] contents);

		void AttackInfo(string text, Color color);

		void Refresh();

		void ClearBuffs();

		SkillBox CurrentSkill { get; set; }
	}

	/// <summary>Data 层/扩展接口可访问的战斗战场契约，由 Game.Combat.BattleField 实现。</summary>
	public interface IBattleField
	{
		System.Collections.Generic.IEnumerable<IBattleSprite> Sprites { get; }

		void Attack(IBattleSprite source, SkillBox skill, int x, int y);

		void Log(string msg);
	}

	/// <summary>战斗结算奖励契约，由 Gameplay 的 BonusLogic 实现，Combat 通过 DataHooks.CreateBattleBonus 创建。</summary>
	public interface IBattleBonus
	{
		int Money { get; }

		int Exp { get; }

		int Yuanbao { get; }

		List<ItemInstance> Items { get; }

		void Run();
	}

	/// <summary>物品选择菜单界面契约（由 UI.ItemMenu 实现）。</summary>
	public interface IItemMenu
	{
		void Show(string title, List<ItemInstance> items, CommonSettings.ObjectCallBack callback, CommonSettings.VoidCallBack cancelCallback = null, CommonSettings.JudgeCallback isItemActiveCallback = null);

		void Show(string title, Dictionary<ItemInstance, int> items, CommonSettings.ObjectCallBack callback, CommonSettings.VoidCallBack cancelCallback = null, CommonSettings.JudgeCallback isItemActiveCallback = null);

		void Hide();
	}

	/// <summary>消息框界面契约（由 UI.MessageBoxUI 实现）。</summary>
	public interface IMessageBox
	{
		void Show(string title, string text, Color color, CommonSettings.VoidCallBack callback = null, string confirmText = "确认");

		void Hide();
	}

	/// <summary>物品/技能详情面板契约（由 UI.ItemSkillDetailPanelUI 实现）。</summary>
	public interface IItemSkillDetailPanel
	{
		void Show(ItemInstance item, ItemDetailMode mode, CommonSettings.VoidCallBack confirmCallback = null, CommonSettings.VoidCallBack cancelCallback = null, CommonSettings.VoidCallBack confirm2Callback = null);

		void Hide();
	}

	/// <summary>角色详情面板契约（由 UI.RolePanelUI 实现）。</summary>
	public interface IRolePanel
	{
		void Show(Role role, CommonSettings.VoidCallBack cancelCallback = null, bool isActive = true);

		void Hide();
	}

	/// <summary>战斗技能选择面板契约（由 UI.BattleSkillSelectPanelUI 实现）。</summary>
	public interface IBattleSkillSelectPanel
	{
		void Clear();

		void SetCurrent(SkillBox cs);

		void AddItem(GameObject item);
	}

	/// <summary>战斗技能选择项契约（由 UI.BattleSkillSelectItemUI 实现）。</summary>
	public interface IBattleSkillSelectItem
	{
		void Bind(SkillBox skill, IBattleSprite currentSprite);
	}

	/// <summary>战斗角色列表面板契约（由 UI.BattleRoleListPanelUI 实现）。</summary>
	public interface IBattleRoleListPanel
	{
		void Show(IEnumerable<IBattleSprite> sprites);
	}

	/// <summary>提示框契约（由 UI.ToolTipUI 实现）。</summary>
	public interface IToolTip
	{
		void HideToolTip();
	}

	/// <summary>扩展接口可访问的 Buff 实例契约，由 Game.Combat.BuffInstance 实现。</summary>
	public interface IBuffInstance
	{
		string Name { get; }

		int Level { get; set; }

		IBattleSprite Owner { get; }
	}

	/// <summary>AI 扩展接口的 BattleAI 标记契约，由 Game.Combat.BattleAI 实现。</summary>
	public interface IBattleAI
	{
	}
}

namespace Game.Core
{
	/// <summary>按接口查找 MonoBehaviour 的辅助方法（避免下层代码直接引用具体 UI 类型）。</summary>
	public static class ComponentInterfaces
	{
		public static T Get<T>(GameObject gameObject) where T : class
		{
			if (gameObject == null)
			{
				return null;
			}
			MonoBehaviour[] components = gameObject.GetComponents<MonoBehaviour>();
			foreach (MonoBehaviour component in components)
			{
				if (component is T target)
				{
					return target;
				}
			}
			return null;
		}

		public static T GetInChildren<T>(GameObject gameObject, bool includeInactive = false) where T : class
		{
			if (gameObject == null)
			{
				return null;
			}
			MonoBehaviour[] components = gameObject.GetComponentsInChildren<MonoBehaviour>(includeInactive);
			foreach (MonoBehaviour component in components)
			{
				if (component is T target)
				{
					return target;
				}
			}
			return null;
		}
	}

	/// <summary>剧情动作扩展点需要的最小宿主契约，由负责执行剧情动作的界面/运行器实现。</summary>
	public interface IStorySceneHost
	{
		void ExecuteNextStoryAction(CommonSettings.VoidCallBack callback);
	}

	/// <summary>地图/剧情场景界面契约，由 Game.UI.MapUI 实现；Gameplay 通过接口访问地图，不反向引用 UI 类型。</summary>
	public interface IMapScene : IStorySceneHost
	{
		IItemMenu itemMenu { get; }

		IItemSkillDetailPanel itemDetailPanel { get; }

		void LoadMap(string mapName);

		void LoadStory(string storyName);

		void LoadStory(Story story, CommonSettings.VoidCallBack callback = null);

		void LoadSelection(string title, List<string> opts, CommonSettings.IntCallBack callback, string roleKey = "汉家松鼠");

		void LoadSelection(StoryAction selection, CommonSettings.IntCallBack callback);

		void JumpDialogs(CommonSettings.VoidCallBack callback = null);

		void RefreshRoleState();

		void OnMapScaleChanged();
	}
}
