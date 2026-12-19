using System.Collections.Generic;
using Game.Core;
using Game.Items;
using Game.Roles;

namespace Game.UI
{
	/// <summary>
	/// 原 jygame/rollrole.lua（R4 移植）的 C# 版本：创角问答数据、初始角色配平、难度分支与随机修正。
	/// 非 Mod 环境由 RollRoleUI 直接驱动本服务；MOD_MODE 下 RollRoleUI 保留旧 Lua 路径以兼容旧 Mod 的 rollrole.lua 覆写。
	/// </summary>
	public class RollRoleService
	{
		public const int QuestionCount = 10;

		private static readonly string[] QuestionTitles = new string[10]
		{
			"在来到这个世界之前，请允许询问您几个问题",
			"你希望你在武侠小说中的出身是",
			"以下你觉得最宝贵的是",
			"以下你觉得最可恶的行为是",
			"你最喜欢的兵刃是",
			"以下女性角色你最喜欢的是",
			"以下男性角色你最喜欢的是",
			"以下你觉得最牛的人是",
			"选择你的游戏难度",
			"请输入你的名字"
		};

		private static readonly string[][] FixedQuestionOptions = new string[10][]
		{
			new string[1] { "继续.." },
			new string[6] { "商人的儿子", "大草原上长大的孩子", "名门世家", "市井流浪的汉子", "疯子", "书香门第" },
			new string[5] { "无尽的财宝", "永恒的爱情", "坚强的意志", "自由", "至高无上的权力" },
			new string[5] { "调戏妇女", "欺软怕硬", "偷奸耍滑", "切JJ练神功", "有美女不泡" },
			new string[4] { "拳", "剑", "刀", "暗器" },
			new string[5] { "黄蓉", "小龙女", "郭襄", "梅超风", "周芷若" },
			new string[5] { "张无忌", "郭靖", "杨过", "令狐冲", "林平之" },
			new string[6] { "乔峰", "韦小宝", "金庸先生", "东方不败", "汉家松鼠", "半瓶神仙醋" },
			null,
			new string[1] { "继续.." }
		};

		private static readonly string[] HeadListData = new string[24]
		{
			"头像.主角", "头像.主角3", "头像.主角4", "头像.魔君", "头像.全冠清", "头像.李白", "头像.林平之瞎", "头像.侠客2",
			"头像.归辛树", "头像.狄云", "头像.独孤求败", "头像.陈近南", "头像.石中玉",
			"头像.商宝震", "头像.尹志平", "头像.流浪汉", "头像.梁发", "头像.卓一航", "头像.烟霞神龙",
			"头像.双手开碑", "头像.流星赶月", "头像.盖七省", "头像.公子1", "头像.主角2"
		};

		private static readonly string[][] BonusRolesData = new string[5][]
		{
			new string[0],
			new string[17]
			{
				"鲁连荣", "冲虚道长", "方证大师", "灭绝师太", "张翠山", "宋远桥", "韦一笑",
				"仪清", "何太冲", "哑仆", "温方达", "温方义", "温方山", "温方施", "温方悟", "安小慧", "阿九"
			},
			new string[10]
			{
				"紫衫龙王", "白眉鹰王", "商剑鸣", "杨逍", "范遥", "霍都", "孙不二", "龙岛主", "木岛主", "善勇"
			},
			new string[7]
			{
				"白自在", "向问天", "丁春秋", "成昆", "段延庆", "丘处机", "欧阳锋"
			},
			new string[9]
			{
				"任我行", "王重阳", "林朝英", "归辛树", "玉真子", "慕容博", "卓一航", "谢逊", "虚竹"
			}
		};

		private static readonly string[] RandomAttributes = new string[10]
		{
			"gengu", "bili", "fuyuan", "shenfa", "dingli", "wuxing", "quanzhang", "jianfa", "daofa", "qimen"
		};

		/// <summary>问答结果，索引 0..9 与原 Lua 调用 C# List&lt;int&gt; 时的下标一致（实际使用 1..8）。</summary>
		public List<int> Results { get; } = new List<int>();

		public string SelectHeadKey { get; set; }

		public List<string> DifficultyOptions { get; private set; } = new List<string>();

		public Role MakeRole { get; private set; }

		public int MakeMoney { get; private set; }

		public List<Item> MakeItems { get; private set; } = new List<Item>();

		/// <summary>可选头像列表（返回副本，避免调用方修改静态数据）。</summary>
		public static string[] HeadList
		{
			get
			{
				return (string[])HeadListData.Clone();
			}
		}

		/// <summary>对应原 ROLLROLE_getBonusRole(index)：0..4 为各周目奖励队友列表，越界返回空数组。</summary>
		public static string[] GetBonusRole(int index)
		{
			if (index < 0 || index >= BonusRolesData.Length)
			{
				return new string[0];
			}
			return (string[])BonusRolesData[index].Clone();
		}

		/// <summary>对应原 ROLLROLE_start 里的难度选项构造（按周目与 AutoSaveOnly 分支）。</summary>
		public static List<string> BuildDifficultyOptions(int round, bool autoSaveOnly)
		{
			List<string> options = new List<string>();
			if (autoSaveOnly && round > 1)
			{
				options.Add("<color='magenta'>无悔(变态+实时存档)</color>");
				return options;
			}
			if (round == 1)
			{
				options.Add("简单（新手推荐，仅一周目可选）");
			}
			options.Add("<color='yellow'>进阶（难度较高）</color>");
			options.Add("<color='red'>炼狱（极度变态狂选这个..请慎重)</color>");
			if (round == 1)
			{
				options.Add("<color='magenta'>无悔(变态+实时存档，仅周目一可选)</color>");
			}
			return options;
		}

		/// <summary>对应原 ROLLROLE_start 的数据部分：清空结果并按周目/AutoSaveOnly 生成难度选项。</summary>
		public void Start(int round, bool autoSaveOnly)
		{
			Results.Clear();
			DifficultyOptions = BuildDifficultyOptions(round, autoSaveOnly);
		}

		/// <summary>按题号取标题与选项；0..7 为固定题，8 为动态难度题，9 为姓名前导题，越界返回 false。</summary>
		public bool TryGetQuestion(int index, out string title, out List<string> options)
		{
			if (index < 0 || index >= QuestionCount)
			{
				title = null;
				options = null;
				return false;
			}
			title = QuestionTitles[index];
			string[] fixedOptions = FixedQuestionOptions[index];
			if (fixedOptions == null)
			{
				options = new List<string>(DifficultyOptions);
			}
			else
			{
				options = new List<string>(fixedOptions);
			}
			return true;
		}

		/// <summary>对应原 ROLLROLE_MakeBeginningCondition 的判定部分（不含随机修正）。</summary>
		public void MakeBeginningCondition()
		{
			List<Item> makeItems = new List<Item>();
			Role makeRole = Role.Generate("主角");
			int makeMoney = 100;

			makeRole.Head = SelectHeadKey;
			makeRole.Name = RuntimeData.Instance.maleName;
			makeItems.Clear();
			makeItems.Add(Item.GetItem("小还丹"));
			makeItems.Add(Item.GetItem("小还丹"));
			makeItems.Add(Item.GetItem("小还丹"));

			// 你希望你在武侠小说中的出身是
			switch (GetAnswer(1))
			{
			case 0: // 商人的儿子
				makeMoney += 5000;
				CommonSettings.adjustAttr(makeRole, "bili", -5);
				makeItems.Add(Item.GetItem("黑玉断续膏"));
				makeItems.Add(Item.GetItem("九转熊蛇丸"));
				makeItems.Add(Item.GetItem("金丝道袍"));
				makeItems.Add(Item.GetItem("金头箍"));
				makeRole.Animation = "zydx";
				break;
			case 1: // 大草原上长大的孩子
				CommonSettings.adjustAttr(makeRole, "shenfa", 15);
				CommonSettings.adjustAttr(makeRole, "dingli", -2);
				CommonSettings.adjustAttr(makeRole, "quanzhang", 15);
				makeRole.TalentValue = makeRole.TalentValue + "#猎人";
				makeRole.Animation = "caoyuan";
				break;
			case 2: // 名门世家
				CommonSettings.adjustAttr(makeRole, "fuyuan", 3);
				CommonSettings.adjustAttr(makeRole, "bili", -3);
				CommonSettings.adjustAttr(makeRole, "dingli", 2);
				CommonSettings.adjustAttr(makeRole, "wuxing", 20);
				CommonSettings.adjustAttr(makeRole, "jianfa", 2);
				CommonSettings.adjustAttr(makeRole, "gengu", 2);
				makeItems.Add(Item.GetItem("银手镯"));
				makeMoney += 100;
				makeRole.Animation = "huodu";
				break;
			case 3: // 市井流浪的汉子
				CommonSettings.adjustAttr(makeRole, "fuyuan", -5);
				CommonSettings.adjustAttr(makeRole, "bili", 12);
				CommonSettings.adjustAttr(makeRole, "daofa", 15);
				CommonSettings.adjustAttr(makeRole, "qimen", 12);
				makeItems.Add(Item.GetItem("草帽"));
				makeRole.Animation = "shijing";
				makeMoney = 0;
				break;
			case 4: // 疯子
				CommonSettings.adjustAttr(makeRole, "wuxing", 35);
				CommonSettings.adjustAttr(makeRole, "dingli", 10);
				CommonSettings.adjustAttr(makeRole, "gengu", 10);
				makeRole.TalentValue = makeRole.TalentValue + "#神经病";
				makeRole.Animation = "fengzi";
				break;
			case 5: // 书香门第
				CommonSettings.adjustAttr(makeRole, "wuxing", 20);
				CommonSettings.adjustAttr(makeRole, "bili", 1);
				CommonSettings.adjustAttr(makeRole, "shenfa", -10);
				CommonSettings.adjustAttr(makeRole, "gengu", -5);
				makeRole.Animation = "xiake";
				break;
			}

			// 以下你觉得最宝贵的是
			switch (GetAnswer(2))
			{
			case 0: // 无尽的财宝
				makeMoney += 1000;
				break;
			case 1: // 永恒的爱情
				CommonSettings.adjustAttr(makeRole, "fuyuan", 15);
				break;
			case 2: // 坚强的意志
				CommonSettings.adjustAttr(makeRole, "dingli", 15);
				break;
			case 3: // 自由
				CommonSettings.adjustAttr(makeRole, "shenfa", 15);
				break;
			case 4: // 至高无上的权力
				makeRole.TalentValue = makeRole.TalentValue + "#自我主义";
				break;
			}

			// 以下你觉得最可恶的行为是
			switch (GetAnswer(3))
			{
			case 0: // 调戏妇女
				CommonSettings.adjustAttr(makeRole, "dingli", 9);
				break;
			case 1: // 欺软怕硬
				CommonSettings.adjustAttr(makeRole, "gengu", 6);
				CommonSettings.adjustAttr(makeRole, "bili", 6);
				break;
			case 2: // 偷奸耍滑
				CommonSettings.adjustAttr(makeRole, "wuxing", 10);
				break;
			case 3: // 切JJ练神功
				CommonSettings.adjustAttr(makeRole, "gengu", 10);
				break;
			case 4: // 有美女不泡
				makeRole.TalentValue = makeRole.TalentValue + "#好色";
				break;
			}

			// 你最喜欢的兵刃是
			switch (GetAnswer(4))
			{
			case 0: // 拳
				CommonSettings.adjustAttr(makeRole, "quanzhang", 10);
				break;
			case 1: // 剑
				CommonSettings.adjustAttr(makeRole, "jianfa", 10);
				break;
			case 2: // 刀
				CommonSettings.adjustAttr(makeRole, "daofa", 20);
				break;
			case 3: // 暗器
				CommonSettings.adjustAttr(makeRole, "qimen", 20);
				break;
			}

			// 以下女性角色你最喜欢的是
			switch (GetAnswer(5))
			{
			case 0: // 黄蓉
				CommonSettings.adjustAttr(makeRole, "wuxing", 5);
				break;
			case 1: // 小龙女
				CommonSettings.adjustAttr(makeRole, "dingli", 5);
				break;
			case 2: // 郭襄
				CommonSettings.adjustAttr(makeRole, "fuyuan", 5);
				CommonSettings.adjustAttr(makeRole, "gengu", 5);
				break;
			case 3: // 梅超风
				CommonSettings.adjustAttr(makeRole, "quanzhang", 6);
				CommonSettings.adjustAttr(makeRole, "bili", 6);
				break;
			case 4: // 周芷若
				CommonSettings.adjustAttr(makeRole, "dingli", 10);
				break;
			}

			// 以下男性角色你最喜欢的是
			switch (GetAnswer(6))
			{
			case 0: // 张无忌
				CommonSettings.adjustAttr(makeRole, "wuxing", 5);
				CommonSettings.adjustAttr(makeRole, "gengu", 10);
				break;
			case 1: // 郭靖
				CommonSettings.adjustAttr(makeRole, "wuxing", -10);
				CommonSettings.adjustAttr(makeRole, "fuyuan", 15);
				CommonSettings.adjustAttr(makeRole, "bili", 5);
				break;
			case 2: // 杨过
				CommonSettings.adjustAttr(makeRole, "wuxing", 5);
				CommonSettings.adjustAttr(makeRole, "dingli", 5);
				break;
			case 3: // 令狐冲
				CommonSettings.adjustAttr(makeRole, "wuxing", 10);
				break;
			case 4: // 林平之
				CommonSettings.adjustAttr(makeRole, "jianfa", 10);
				CommonSettings.adjustAttr(makeRole, "dingli", 10);
				break;
			}

			// 以下你觉得最牛的人是
			switch (GetAnswer(7))
			{
			case 0: // 乔峰
				CommonSettings.adjustAttr(makeRole, "bili", 10);
				CommonSettings.adjustAttr(makeRole, "quanzhang", 9);
				break;
			case 1: // 韦小宝
				CommonSettings.adjustAttr(makeRole, "fuyuan", 30);
				break;
			case 2: // 金庸先生
				CommonSettings.adjustAttr(makeRole, "wuxing", 13);
				CommonSettings.adjustAttr(makeRole, "jianfa", 5);
				CommonSettings.adjustAttr(makeRole, "daofa", 5);
				CommonSettings.adjustAttr(makeRole, "quanzhang", 5);
				CommonSettings.adjustAttr(makeRole, "qimen", 5);
				break;
			case 3: // 东方不败
				CommonSettings.adjustAttr(makeRole, "gengu", 20);
				break;
			case 4: // 汉家松鼠
				makeRole.InternalSkills[0].SetLevel(20);
				CommonSettings.adjustAttr(makeRole, "gengu", 10);
				makeItems.Add(Item.GetItem("松果"));
				makeItems.Add(Item.GetItem("松果"));
				makeItems.Add(Item.GetItem("松果"));
				break;
			case 5: // 半瓶神仙醋
				makeItems.Add(Item.GetItem("天王保命丹"));
				makeItems.Add(Item.GetItem("天王保命丹"));
				makeItems.Add(Item.GetItem("天王保命丹"));
				makeItems.Add(Item.GetItem("天王保命丹"));
				makeItems.Add(Item.GetItem("天王保命丹"));
				makeItems.Add(Item.GetItem("天王保命丹"));
				break;
			}

			// 选择你的游戏难度：按 ROLLROLE_start 生成的选项数分支
			int optionCount = DifficultyOptions.Count;
			int difficultyChoice = GetAnswer(8);
			if (optionCount == 4)
			{
				switch (difficultyChoice)
				{
				case 0:
					RuntimeData.Instance.GameMode = "normal";
					RuntimeData.Instance.FriendlyFire = false;
					RuntimeData.Instance.AutoSaveOnly = false;
					break;
				case 1:
					RuntimeData.Instance.GameMode = "hard";
					RuntimeData.Instance.FriendlyFire = true;
					RuntimeData.Instance.AutoSaveOnly = false;
					break;
				case 2:
					RuntimeData.Instance.GameMode = "crazy";
					RuntimeData.Instance.FriendlyFire = true;
					RuntimeData.Instance.AutoSaveOnly = false;
					break;
				case 3:
					RuntimeData.Instance.GameMode = "crazy";
					RuntimeData.Instance.FriendlyFire = true;
					RuntimeData.Instance.AutoSaveOnly = true;
					break;
				}
			}
			else if (optionCount == 1)
			{
				RuntimeData.Instance.GameMode = "crazy";
				RuntimeData.Instance.FriendlyFire = true;
				RuntimeData.Instance.AutoSaveOnly = true;
			}
			else if (optionCount == 2)
			{
				switch (difficultyChoice)
				{
				case 0:
					RuntimeData.Instance.GameMode = "hard";
					RuntimeData.Instance.FriendlyFire = true;
					RuntimeData.Instance.AutoSaveOnly = false;
					break;
				case 1:
					RuntimeData.Instance.GameMode = "crazy";
					RuntimeData.Instance.FriendlyFire = true;
					RuntimeData.Instance.AutoSaveOnly = false;
					break;
				}
			}

			MakeRole = makeRole;
			MakeMoney = makeMoney;
			MakeItems = makeItems;

			// 生成周目和霹雳堂试炼的奖励
			MakeZhoumuAndShilianBonus(makeItems);
		}

		private int GetAnswer(int index)
		{
			return index >= 0 && index < Results.Count ? Results[index] : -1;
		}

		/// <summary>对应原 ROLLROLE_MakeRandomCondition：3 次 +10 与 10 次 +1 随机加到十项属性。</summary>
		public void MakeRandomCondition()
		{
			MakeRandomCondition(MakeRole);
		}

		public static void MakeRandomCondition(Role makeRole)
		{
			if (makeRole == null)
			{
				return;
			}
			for (int i = 0; i < 3; i++)
			{
				int rnd = Tools.GetRandomInt(0, RandomAttributes.Length - 1);
				CommonSettings.adjustAttr(makeRole, RandomAttributes[rnd], 10);
			}
			for (int j = 0; j < 10; j++)
			{
				int rnd2 = Tools.GetRandomInt(0, RandomAttributes.Length - 1);
				CommonSettings.adjustAttr(makeRole, RandomAttributes[rnd2], 1);
			}
		}

		/// <summary>原 RollRoleUI.MakeZhoumuAndShilianBonus，随 rollrole 逻辑一并移入服务。</summary>
		public static void MakeZhoumuAndShilianBonus(List<Item> makeItems)
		{
			List<string> list = new List<string>();
			List<string> list2 = new List<string>();
			list.Clear();
			list2.Clear();
			switch (RuntimeData.Instance.Round)
			{
			case 1:
				if (RuntimeData.Instance.GameMode == "normal")
				{
					makeItems.Add(Item.GetItem("新手礼包-大蟠桃"));
					makeItems.Add(Item.GetItem("新手礼包-大蟠桃"));
					makeItems.Add(Item.GetItem("新手礼包-大蟠桃"));
					makeItems.Add(Item.GetItem("新手礼包-大蟠桃"));
					makeItems.Add(Item.GetItem("新手礼包-大蟠桃"));
				}
				break;
			case 2:
				list.Add("佛光普照");
				list.Add("百变千幻云雾十三式秘籍");
				list.Add("反两仪刀法");
				list.Add("伏魔杖法");
				list2.Add("灭仙爪");
				list2.Add("倚天剑");
				list2.Add("屠龙刀");
				list2.Add("打狗棒");
				makeItems.Add(Item.GetItem(list[Tools.GetRandomInt(0, list.Count) % list.Count]));
				makeItems.Add(Item.GetItem(list2[Tools.GetRandomInt(0, list2.Count) % list2.Count]));
				break;
			case 3:
				list.Add("隔空取物");
				list.Add("妙手仁心");
				list.Add("飞向天际");
				list.Add("血刀");
				list2.Add("仙丽雅的项链");
				list2.Add("李延宗的项链");
				list2.Add("王语嫣的武学概要");
				list2.Add("神木王鼎");
				makeItems.Add(Item.GetItem(list[Tools.GetRandomInt(0, list.Count) % list.Count]));
				makeItems.Add(Item.GetItem(list2[Tools.GetRandomInt(0, list2.Count) % list2.Count]));
				break;
			default:
				list.Add("碎裂的怒吼");
				list.Add("沾衣十八跌");
				list.Add("灵心慧质");
				list.Add("不老长春功法");
				list2.Add("仙丽雅的项链");
				list2.Add("李延宗的项链");
				list2.Add("王语嫣的武学概要");
				list2.Add("神木王鼎");
				makeItems.Add(Item.GetItem(list[Tools.GetRandomInt(0, list.Count) % list.Count]));
				makeItems.Add(Item.GetItem(list2[Tools.GetRandomInt(0, list2.Count) % list2.Count]));
				break;
			}
			string[] array = RuntimeData.Instance.TrialRoles.Split('#');
			int num = array.Length;
			if (num >= 3)
			{
				if (num >= 3 && num < 6)
				{
					makeItems.Add(Item.GetItem("王母蟠桃"));
					makeItems.Add(Item.GetItem("道家仙丹"));
				}
				else if (num >= 6 && num < 9)
				{
					makeItems.Add(Item.GetItem("灵心慧质"));
					makeItems.Add(Item.GetItem("妙手仁心"));
				}
				else if (num >= 9 && num < 12)
				{
					makeItems.Add(Item.GetItem("素心神剑心得"));
					makeItems.Add(Item.GetItem("太极心得手抄本"));
					makeItems.Add(Item.GetItem("乾坤大挪移心法"));
				}
				else if (num >= 12 && num < 15)
				{
					makeItems.Add(Item.GetItem("沾衣十八跌"));
					makeItems.Add(Item.GetItem("易筋经"));
					makeItems.Add(Item.GetItem("厚黑学"));
				}
				else if (num >= 15 && num < 20)
				{
					makeItems.Add(Item.GetItem("武穆遗书"));
					makeItems.Add(Item.GetItem("笑傲江湖曲"));
				}
				else if (num >= 20)
				{
					makeItems.Add(Item.GetItem("真葵花宝典"));
				}
			}
		}
	}
}
