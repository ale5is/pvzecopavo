"""Protect the pure client wire-category resolver and dispatch compatibility."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
ROUTER = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/ClientMessageRouter.cs"
DISPATCH = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.MessageDispatch.cs"
VALIDATOR = ROOT / "Assets/Editor/ClientMessageRouterMigration.cs"


class ClientMessageRouterTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.router = ROUTER.read_text(encoding="utf-8")
        cls.dispatch = DISPATCH.read_text(encoding="utf-8")
        cls.validator = VALIDATOR.read_text(encoding="utf-8")

    def test_router_is_pure_and_typed(self):
        self.assertIn("public enum ClientMessageRoute : byte", self.router)
        self.assertIn("public static class ClientMessageRouter", self.router)
        self.assertNotIn("UnityEngine", self.router)
        self.assertNotIn("MonoBehaviour", self.router)
        self.assertIn("public static bool TryResolve(byte messageType, out ClientMessageRoute route)", self.router)

    def test_all_five_wire_categories_keep_their_numeric_values(self):
        for name, value in (("Connection", 0), ("Gameplay", 1), ("Spawn", 2), ("World", 3), ("Command", 4)):
            self.assertIn(f"{name} = {value}", self.router)
            self.assertIn(f"case {value}:", self.router)
            self.assertIn(f"route = ClientMessageRoute.{name};", self.router)

    def test_unknown_categories_fail_closed_and_reset_out_route(self):
        self.assertIn("default:", self.router)
        self.assertIn("route = default(ClientMessageRoute);", self.router)
        self.assertIn("return false;", self.router)
        self.assertIn("for (int value = 0; value <= byte.MaxValue; value++)", self.validator)

    def test_client_dispatch_keeps_all_existing_handlers_and_exception_boundary(self):
        self.assertIn("ClientMessageRouter.TryResolve(type1, out ClientMessageRoute route)", self.dispatch)
        for route, handler in (("Connection", "ProcessConnection"), ("Gameplay", "ProcessGame"), ("Spawn", "ProcessSpawn"), ("World", "ProcessWorld"), ("Command", "ProcessCommand")):
            self.assertIn(f"case ClientMessageRoute.{route}:", self.dispatch)
            self.assertIn(f"{handler}(type2, content)", self.dispatch)
        self.assertIn("catch (Exception exception)", self.dispatch)
        self.assertIn("Rejected malformed server message", self.dispatch)

    def test_editor_validator_is_registered(self):
        runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        self.assertIn("ClientMessageRouterMigration.ValidateCurrentProject()", runner)


if __name__ == "__main__":
    unittest.main()
