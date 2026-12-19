using System.Collections;
using UnityEngine;

namespace Game.Core
{
	/// <summary>基础设施层的通用协程宿主，供无 MonoBehaviour 上下文的基础设施/资源加载代码启动协程。</summary>
	public class CoroutineRunner : MonoBehaviour
	{
		private static CoroutineRunner instance;

		public static Coroutine Run(IEnumerator routine)
		{
			if (instance == null)
			{
				GameObject host = new GameObject("Coroutine Runner");
				Object.DontDestroyOnLoad(host);
				host.hideFlags = HideFlags.HideInHierarchy;
				instance = host.AddComponent<CoroutineRunner>();
			}
			return instance.StartCoroutine(routine);
		}
	}
}
