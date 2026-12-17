using System.Collections.Generic;

namespace SocketSave
{
	[System.Serializable]
	public class ReConnectInfo
	{
		public bool isWait;

		public List<string> names = new List<string>();
	}
}
