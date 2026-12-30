using System;

namespace SocketSave
{
	[Serializable]
	public class PlayerInfo
	{
		public string VersionCode;

		public string Name;

		public bool CmdEnable;

		public bool Heartbeat;

		public int ReCntCode;

		public string Password;

		// 0 = legacy fresh-join only; 1 = current token-based reconnect.
		// New servers reject unknown future versions and never use ReCntCode
		// as reconnect authentication.
		public int AuthProtocolVersion;

		public string ReconnectToken;
	}
}
