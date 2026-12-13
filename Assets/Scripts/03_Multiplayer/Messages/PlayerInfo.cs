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

		// Versioned reconnect authentication. ReCntCode remains only for
		// interoperability with older servers; new servers require this token.
		public int AuthProtocolVersion;

		public string ReconnectToken;
	}
}
