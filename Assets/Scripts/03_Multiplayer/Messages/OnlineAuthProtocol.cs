namespace SocketSave
{
    /// <summary>
    /// Wire-level authentication protocol versions shared by client and server.
    /// Version 0 is legacy fresh-join only; version 1 adds token-based reconnect.
    /// </summary>
    public static class OnlineAuthProtocol
    {
        public const int LegacyVersion = 0;
        public const int CurrentVersion = 1;
    }
}
