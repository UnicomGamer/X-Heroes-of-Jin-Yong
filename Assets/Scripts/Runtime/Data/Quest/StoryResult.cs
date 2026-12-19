using System.Collections.Generic;
using System.Xml.Serialization;
using Game.Combat;

namespace Game.Quest
{
	[XmlType("result")]
	public class StoryResult
	{
		[XmlAttribute]
		public string ret;

		[XmlAttribute]
		public string type;

		[XmlAttribute]
		public string value;

		[XmlElement("condition")]
		public List<Condition> Conditions;
	}
}
