using System.Xml.Serialization;
using Game.Core;

namespace Game.Save
{
	[XmlType("globalsave")]
	public class GlobalSave : BasePojo
	{
		[XmlElement("n")]
		public string[] Nicks;

		[XmlElement("kv")]
		public GameSaveKeyValues[] KeyValues;

		[XmlElement("s")]
		public GlobalSkillMaxLevel[] SkillMaxLevels;

		[XmlIgnore]
		public override string PK
		{
			get
			{
				return "globalsave";
			}
		}
	}
}
