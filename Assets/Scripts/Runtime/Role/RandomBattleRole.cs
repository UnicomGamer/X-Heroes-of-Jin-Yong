using System.Collections.Generic;
using System.Xml.Serialization;
using Game.Combat;

namespace Game.Roles
{
	[XmlType("random")]
	public class RandomBattleRole
	{
		[XmlElement("role")]
		public List<BattleRole> randomRoles = new List<BattleRole>();
	}
}
