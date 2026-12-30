using System;
using System.Collections.Generic;

namespace SocketSave
{
	[Serializable]
	public class OnlinePlayerInfo
	{
		public PlayerInfo HostPlayer;

		public List<PlayerInfo> players = new List<PlayerInfo>();

		// Present only in the private reconnect response (message 0/2).
		// Public player-list broadcasts must leave this empty.
		public string ReconnectToken;
	}
}
