using Game.Combat;

namespace Game.Quest
{
	/// <summary>
	/// 剧情动作游标与结果分支状态机（Game.Story）：
	/// 负责当前 Story、动作索引、SELECT 结果、连续跳过对白标记与结果条件匹配。
	/// 具体动作的界面表现仍由 Game.UI.MapUI 执行。
	/// </summary>
	public class StoryFlow
	{
		private int actionIndex;

		public Story Story { get; private set; }

		public string Result { get; set; } = "0";

		public bool JumpDialogs { get; private set; }

		public bool HasStory
		{
			get
			{
				return Story != null && Story.Actions != null;
			}
		}

		public void Start(Story story)
		{
			Story = story;
			actionIndex = 0;
			Result = "0";
			JumpDialogs = false;
		}

		/// <summary>推进到下一动作；返回 false 表示剧情已结束（并清除跳对白状态）。</summary>
		public bool TryAdvance(out StoryAction action)
		{
			if (!HasStory)
			{
				action = null;
				return false;
			}
			actionIndex++;
			if (actionIndex > Story.Actions.Count)
			{
				JumpDialogs = false;
				action = null;
				return false;
			}
			action = Story.Actions[actionIndex - 1];
			return true;
		}

		public void RequestJumpDialogs()
		{
			JumpDialogs = true;
		}

		/// <summary>进入动作前的跳对白判定：非 DIALOG 动作清除跳转标记；DIALOG 返回当前是否应跳过。</summary>
		public bool BeginAction(string actionType)
		{
			if (actionType != "DIALOG")
			{
				JumpDialogs = false;
				return false;
			}
			return JumpDialogs;
		}

		/// <summary>按当前 Result 找到第一条 ret 匹配且条件全部成立的结果分支。</summary>
		public StoryResult FindMatchingResult()
		{
			if (Story == null)
			{
				return null;
			}
			foreach (StoryResult result in Story.Results)
			{
				if (result.ret == null)
				{
					result.ret = "0";
				}
				if (!result.ret.Equals(Result))
				{
					continue;
				}
				bool flag = true;
				if (result.Conditions != null)
				{
					foreach (Condition condition in result.Conditions)
					{
						if (!condition.IsTrue)
						{
							flag = false;
							break;
						}
					}
				}
				if (flag)
				{
					return result;
				}
			}
			return null;
		}
	}
}
