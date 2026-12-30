"""Guards PlantCard's drop-card synchronization and network preview partial."""
import hashlib
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "Assets/Scripts/05_UI"
SIGNATURES = (
    "public void OnlineSyn(SynItem syn)",
    "private void UpdateOnlinePreview(Vector2 pos, PlantType type)",
    "private void UpdateOnlinePreview(Vector2 pos, ZombieType type)",
    "public void DestroyCardSlot()",
)
BODY_HASHES = (
    "fc832e4b4f7b7bc9e8ba73d8043523bf388dea7d4fa112e54c217b3a513cbd12",
    "80433efcb7c62d8202c289d158362af3e7fc86bff2b4a4702456704cbda46b95",
    "3af7195a529b27fafe060fcea830de19975a6c2506e126792eac9ae31e3dfe06",
    "7fabf67e233c1ba270f39a1e8f24db3af330dc34fcfa08a5825890a64a442ff5",
)


def method_body(source, signature):
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                return "".join(source[opening:index + 1].split())
    raise AssertionError(f"Unclosed method: {signature}")


class PlantCardNetworkPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (UI / "PlantCard.cs").read_text(encoding="utf-8")
        cls.partial = (UI / "PlantCard.Network.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/PlantCardNetworkPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_network_methods_keep_their_original_bodies(self):
        self.assertIn("public partial class PlantCard : MonoBehaviour", self.main)
        self.assertIn("public partial class PlantCard", self.partial)
        for signature, expected_hash in zip(SIGNATURES, BODY_HASHES):
            self.assertNotIn(signature, self.main)
            self.assertIn(signature, self.partial)
            self.assertEqual(expected_hash, hashlib.sha256(method_body(self.partial, signature).encode()).hexdigest())

    def test_drop_lifecycle_interface_and_protocol_calls_are_preserved(self):
        self.assertIn("PlantCardNetworkPartialMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("typeof(PlantCard).GetInterfaceMap(typeof(IDropCardLifecycleItem))", self.migration)
        for marker in (
            "syn.SynCode[0] == 2", "syn.SynCode[0] != 1", "ApplyPlacePreview(",
            "PlacePreview(", "ApplyZombiePreview(", "ZombiePreview(", "SendSynBag(synItem)",
        ):
            self.assertIn(marker, self.partial)


if __name__ == "__main__":
    unittest.main()
