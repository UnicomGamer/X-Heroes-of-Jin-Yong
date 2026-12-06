using System.Xml.Serialization;

namespace Game.Assets
{
	[XmlType("user_defined_animations")]
	public class UserDefinedAnimationsData
	{
		[XmlElement("animation")]
		public UserDefinedAnimtionData[] animations;
	}
}
