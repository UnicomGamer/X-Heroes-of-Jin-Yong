using System.Collections;
using JyGame;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class AssetBundleTest : MonoBehaviour
{
	public GameObject img;

	public GameObject img2;

	public void OnClicked()
	{
		StartCoroutine(DownloadImage());
	}

	private IEnumerator DownloadImage()
	{
		using (UnityWebRequest req = UnityWebRequestAssetBundle.GetAssetBundle("http://127.0.0.1/assetbundle/maps"))
		using (UnityWebRequest req2 = UnityWebRequestAssetBundle.GetAssetBundle("http://127.0.0.1/assetbundle/battlebg"))
		using (UnityWebRequest req3 = UnityWebRequestAssetBundle.GetAssetBundle("http://127.0.0.1/assetbundle/audios"))
		{
			yield return req.SendWebRequest();
			yield return req2.SendWebRequest();
			yield return req3.SendWebRequest();
			AssetBundle mab = null;
			AssetBundle mab2 = null;
			AssetBundle mab3 = null;
			if (req.result != UnityWebRequest.Result.Success)
			{
				Debug.Log(req.error);
			}
			else
			{
				mab = DownloadHandlerAssetBundle.GetContent(req);
				Sprite p = mab.LoadAsset<Sprite>("dalunsizhengdian");
				img.GetComponent<Image>().sprite = p;
			}
			if (req2.result != UnityWebRequest.Result.Success)
			{
				Debug.Log(req2.error);
			}
			else
			{
				mab2 = DownloadHandlerAssetBundle.GetContent(req2);
				Sprite p2 = mab2.LoadAsset<Sprite>("city");
				img2.GetComponent<Image>().sprite = p2;
			}
			if (req3.result != UnityWebRequest.Result.Success)
			{
				Debug.Log(req3.error);
			}
			else
			{
				mab3 = DownloadHandlerAssetBundle.GetContent(req3);
				AudioClip c = mab3.LoadAsset<AudioClip>("city1");
				AudioManager.Instance.audioMgr.clip = c;
				AudioManager.Instance.audioMgr.Play();
			}
			yield return 0;
		}
	}

	private void Start()
	{
	}

	private void Update()
	{
	}
}
