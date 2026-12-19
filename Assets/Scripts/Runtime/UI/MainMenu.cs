using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Game.Core;
using Game.Mod;
using Game.Assets;

public class MainMenu : MonoBehaviour
{
	public GameObject savePanelObj;

	public GameObject musicPanelObj;

	public GameObject logoObj;

	public GameObject infoTextObj;

	public GameObject versionTextObj;

	public Text modText;

	public GameObject confirmButtonObj;

	public GameObject uiCanvas;

	public GameObject versionCheckCanvas;

	public GameObject messageBoxObj;

	public GameObject copyRightTextObj;

	public Image backgroundImage;

	public GameObject ClearAllConfirmPanelObj;

	private int _clearAllCount;

	private static bool _mod_editor_checked;

	public static bool Touched;

	public void OnNewGame()
	{
		RuntimeData.Instance.Init();
		LoadingUI.Load("RollRole");
	}

	public void OnLoad()
	{
		savePanelObj.GetComponent<SavePanelUI>().Show(SavePanelMode.LOAD);
	}

	public void OnMusic()
	{
		musicPanelObj.GetComponent<MusicPanelUI>().Show();
	}

	public void OnDeveloper()
	{
		RuntimeData.Instance.gameEngine.SwitchGameScene("story", "aboutus_main");
	}

	public void OnMod()
	{
		SceneManager.LoadScene("ModSelect");
	}

	public void OnGameFinButton()
	{
		SceneManager.LoadScene("MainMenu");
	}

	public void OnDebugClearAll()
	{
		_clearAllCount++;
		if (_clearAllCount > 10)
		{
			ClearAllConfirmPanelObj.SetActive(true);
		}
	}

	public void OnConfirmClear()
	{
		ModData.ClearAll();
		ClearAllConfirmPanelObj.SetActive(false);
	}

	public void OnCancelClear()
	{
		ClearAllConfirmPanelObj.SetActive(false);
		_clearAllCount = 0;
	}

	private void Start()
	{
		LuaManager.Reload();
		if (CommonSettings.MOD_MODE)
		{
			if (!_mod_editor_checked && CommonSettings.CHECK_SCRIPT_RESOURCE)
			{
				ResourceChecker.CheckAll(new FileLogger());
				_mod_editor_checked = true;
			}
			copyRightTextObj.GetComponent<Text>().text = "版权声明：金庸群侠传X（MOD版）所有非官方发布的MOD，MOD作者负有全部责任。涉及的游戏内容、素材、发布行为，均与汉家松鼠工作室无关。";
			modText.text = string.Format("MOD版本:{0}(V{1})", ModData.CurrentMod.name, ModData.CurrentMod.version);
		}
		else
		{
			modText.text = string.Empty;
		}
		uiCanvas.gameObject.SetActive(false);
		versionCheckCanvas.gameObject.SetActive(true);
		confirmButtonObj.gameObject.SetActive(false);
		versionTextObj.GetComponent<Text>().text = string.Format("客户端版本: V{0}", "1.1.0.6");
		if (!AssetBundleManager.IsInited && !AssetBundleManager.IsFailed && !CommonSettings.MOD_MODE)
		{
			// 直接打开 MainMenu 场景（跳过 ModSelect→Loading）时补加载资源包，否则主菜单/大地图的 `地图.*` 背景会因 maps AB 未就绪而纯黑。
			StartCoroutine(EnsureAssetBundlesThenShowMenu());
		}
		else
		{
			ShowMainMenu();
		}
	}

	private IEnumerator EnsureAssetBundlesThenShowMenu()
	{
		bool done = false;
		AssetBundleManager.Init(this, delegate
		{
			done = true;
		});
		while (!done && !AssetBundleManager.IsFailed)
		{
			yield return null;
		}
		ShowMainMenu();
	}

	private void ShowMainMenu()
	{
		uiCanvas.gameObject.SetActive(true);
		versionCheckCanvas.gameObject.SetActive(false);
		if (!RuntimeData.Instance.IsInited)
		{
			RuntimeData.Instance.Init();
		}
		string config = LuaManager.GetConfig("MAINMENU_BG");
		if (!string.IsNullOrEmpty(config) && Resource.GetImage(config) != null)
		{
			backgroundImage.sprite = Resource.GetImage(config);
		}
		string config2 = LuaManager.GetConfig("MAINMENU_MUSIC");
		AudioManager.Instance.Play(config2);
	}

	private void JudgeVersion(string versionInfo)
	{
		if (versionInfo.Contains("1.1.0.6"))
		{
			ShowMainMenu();
		}
		else
		{
			infoTextObj.GetComponent<Text>().text = "当前版本已过期，请更新版本。\n安卓设备需要重新下载并安装APK，网页版需要刷新页面。（存档不会删除）\n详情请访问游戏官网 <color='red'>http://www.jy-x.com</color>";
		}
	}

	private IEnumerator TouchServer(CommonSettings.StringCallBack callback)
	{
		string uuid = SystemInfo.operatingSystem + "_" + SystemInfo.deviceUniqueIdentifier + "_" + SystemInfo.deviceName + "_1.1.0.6";
		uuid = uuid.Replace(" ", string.Empty);
		string url = "http://www.jy-x.com/jygame/touchserver/touch.php?id=" + UnityWebRequest.EscapeURL(uuid);
		Debug.Log(url);
		Touched = true;
		using (UnityWebRequest www = UnityWebRequest.Get(url))
		{
			yield return www.SendWebRequest();
			if (www.result == UnityWebRequest.Result.Success)
			{
				callback(www.downloadHandler.text);
			}
			else
			{
				infoTextObj.GetComponent<Text>().text = "网络连接出错，点击重试";
				confirmButtonObj.gameObject.SetActive(true);
				StartCoroutine(TouchServer(JudgeVersion));
			}
		}
	}

	public void ErrorConfirmButtonClicked()
	{
		confirmButtonObj.gameObject.SetActive(false);
		infoTextObj.GetComponent<Text>().text = "正在校验版本，请稍后....";
	}

	public void OnHomepageClicked()
	{
		Tools.openURL("https://github.com/UnicomGamer/X-Heroes-of-Jin-Yong");
	}
}
