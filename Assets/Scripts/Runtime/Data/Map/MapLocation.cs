using System.Xml.Serialization;
using Game.Core;
using Game.Data;
using Game.Quest;

namespace Game.Maps
{
	[XmlType("location")]
	public class MapLocation : MapRole
	{
		[XmlAttribute]
		public int x;

		[XmlAttribute]
		public int y;

		[XmlIgnore]
		public int X
		{
			get
			{
				return x * 1140 * 2 / 800 + 18;
			}
		}

		[XmlIgnore]
		public int Y
		{
			get
			{
				return -y * 640 * 2 / 600 - 8;
			}
		}

		public string getName()
		{
			if (name.Equals("女主"))
			{
				return DataHooks.FemaleName;
			}
			return name;
		}

		public string GetImageKey()
		{
			foreach (MapEvent @event in Events)
			{
				if (!string.IsNullOrEmpty(@event.image) && @event.type == "map")
				{
					return @event.image;
				}
			}
			return string.Empty;
		}
	}
}
