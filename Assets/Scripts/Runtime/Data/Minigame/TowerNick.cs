using System.Xml.Serialization;

namespace Game.Minigame
{
	[XmlType("nick")]
	public class TowerNick
	{
		[XmlAttribute("name")]
		public string Name;
	}
}
