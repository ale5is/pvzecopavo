using UnityEngine;

namespace SocketSave
{
	[System.Serializable]
	public class CardSpawn
	{
		public int OnlineId;

		public SpawnCardType spawnType;

		public CardType cardType;

		public Vector2 SpaPos;

		public Vector2 TwoFloat;
	}
}
