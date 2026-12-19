using Game.Combat;
using Game.Mod.Abstraction;
using Game.Roles;

namespace Game.Mod.Defaults
{
	/// <summary>skill.lua 默认行为的内联实现（原样返回范围）。</summary>
	public class DefaultSkillExtension : ISkillExtension
	{
		public int GetSize(SkillBox skill, Role owner, int size)
		{
			return size;
		}

		public int GetCastSize(SkillBox skill, Role owner, int size)
		{
			return size;
		}
	}
}
