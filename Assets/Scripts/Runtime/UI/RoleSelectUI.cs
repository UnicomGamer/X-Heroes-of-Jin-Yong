using System.Collections.Generic;
using UnityEngine;
using Game.Core;
using Game.Combat;
using Game.Assets;

public class RoleSelectUI : MonoBehaviour
{
	public GameObject RoleMenuObj;

	public RoleSelectMenu selectMenu
	{
		get
		{
			return RoleMenuObj.GetComponent<RoleSelectMenu>();
		}
	}

	public void Load(string battleKey, List<string> forbiddenKeys, CommonSettings.VoidCallBack cancelCallback)
	{
		Battle battle = ResourceManager.Get<Battle>(battleKey);
		selectMenu.Show(battle, forbiddenKeys, cancelCallback);
	}

	private void Start()
	{
		Init();
		IGameSession gameEngine = RuntimeData.Instance.gameEngine;
		Battle battle = ResourceManager.Get<Battle>(gameEngine.CurrentSceneValue);
		if (battle == null)
		{
			Debug.LogError("RoleSelectUI: 找不到战斗 key '" + gameEngine.CurrentSceneValue + "'，无法进入选人。请确认剧情/战斗配置了正确的 battle key。");
			return;
		}
		Load(battle.Key, gameEngine.BattleSelectRole_CurrentForbbidenKeys, gameEngine.BattleSelectRole_CurrentCancelCallback);
	}

	private void Init()
	{
	}

	private void Update()
	{
	}
}
