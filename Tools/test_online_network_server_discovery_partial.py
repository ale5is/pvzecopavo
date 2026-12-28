#!/usr/bin/env python3
"""Protect the OnlineNetworkServer UDP discovery compatibility partial."""

import hashlib
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]
SERVER_DIR = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode"


def method_source(source: str, signature: str) -> str:
    start = source.index(signature)
    start = source.rfind("\n", 0, start) + 1
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                end = index + 1
                if end < len(source) and source[end] == "\r":
                    end += 1
                if end < len(source) and source[end] == "\n":
                    end += 1
                return source[start:end]
    raise AssertionError(f"Unclosed method body: {signature}")


class OnlineNetworkServerDiscoveryPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.server = (SERVER_DIR / "OnlineNetworkServer.cs").read_text(encoding="utf-8")
        cls.partial = (SERVER_DIR / "OnlineNetworkServer.Discovery.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/OnlineNetworkServerDiscoveryPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_discovery_methods_remain_on_the_original_partial_network_behaviour(self):
        self.assertIn("public partial class OnlineNetworkServer : NetworkBehaviour, ISkyManagerNetworkCommands", self.server)
        self.assertIn("public partial class OnlineNetworkServer : NetworkBehaviour, ISkyManagerNetworkCommands", self.partial)
        for signature in ("private void StartDiscovery()", "private void DiscoveryLoop()", "private static string EscapeJson(", "private void StopDiscovery()"):
            with self.subTest(signature=signature):
                self.assertIn(signature, self.partial)
                self.assertNotIn(signature, self.server)

    def test_discovery_state_and_entry_points_stay_on_the_server_component(self):
        for field in (
            "private UdpClient discoverySocket;",
            "private Thread discoveryThread;",
            "private volatile bool discoveryRunning;",
            "private int discoveryGamePort = 7777;",
            'private string discoveryHostName = "Host";',
            'private string discoveryVersion = "";',
            "private bool discoveryPasswordRequired;",
        ):
            with self.subTest(field=field):
                self.assertIn(field, self.server)
        self.assertIn("if (enableDiscovery)", self.server)
        self.assertIn("StartDiscovery();", self.server)
        self.assertIn("StopDiscovery();", self.server)

    def test_discovery_method_bodies_match_the_frozen_protocol_implementation(self):
        expected = {
            "private void StartDiscovery()": "05539e2510b4d37880b7da67cc48d9e15c49d682d23fbea4775bd51ab54deda9",
            "private void DiscoveryLoop()": "35f52451fc96d744aacbe4442bf2f9a5dda34cab865b9b78e90ed5231587c8ef",
            "private static string EscapeJson(": "43189cb458daf70ce671d8ab70acc8f2b4186af9f6034fc3d05350e472285b00",
            "private void StopDiscovery()": "03c14271e5749fb58bbb55195171e8438c5b265e2404ebb03080d6aee5dc3b7c",
        }
        for signature, digest in expected.items():
            with self.subTest(signature=signature):
                body = method_source(self.partial, signature)
                self.assertEqual(digest, hashlib.sha256(body.encode()).hexdigest())

    def test_editor_migration_validates_compiled_signatures_and_is_registered(self):
        for method in ("StartDiscovery", "DiscoveryLoop", "EscapeJson", "StopDiscovery"):
            self.assertIn(f'typeof(OnlineNetworkServer).GetMethod("{method}"', self.migration)
        self.assertIn("OnlineNetworkServerDiscoveryPartialMigration.ValidateCurrentProject();", self.runner)


if __name__ == "__main__":
    unittest.main()
