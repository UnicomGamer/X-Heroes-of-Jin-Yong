using System.Xml.Serialization;
using Game.Quest;
using Game.Data;

namespace Game.Combat
{
	[XmlType("condition")]
	public class Condition
	{
		[XmlAttribute]
		public string type;

		[XmlAttribute]
		public string value;

		[XmlAttribute]
		public int number = -1;

		[XmlIgnore]
		public bool IsTrue
		{
			get
			{
				return DataHooks.JudgeCondition(this);
			}
		}
	}
}
