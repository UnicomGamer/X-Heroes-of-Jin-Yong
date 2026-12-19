using System;
using Game.Core;
using Game.Mod.Adapters;
using Game.Mod.Defaults;

namespace Game.Mod.Abstraction
{
	/// <summary>
	/// 7 组扩展接口的注册表。本体调用点只通过这里访问扩展点，不再直接 LuaManager.Call 扩展回调。
	/// 默认实现是原版 Lua 示例行为的 C# 内联；MOD_MODE 下安装 LuaExtensionAdapter 以兼容旧 Mod 的 jygame/*.lua 覆写。
	/// </summary>
	public static class ExtensionRegistry
	{
		public static IBattleExtension Battle { get; private set; }

		public static IAttackExtension Attack { get; private set; }

		public static IBuffExtension Buff { get; private set; }

		public static ISkillExtension Skill { get; private set; }

		public static IAIExtension AI { get; private set; }

		public static IItemExtension Item { get; private set; }

		public static IStoryExtension Story { get; private set; }

		/// <summary>每次安装/注册实现时递增，供缓存扩展数据的调用方（如 TriggerLogic）感知变更。</summary>
		public static int Revision { get; private set; }

		static ExtensionRegistry()
		{
			InstallDefaults();
		}

		public static void InstallDefaults()
		{
			Battle = new DefaultBattleExtension();
			Attack = new DefaultAttackExtension();
			Buff = new DefaultBuffExtension();
			Skill = new DefaultSkillExtension();
			AI = new DefaultAIExtension();
			Item = new DefaultItemExtension();
			Story = new DefaultStoryExtension();
			Revision++;
		}

		public static void InstallLuaAdapters()
		{
			LuaExtensionAdapter adapter = new LuaExtensionAdapter();
			Battle = adapter;
			Attack = adapter;
			Buff = adapter;
			Skill = adapter;
			AI = adapter;
			Item = adapter;
			Story = adapter;
			Revision++;
		}

		/// <summary>按当前环境选择实现：有 Mod 时走 Lua 适配器（旧 Mod 可能覆盖了 jygame/*.lua），否则走 C# 默认实现。</summary>
		public static void InstallForEnvironment()
		{
			if (CommonSettings.MOD_MODE)
			{
				InstallLuaAdapters();
			}
			else
			{
				InstallDefaults();
			}
		}

		public static void Register(IBattleExtension extension)
		{
			Battle = extension ?? throw new ArgumentNullException(nameof(extension));
			Revision++;
		}

		public static void Register(IAttackExtension extension)
		{
			Attack = extension ?? throw new ArgumentNullException(nameof(extension));
			Revision++;
		}

		public static void Register(IBuffExtension extension)
		{
			Buff = extension ?? throw new ArgumentNullException(nameof(extension));
			Revision++;
		}

		public static void Register(ISkillExtension extension)
		{
			Skill = extension ?? throw new ArgumentNullException(nameof(extension));
			Revision++;
		}

		public static void Register(IAIExtension extension)
		{
			AI = extension ?? throw new ArgumentNullException(nameof(extension));
			Revision++;
		}

		public static void Register(IItemExtension extension)
		{
			Item = extension ?? throw new ArgumentNullException(nameof(extension));
			Revision++;
		}

		public static void Register(IStoryExtension extension)
		{
			Story = extension ?? throw new ArgumentNullException(nameof(extension));
			Revision++;
		}
	}
}
