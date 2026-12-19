using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using Game.Core;
using Game.Assets;
using Game.Save;

namespace Game.Mod
{
	public class ModEditorResourceManager
	{
		public static Dictionary<string, string> sprites = new Dictionary<string, string>();

		public static Dictionary<string, string> audios = new Dictionary<string, string>();

		public static Dictionary<string, string> xmls = new Dictionary<string, string>();

		public static Dictionary<string, Texture2D> textureCache = new Dictionary<string, Texture2D>();

		static ModEditorResourceManager()
		{
			Tools.ClearTextureCache = textureCache.Clear;
		}

		public static Sprite GetSprite(string key)
		{
			if (!sprites.ContainsKey(key))
			{
				return null;
			}
			return LoadSprite(sprites[key]);
		}

		public static void GetAudioClip(string key, Action<AudioClip> callback)
		{
			if (!audios.ContainsKey(key))
			{
				callback(null);
			}
			else
			{
				LoadAudio(audios[key], callback);
			}
		}

		public static string GetXml(string path)
		{
			if (xmls.ContainsKey(path))
			{
				return xmls[path];
			}
			return null;
		}

		public static void Clear()
		{
			sprites.Clear();
			audios.Clear();
			xmls.Clear();
		}

		public static void AddSprite(string key, string path)
		{
			if (!sprites.ContainsKey(key))
			{
				sprites.Add(key, path);
			}
		}

		public static void AddAudio(string key, string path)
		{
			if (!audios.ContainsKey(key))
			{
				audios.Add(key, path);
			}
		}

		public static IEnumerator LoadXml(string path, CommonSettings.VoidCallBack callback)
		{
			using (UnityWebRequest www = UnityWebRequest.Get(ResourcePaths.ModBaseUrl + path))
			{
				yield return www.SendWebRequest();
				if (www.result != UnityWebRequest.Result.Success)
				{
					Debug.LogError(www.error);
				}
				else
				{
					string key = path.Split('.')[0];
					if (!xmls.ContainsKey(key))
					{
						xmls.Add(key, www.downloadHandler.text);
					}
					callback();
				}
			}
		}

		public static Sprite LoadSprite(string path)
		{
			if (textureCache.ContainsKey(path))
			{
				Texture2D texture2D = textureCache[path];
				return Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f));
			}
			AssetBundleManager.ModResourceData[] data = AssetBundleManager.data.data;
			foreach (AssetBundleManager.ModResourceData modResourceData in data)
			{
				if (modResourceData.url.Equals(path))
				{
					Texture2D t = new Texture2D(modResourceData.w, modResourceData.h);
					t.SetPixel(0, 0, Color.white);
					Sprite result = Sprite.Create(t, new Rect(0f, 0f, t.width, t.height), new Vector2(0.5f, 0.5f));
					string url = ResourcePaths.ModBaseUrl + path;
					CoroutineRunner.Run(Tools.DownloadIntoTexture(t, url, delegate
					{
						textureCache[path] = t;
					}));
					return result;
				}
			}
			return null;
		}

		public static void LoadAudio(string path, Action<AudioClip> callback)
		{
			if (!Application.isMobilePlatform)
			{
				path = path.Replace(".mp3", ".ogg");
			}
			string url = ResourcePaths.ModBaseUrl + path;
			CoroutineRunner.Run(LoadAudioAsync(url, callback));
		}

		private static IEnumerator LoadAudioAsync(string url, Action<AudioClip> callback)
		{
			using (UnityWebRequest req = UnityWebRequestMultimedia.GetAudioClip(url, AudioType.UNKNOWN))
			{
				yield return req.SendWebRequest();
				if (req.result == UnityWebRequest.Result.Success)
				{
					callback(DownloadHandlerAudioClip.GetContent(req));
				}
				else
				{
					Debug.LogError(req.error);
					callback(null);
				}
			}
		}
	}
}
