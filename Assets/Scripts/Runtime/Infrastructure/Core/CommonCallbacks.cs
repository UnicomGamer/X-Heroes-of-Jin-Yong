using System.Collections.Generic;

namespace Game.Core
{
	/// <summary>
	/// 通用回调委托定义（R5 基础设施层）：CommonSettings 继承本类，
	/// 因此既有 <c>CommonSettings.VoidCallBack</c> 等类型用法保持不变，Tools 等基础设施无需依赖 Data 层。
	/// </summary>
	public class CommonCallbacks
	{
		public delegate void VoidCallBack();

		public delegate void IntCallBack(int rst);

		public delegate void Int2CallBack(int x, int y);

		public delegate void ItemCallBack(Dictionary<string, int> items, int point);

		public delegate void StringCallBack(string rst);

		public delegate void ObjectCallBack(object obj);

		public delegate bool JudgeCallback(object obj);
	}
}
