using Game.Combat;
using Game.Mod.Abstraction;

namespace Game.Mod.Defaults
{
	/// <summary>AI.lua 默认行为的内联实现（不接管 AI，返回 null 使用内置逻辑）。</summary>
	public class DefaultAIExtension : IAIExtension
	{
		public AIResult GetAIResult(IBattleAI battleAI, AIResult result)
		{
			return null;
		}
	}
}
