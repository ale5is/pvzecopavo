"""Guards the drop-card lifecycle/spawn facade extraction from SeedBank."""
import hashlib
from pathlib import Path
import re
import unittest

from seedbank_source import read_seed_bank_source

ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "Assets/Scripts/05_UI"
SIGNATURES = (
    "public void AllDropBox(bool enable)",
    "public void SynDropCard(SynItem syn)",
    "private IEnumerator RainCardSpawner()",
    "public void ClientSpawnCard(CardSpawn cardSpawn)",
    "IDropCardSpawnedCard IDropCardSpawnReceiver.SpawnReplicatedDrop(",
    "IDropCardSpawnedCard IDropCardSpawnReceiver.SpawnReplicatedSky(",
    "IDropCardSpawnedCard IDropCardSpawnReceiver.SpawnReplicatedConveyor(",
    "public void RemoveDropCard(PlantCard card)",
    "public void SpawnDropCard(",
    "private PlantCard SpawnDropCard(",
    "public void SpawnSkyCard(",
    "private PlantCard SpawnSkyCard(",
    "public PlantCard SpawnBeltCard(",
)
BODY_HASHES = (
    "4b688eda66b216e04a720e9aee1fd567ca449f0fd859b61570b42a024c045527",
    "efde8bd2f1a195a8816b58c8d17493f1d120b91b3cbfb1539397ab770cda4e3c",
    "943e0f6007889e9951b9b89bf0defaa16ca958b2b0a14f6832ed54ea9ff591be",
    "c0311e508fdd3dce4d68d414af497e2bcb5389a6668421a4c0564bc5d4f33f35",
    "b9ff4196a1ea9201f920a4e6fd0985cefe4ec8acb1f38b37e13c3232cccf62a9",
    "6096072a3c4bd00cae101c0388884df928f8b8053bb0f7eeb0e408ab4d24bd48",
    "2eb24e443fdd456e5f7cf21d31ac04ffe6f4c80d0cb03f0c1cc116358ac511a0",
    "1568b10d679be058dab4387facbe71f36b8d1550e5ecaeeab7d3234b2fa3930a",
    "ce49306b236cff569019c12fc768332082d8811b796b8ae8d385dd2e15ac5485",
    "d9c84536e059fada658f473cb719fbb30907036255745d360db367146da5fa21",
    "e6abc7e09681bde28bd565b3f4eea79b4e2b81a848e885f3c6927d3243b0f2d2",
    "e83e7c5bdedf8cc6f12611538b280cbb26630dd1203e73ae17d64f23faea21f6",
    "3aa9d3b2546a729c5eec3a3eeecf91aa4f57ed4e8155ec1a4a50daf034f9343f",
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


class SeedBankDropCardsPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (UI / "SeedBank.cs").read_text(encoding="utf-8")
        cls.partial = (UI / "SeedBank.DropCards.cs").read_text(encoding="utf-8")
        cls.all_parts = read_seed_bank_source(ROOT)
        cls.migration = (ROOT / "Assets/Editor/SeedBankDropCardsPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_drop_card_declarations_moved_without_changing_component_identity(self):
        self.assertIn("public partial class SeedBank : MonoBehaviour", self.main)
        self.assertIn("public partial class SeedBank", self.partial)
        for signature in SIGNATURES:
            name = signature.split("(", 1)[0].split()[-1]
            self.assertNotIn(signature, self.main)
            self.assertIn(signature, self.partial)
            self.assertEqual(BODY_HASHES[SIGNATURES.index(signature)],
                             hashlib.sha256(method_body(self.partial, signature).encode()).hexdigest(), name)

    def test_drop_card_public_overloads_and_service_contracts_remain_available(self):
        for name, count in (("AllDropBox", 1), ("SynDropCard", 1), ("RainCardSpawner", 1),
                            ("ClientSpawnCard", 1), ("RemoveDropCard", 1),
                            ("SpawnDropCard", 2), ("SpawnSkyCard", 2), ("SpawnBeltCard", 1)):
            pattern = rf"(?m)^\s*(?:public|private)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertEqual(count, len(re.findall(pattern, self.partial)), name)
        for marker in (
            "private readonly DropCardRegistryService dropCards",
            "private readonly DropCardSpawnService dropCardSpawns",
            "StartCoroutine(RainCardSpawner())",
            "IPlantCardSeedBankContext.SetDropCardCollidersEnabled(bool enabled) => AllDropBox(enabled)",
            "ISeedBankNetworkContext.ClientSpawnCard(CardSpawn cardSpawn) => ClientSpawnCard(cardSpawn)",
            "dropCardSpawns.CreateDropSpawn(", "dropCardSpawns.CreateSkySpawn(",
            "dropCardSpawns.CreateConveyorSpawn(",
        ):
            self.assertIn(marker, self.all_parts)

    def test_editor_migration_validates_compiled_type_and_is_registered(self):
        self.assertIn("SeedBankDropCardsPartialMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("typeof(SeedBank).GetInterfaceMap(typeof(IDropCardSpawnReceiver))", self.migration)
        for name in ("SpawnReplicatedDrop", "SpawnReplicatedSky", "SpawnReplicatedConveyor"):
            self.assertIn(f'"{name}"', self.migration)


if __name__ == "__main__":
    unittest.main()
