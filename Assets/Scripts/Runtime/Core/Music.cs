using System.Xml.Serialization;

namespace Game.Core
{
	[XmlType("music")]
	public class Music
	{
		[XmlAttribute("name")]
		public string Name;
	}
}
