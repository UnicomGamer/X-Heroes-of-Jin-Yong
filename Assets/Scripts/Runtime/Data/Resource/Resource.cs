using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;
using UnityEngine;
using Game.Core;
using Game.Data;
using Game.Roles;


namespace Game.Assets
{
	[XmlType("resource")]
	public class Resource : BasePojo
	{
		[XmlAttribute("key")]
		public string Key;

		[XmlAttribute("value")]
		public string Value;

		[XmlAttribute("icon")]
		public string Icon;

		private static List<string> suggestTips = new List<string>();

		private static bool suggestTipInited = false;

		public override string PK
		{
			get
			{
				return Key;
			}
		}

		public static Sprite GetZhujueHead()
		{
			Role role = DataHooks.Team.FirstOrDefault();
			return role != null ? GetImage(role.Head) : null;
		}

		public static string GetRandomSuggestTip()
		{
			if (!suggestTipInited)
			{
				foreach (Resource item in DataRegistry.GetAll<Resource>())
				{
					if (item.Key.StartsWith("小贴士"))
					{
						suggestTips.Add(item.Value);
					}
				}
				suggestTipInited = true;
			}
			if (suggestTips.Count == 0)
			{
				suggestTipInited = false;
				return string.Empty;
			}
			return suggestTips[Tools.GetRandomInt(0, suggestTips.Count - 1)];
		}

		public static Sprite GetIcon(string iconName)
		{
			if (CommonSettings.MOD_MODE && DataHooks.ModSpriteProvider != null)
			{
				Sprite sprite = DataHooks.ModSpriteProvider("Icons/" + iconName);
				if (sprite != null)
				{
					return sprite;
				}
			}
			return Resources.Load<Sprite>("Icons/" + iconName);
		}

		public static Sprite GetBattleBg(string key)
		{
			if (CommonSettings.MOD_MODE && DataHooks.ModSpriteProvider != null)
			{
				Sprite sprite = DataHooks.ModSpriteProvider("BattleBg/" + key);
				if (sprite != null)
				{
					return sprite;
				}
			}
			return DataHooks.BattleBgProvider != null ? DataHooks.BattleBgProvider(key) : null;
		}

		public static Sprite GetImage(string key, bool forceLoadFromResource = false)
		{
			Resource resource = DataRegistry.Get<Resource>(key);
			if (resource == null)
			{
				return null;
			}
			string text = resource.Value.Split('.')[0];
			if (CommonSettings.MOD_MODE && !forceLoadFromResource && DataHooks.ModSpriteProvider != null)
			{
				Sprite sprite = DataHooks.ModSpriteProvider(text);
				if (sprite != null)
				{
					return sprite;
				}
			}
			if (key.StartsWith("地图."))
			{
				return DataHooks.MapSpriteProvider != null ? DataHooks.MapSpriteProvider(text.Split('/').Last()) : null;
			}
			return Resources.Load<Sprite>(text);
		}

		public static void GetMusic(string key, Action<AudioClip> callback)
		{
			Resource resource = DataRegistry.Get<Resource>(key);
			if (resource == null)
			{
				Debug.Log("load invalid music, key=" + key);
				callback(null);
				return;
			}
			string text = resource.Value.Split('.')[0];
			string url = text.Split('/').Last();
			if (CommonSettings.MOD_MODE && DataHooks.ModHasAudioProvider != null && DataHooks.ModHasAudioProvider(text))
			{
				if (DataHooks.ModAudioProvider != null)
				{
					DataHooks.ModAudioProvider(text, callback);
				}
				else
				{
					callback(null);
				}
			}
			else if (DataHooks.AudioProvider != null)
			{
				DataHooks.AudioProvider(url, callback);
			}
			else
			{
				callback(null);
			}
		}

		public static string GetLiezhuan(Role role)
		{
			Resource resource = ((role.Key == "主角") ? DataRegistry.Get<Resource>("人物.主角") : ((!(role.Key == "女主")) ? DataRegistry.Get<Resource>("人物." + role.Name) : DataRegistry.Get<Resource>("人物.女主")));
			if (resource == null)
			{
				return null;
			}
			return resource.Value;
		}

		public static string GetTalentDesc(string talent)
		{
			Resource resource = DataRegistry.Get<Resource>("天赋." + talent);
			if (resource == null)
			{
				return null;
			}
			return resource.Value.Split('#')[1];
		}

		public static int GetTalentCost(string talent)
		{
			Resource resource = DataRegistry.Get<Resource>("天赋." + talent);
			if (resource == null)
			{
				return 0;
			}
			return int.Parse(resource.Value.Split('#')[0]);
		}

		public static byte[] GetBytes(string path, bool loadFromAssetBundle = true)
		{
			if (loadFromAssetBundle)
			{
				return null;
			}
			return Resources.Load<TextAsset>(path).bytes;
		}

		public static string GetTalentInfo(string name, bool displayCost = true)
		{
			string talentDesc = GetTalentDesc(name);
			if (displayCost)
			{
				return string.Format("【{0}】(消耗武学常识:{1}){2}", name, GetTalentCost(name), talentDesc);
			}
			return string.Format("【{0}】{1}", name, talentDesc);
		}
	}
}
