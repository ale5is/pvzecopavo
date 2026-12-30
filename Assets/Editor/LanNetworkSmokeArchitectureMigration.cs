using System;
using System.IO;

namespace Pavo.EditorAudit
{
    /// <summary>Static contract audit for the two-process LAN/UDP smoke harness.</summary>
    public static class LanNetworkSmokeArchitectureMigration
    {
        public static void ValidateCurrentProject()
        {
            string client = Read("Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.cs") +
                Read("Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.Transport.cs");
            string server = Read("Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs");
            string runner = Read("Assets/Scripts/03_Multiplayer/OnlineNetcode/LanNetworkSmokeRunner.cs");
            string options = Read("Assets/Scripts/03_Multiplayer/OnlineNetcode/LanNetworkSmokeOptions.cs");
            string session = Read("Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerSessionService.cs");

            Require(client, "RelayConnectionType = \"udp\"", "Relay client must use the original UDP endpoint");
            Require(server, "RelayConnectionType = \"udp\"", "Relay host must use the original UDP endpoint");
            Require(client, "transport.SetConnectionData(", "LAN client must configure direct UDP connection data");
            Require(server, "transport.SetConnectionData(", "LAN host must configure direct UDP connection data");
            Reject(client, "LanTransportSecurity", "LAN client must not require certificate provisioning");
            Reject(server, "LanTransportSecurity", "LAN host must not require certificate provisioning");
            Reject(client, "ValidateEncryptedTransport", "LAN/Relay client must not gate startup on encryption");
            Reject(server, "ValidateEncryptedTransport", "LAN/Relay host must not gate startup on encryption");
            Require(server, "SetClientSynchronizationMode(LoadSceneMode.Additive)", "host must preserve additive scene synchronization");
            Require(server, "ConfigureClientSceneSynchronization(manager)", "LAN and Relay host paths must preserve scene synchronization");
            Require(server, "if (enableDiscovery)", "smoke harness may disable discovery without changing normal sessions");
            Require(runner, "ConnectionEstablished", "smoke must verify application handshake, not StartClient acceptance");
            Require(runner, "SCENE_SYNC_REUSE_PASS", "smoke must verify additive scene reuse");
            Require(options, "--isolation-dir", "smoke must isolate temporary session data");
            Require(session, "StartLocalHostAsync(", "session service must retain LAN host entry point");
            Require(session, "TryJoinLocal(", "session service must retain LAN join entry point");
        }

        private static string Read(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException("LAN UDP smoke audit source is missing.", path);
            return File.ReadAllText(path);
        }

        private static void Require(string source, string token, string contract)
        {
            if (!source.Contains(token))
                throw new InvalidOperationException("LAN UDP smoke contract missing: " + contract + " (" + token + ").");
        }

        private static void Reject(string source, string token, string contract)
        {
            if (source.Contains(token))
                throw new InvalidOperationException("LAN UDP smoke contract violated: " + contract + " (" + token + ").");
        }
    }
}