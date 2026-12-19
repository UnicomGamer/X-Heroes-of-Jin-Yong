using System;
using System.Collections.Generic;
using System.Xml.Serialization;
using Game.Combat;
using Game.Core;
using Game.Assets;

namespace Game.Quest
{
	[XmlType("trigger")]
	public class GlobalTrigger : BasePojo
	{
		private string _pk;

		[XmlAttribute]
		public string story;

		[XmlElement("condition")]
		public List<Condition> Conditions;

		public override string PK
		{
			get
			{
				return _pk;
			}
		}

		public GlobalTrigger()
		{
			_pk = Guid.NewGuid().ToString();
		}

	}
}
