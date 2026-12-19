using System.Xml.Serialization;

namespace Game.Quest
{
	[XmlType("location")]
	public class TaskLocation
	{
		[XmlAttribute("name")]
		public string name;
	}
}
