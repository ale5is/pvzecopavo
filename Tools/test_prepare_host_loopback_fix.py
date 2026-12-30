#!/usr/bin/env python3
"""Source-contract tests for the authoritative local-host network loopback fix."""
import importlib.util
import unittest
from pathlib import Path
from online_network_server_source import read_online_network_server_source
from online_network_client_source import read_online_network_client_source

MODULE_PATH = Path(__file__).with_name("prepare_host_loopback_fix.py")
SPEC = importlib.util.spec_from_file_location("host_loopback_fix", MODULE_PATH)
TOOL = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(TOOL)


SERVER = """public void ReceiveClientMessage(ulong clientId, byte type1, byte type2, string content)
{
    if (clientId != NetworkManager.ServerClientId &&
        !manager.ConnectedClients.ContainsKey(clientId))
        return;
    HandleClientMessage(clientId, type1, type2, content ?? "");
}
private void InitializeHostPlayer()
{
    hostPlayer = new PlayerInfo { Name = "Host" };
}
private void HandleClientMessage(ulong clientId, byte type1, byte type2, string content)
{
    if (!clientPlayers.TryGetValue(
            clientId,
            out var player))
    {
        return;
    }
    if (type1 == 1 && !ConsumeMessageRate(gameMessageRates, clientId, 90, 1f))
        return;
    ProcessGameMessage(type2, content, player, clientId);
}
private void SendMessageToClient(ulong clientId, byte type1, byte type2, string content = "")
{
    if (!IsServer)
        return;

    var manager =
        NetworkManager.Singleton;

    if (manager?.ConnectedClientsIds.Contains(clientId) != true)
        return;

    SendNamedMessageToClient(clientId, type1, type2, content);
}"""


CLIENT = """private void SendMsg(string content, byte type1, byte type2)
{
    var manager = NetworkManager.Singleton;
    if (manager.IsServer)
    {
        OnlineNetworkServer.Instance?.ReceiveClientMessage(
            NetworkManager.ServerClientId,
            type1,
            type2,
            content);
        return;
    }
}
public void ReceiveMessage(
        byte type1,
        byte type2,
        string content)
{
    ProcessMessage(type1, type2, content ?? "");
}"""


class HostLoopbackFixTests(unittest.TestCase):
    def test_routes_local_host_identity_without_polluting_remote_dictionary(self):
        result = TOOL.transform(SERVER)
        handle = TOOL.method_body(result, "private void HandleClientMessage(")
        self.assertIn("player = hostPlayer;", handle)
        self.assertIn("clientId == NetworkManager.ServerClientId", handle)
        self.assertIn("clientPlayers.TryGetValue(", handle)
        self.assertIn("ConsumeMessageRate(", handle)
        self.assertIn("ProcessGameMessage(", handle)

    def test_routes_server_replies_directly_to_local_client_receiver(self):
        result = TOOL.transform(SERVER)
        send = TOOL.method_body(result, "private void SendMessageToClient(")
        local = send.index("OnlineNetworkClient.Instance?.ReceiveMessage(")
        remote = send.index("manager?.ConnectedClientsIds.Contains(")
        self.assertLess(local, remote)
        self.assertIn("content ?? \"\"", send)
        self.assertIn("SendNamedMessageToClient(", send)

    def test_rejects_ambiguous_or_changed_server_source(self):
        with self.assertRaises(ValueError):
            TOOL.transform(SERVER.replace("out var player", "out var remotePlayer", 1))
        with self.assertRaises(ValueError):
            TOOL.transform(SERVER + SERVER)

    def test_preparation_tool_reads_combined_server_partials(self):
        source = MODULE_PATH.read_text(encoding="utf-8")
        self.assertIn("read_online_network_server_source(ROOT)", source)
        self.assertNotIn("SERVER.read_text(encoding=\"utf-8\")", source)
        self.assertIn("refusing to emit a misleading single-file patch", source)

    def test_real_repository_host_and_remote_contract(self):
        root = MODULE_PATH.resolve().parents[1]
        server = read_online_network_server_source(root)
        client = read_online_network_client_source(root)
        TOOL.validate_contract(server, client)
        fixed = TOOL.transform(server)
        TOOL.validate_contract(fixed, client)
        self.assertEqual(fixed, server)


if __name__ == "__main__":
    unittest.main()
