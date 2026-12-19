using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using Game.Core.Scripting;
using Game.Quest;
using Game.Items;
using Game.Roles;
using Game.Assets;



namespace Game.UI
{
	// 原 [LuaCallCSharp] 标记已移除（R3 起业务文件不引用 xLua 类型）；生成包装仍保留在 Assets/XLua/Gen/Game_UI_RollRoleUIWrap.cs。
	public class RollRoleUI : MonoBehaviour
	{
		public GameObject rolePanelObj;

		public GameObject headSelectPanelObj;

		public GameObject NameInputPanel;

		public GameObject selectPanelObj;

		public GameObject MultiSelectItemObj;

		public GameObject RoleConfirmButtonObj;

		public GameObject RoleResetButtonObj;

		public List<int> results = new List<int>();

		public Role makeRole;

		public int makeMoney;

		public List<Item> makeItems;

		public string selectHeadKey;

		private RollRoleService _rollRoleService;

		public NameInputPanel nameInputPanel
		{
			get
			{
				return NameInputPanel.GetComponent<NameInputPanel>();
			}
		}

		public HeadSelectMenu headSelectMenu
		{
			get
			{
				return headSelectPanelObj.transform.Find("HeadMenu").GetComponent<HeadSelectMenu>();
			}
		}

		public RolePanelUI rolePanel
		{
			get
			{
				return rolePanelObj.GetComponent<RolePanelUI>();
			}
		}

		public Text SelectTitle
		{
			get
			{
				return selectPanelObj.transform.Find("TitleText").GetComponent<Text>();
			}
		}

		public SelectMenu selectMenu
		{
			get
			{
				return selectPanelObj.transform.Find("SelectMenu").GetComponent<SelectMenu>();
			}
		}

		/// <summary>
		/// rollrole.lua 的兼容入口：由 xLua 生成包装传入 LuaTable/LuaFunction（此处以 object 接收，避免业务文件引用 xLua 类型）。
		/// </summary>
		public void LoadSelection(string title, object opts, object callback)
		{
			List<string> list = LuaScriptRuntime.ReadStringList(opts);
			LoadSelection(title, list, LuaScriptRuntime.MakeIntCallback(callback));
		}

		public void LoadSelection(string title, List<string> opts, CommonSettings.IntCallBack callback)
		{
			StoryAction storyAction = new StoryAction();
			storyAction.type = "SELECT";
			storyAction.value = "汉家松鼠#" + title;
			foreach (string opt in opts)
			{
				string text = opt;
				storyAction.value = storyAction.value + "#" + text;
			}
			LoadSelection(storyAction, callback);
		}

		public void LoadSelection(StoryAction selection, CommonSettings.IntCallBack callback)
		{
			selectMenu.Clear();
			string[] array = selection.value.Split('#');
			string text = array[0];
			string text2 = array[1];
			SelectTitle.text = text2;
			for (int i = 2; i < array.Length; i++)
			{
				int index = i - 2;
				GameObject gameObject = Object.Instantiate(MultiSelectItemObj);
				gameObject.transform.Find("Text").GetComponent<Text>().text = array[i];
				gameObject.GetComponent<Button>().onClick.AddListener(delegate
				{
					selectPanelObj.SetActive(false);
					selectMenu.Hide();
					callback(index);
				});
				selectMenu.AddItem(gameObject);
			}
			selectPanelObj.SetActive(true);
			selectMenu.Show();
		}

		public void Show()
		{
			if (UseLegacyLuaRollRole())
			{
				LuaManager.Call("ROLLROLE_start", this);
				return;
			}
			AudioManager.Instance.Play("音乐.七秀");
			_rollRoleService = new RollRoleService();
			results = _rollRoleService.Results;
			_rollRoleService.Start(RuntimeData.Instance.Round, RuntimeData.Instance.AutoSaveOnly);
			ShowQuestion(0);
		}

		/// <summary>MOD_MODE 下保留旧 Mod 可能覆盖的 rollrole.lua（过渡期兼容，R6 统一处理）；非 Mod 走 C# RollRoleService。</summary>
		private static bool UseLegacyLuaRollRole()
		{
			return CommonSettings.MOD_MODE;
		}

		private void ShowQuestion(int index)
		{
			if (!_rollRoleService.TryGetQuestion(index, out string title, out List<string> options))
			{
				ShowInputName();
				return;
			}
			LoadSelection(title, options, delegate(int choice)
			{
				results.Add(choice);
				ShowQuestion(index + 1);
			});
		}

		private void ShowInputName()
		{
			nameInputPanel.Show("小虾米", delegate(string name)
			{
				RuntimeData.Instance.maleName = name;
				ShowHeadSelect();
			});
		}

		private void ShowHeadSelect()
		{
			headSelectPanelObj.SetActive(true);
			headSelectMenu.Show(RollRoleService.HeadList, delegate(string selectKey)
			{
				headSelectPanelObj.SetActive(false);
				selectHeadKey = selectKey;
				LoadSelection("欢迎来到金庸群侠传的世界", new List<string> { "继续.." }, delegate
				{
					Reset();
				});
			});
		}

		private void Reset()
		{
			if (UseLegacyLuaRollRole())
			{
				LuaManager.Call("ROLLROLE_Reset", this);
				return;
			}
			if (_rollRoleService == null)
			{
				_rollRoleService = new RollRoleService();
				_rollRoleService.Results.AddRange(results);
				results = _rollRoleService.Results;
			}
			_rollRoleService.SelectHeadKey = selectHeadKey;
			_rollRoleService.MakeBeginningCondition();
			_rollRoleService.MakeRandomCondition();
			makeRole = _rollRoleService.MakeRole;
			makeMoney = _rollRoleService.MakeMoney;
			makeItems = _rollRoleService.MakeItems;
			selectHeadKey = _rollRoleService.SelectHeadKey;
			RoleConfirmButtonObj.SetActive(true);
			RoleResetButtonObj.SetActive(true);
			rolePanelObj.transform.Find("CancelButton").gameObject.SetActive(false);
			rolePanel.Show(makeRole);
		}

		public List<Item> GenerateEmptyItems()
		{
			return new List<Item>();
		}

		public void MakeRandomCondition()
		{
			RollRoleService.MakeRandomCondition(makeRole);
		}

		public void MakeZhoumuAndShilianBonus()
		{
			RollRoleService.MakeZhoumuAndShilianBonus(makeItems);
		}

		private void JumpSelectCallback(int rst)
		{
			RuntimeData.Instance.Money = makeMoney;
			RuntimeData.Instance.Team.Clear();
			RuntimeData.Instance.Follow.Clear();
			RuntimeData.Instance.Team.Add(makeRole);
			RuntimeData.Instance.Items.Clear();
			foreach (Item makeItem in makeItems)
			{
				Item item = makeItem;
				RuntimeData.Instance.addItem(item);
			}
			List<string> list = new List<string>();
			list.Clear();
			int bonusIndex;
			switch (RuntimeData.Instance.Round)
			{
			case 1:
				bonusIndex = 0;
				break;
			case 2:
				bonusIndex = 1;
				break;
			case 3:
				bonusIndex = 2;
				break;
			case 4:
				bonusIndex = 3;
				break;
			default:
				bonusIndex = 4;
				break;
			}
			foreach (string roleKey in GetBonusRoles(bonusIndex))
			{
				list.Add(roleKey);
			}
			if (list.Count > 0)
			{
				RuntimeData.Instance.Team.Add(ResourceManager.Get<Role>(list[Tools.GetRandomInt(0, list.Count) % list.Count]).Clone());
			}
			if (rst == 0)
			{
				RuntimeData.Instance.gameEngine.NewGame();
			}
			else
			{
				RuntimeData.Instance.gameEngine.NewGameJump();
			}
			base.gameObject.SetActive(false);
		}

		private static string[] GetBonusRoles(int index)
		{
			if (UseLegacyLuaRollRole())
			{
				string[] roles = LuaManager.Call<string[]>("ROLLROLE_getBonusRole", new object[1] { index });
				return roles ?? new string[0];
			}
			return RollRoleService.GetBonusRole(index);
		}

		public void okButton_Click()
		{
			JumpSelectCallback(1);
		}

		public void resetButton_Click()
		{
			AudioManager.Instance.PlayEffect("音效.装备");
			Reset();
		}

		private void Start()
		{
			Show();
		}

		private void Update()
		{
		}
	}
}
