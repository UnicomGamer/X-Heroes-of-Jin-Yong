using System.Collections.Generic;
using System.Xml.Serialization;
using Game.Combat;

namespace Game.Quest
{
	[XmlType("finish")]
	public class TaskFinish
	{
		[XmlElement("condition")]
		public List<Condition> Conditions;
	}
}
