using System.Collections.Generic;
using UnityEngine;

namespace SocketSave
{
	[System.Serializable]
	public class PortalSpawn
	{
		public int OnlineId;

		public int type;

		public List<Vector2> Pos = new List<Vector2>();
	}
}
