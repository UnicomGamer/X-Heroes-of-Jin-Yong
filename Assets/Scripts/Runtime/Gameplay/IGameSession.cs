using System.Collections.Generic;
using Game.Combat;
using Game.Minigame;
using Game.Quest;

namespace Game.Core
{
	/// <summary>
	/// 场景流程会话契约：由 Game.Bootstrap 的 GameEngine 实现。
	/// Gameplay/UI 通过接口读写战斗入场状态并请求场景切换，不反向引用 Bootstrap 程序集。
	/// </summary>
	public interface IGameSession
	{
		int ArenaHardLevel { get; set; }

		BattleType battleType { get; set; }

		Tower currentTower { get; set; }

		int CurrentTowerIndex { get; set; }

		List<string> BattleSelectRole_CurrentForbbidenKeys { get; }

		CommonSettings.VoidCallBack BattleSelectRole_CurrentCancelCallback { get; set; }

		Battle BattleSelectRole_GeneratedBattle { get; set; }

		CommonSettings.StringCallBack BattleSelectRole_BattleCallback { get; set; }

		string CurrentInTrail { get; set; }

		string CurrentSceneType { get; set; }

		string CurrentSceneValue { get; set; }

		Story RuntimeStory { get; set; }

		CommonSettings.VoidCallBack RuntimeCallback { get; set; }

		void NewGame();

		void NewGameJump();

		void SwitchGameScene(string type, string value);
	}
}
