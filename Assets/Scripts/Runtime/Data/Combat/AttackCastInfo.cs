using UnityEngine;

namespace Game.Combat
{
	public class AttackCastInfo
	{
		public string info;

		public float property;

		public Color color;

		public AttackCastInfoType type;

		public IBattleSprite sprite;

		public AttackCastInfo(IBattleSprite sprite, string info, float property, Color color, AttackCastInfoType type = AttackCastInfoType.ATTACK_TEXT)
		{
			this.sprite = sprite;
			this.info = info;
			this.property = property;
			this.color = color;
			this.type = type;
		}
	}
}
