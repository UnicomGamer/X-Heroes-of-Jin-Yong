using System.Xml.Serialization;

namespace Game.Save
{
	[XmlType("keyvalue")]
	public class GlobalKeyValues
	{
		[XmlAttribute("k")]
		public string key;

		[XmlAttribute("v")]
		public string value;
	}
}
