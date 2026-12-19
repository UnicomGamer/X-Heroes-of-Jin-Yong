using System.Xml.Serialization;

namespace Game.Core
{
	[XmlType("skillmaxlevel")]
	public class GlobalSkillMaxLevel
	{
		[XmlAttribute("k")]
		public string key;

		[XmlAttribute("v")]
		public int value;
	}
}
