"""Guards PlantCard initialization and level-start setup extraction."""
import hashlib
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "Assets/Scripts/05_UI"
SIGNATURES = (
    "private void InstantiatePlantZombie()",
    "private void InitForAll()",
    "public void CardSlotInit()",
    "public void InitForSky(float downTargetPosY, Vector3 SpawnPos)",
    "public void InitForBelt()",
    "public void InitForDrop(Vector2 pos, bool isLeft, float x)",
    "private void OnLVStartAction()",
)
BODY_HASHES = (
    "2294faa4ed09f8e1f71c680a0e4b9855433dfcb41e90d43e1eef029322e392f4",
    "9b4fb080e3f1e46789aae7cdd34e312e8912450d00ea34c7ae88a098bb8dbc03",
    "a0a9733cbd20a829a20f9683135b9b9bf2d34960243a6b0ba3ada54d4fca3632",
    "b8db526372c303ac8565432185b09d236f2028a1512df47875420d2c6891a9a1",
    "b7b64d206a8805c863065ff46d9dd6aff43fc6d3db50e8b14095a10e4353fed1",
    "c54a6722d8ff6e533493dfe500dc7406850a276f7f1ae9a8fe5fec543ea16c9d",
    "d759887baa2cadc74b2eb059251fdebc59bfc6a6e100ce6c903eb853ec5b3599",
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


class PlantCardInitializationPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (UI / "PlantCard.cs").read_text(encoding="utf-8")
        cls.partial = (UI / "PlantCard.Initialization.cs").read_text(encoding="utf-8")
        cls.presentation = (UI / "PlantCard.Presentation.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/PlantCardInitializationPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_initialization_methods_keep_their_original_bodies(self):
        self.assertIn("public partial class PlantCard : MonoBehaviour", self.main)
        self.assertIn("public partial class PlantCard", self.partial)
        for signature, expected_hash in zip(SIGNATURES, BODY_HASHES):
            self.assertNotIn(signature, self.main)
            self.assertIn(signature, self.partial)
            self.assertEqual(expected_hash, hashlib.sha256(method_body(self.partial, signature).encode()).hexdigest())

    def test_initialization_registration_and_spawn_coroutine_handoffs(self):
        self.assertIn("PlantCardInitializationPartialMigration.ValidateCurrentProject()", self.runner)
        for marker in (
            "PlantManager.Instance.GetNewPlant(CardPlantType)",
            "ZombieManager.Instance.GetNewZombie(CardZombieType)",
            "PlayerManager.Instance.AddSunNumUpdateActionListener(CheckState)",
            "LVManager.Instance.AddLVStartActionListenr(OnLVStartAction)",
            "StartCoroutine(SkyDown(downTargetPosY))", "StartCoroutine(Disappear())",
            "StartCoroutine(DoJump(isLeft, x))",
        ):
            self.assertIn(marker, self.partial)
        self.assertIn("private IEnumerator SkyDown(float downTargetPosY)", self.presentation)
        self.assertIn("private IEnumerator DoJump(bool isLeft, float x)", self.presentation)


if __name__ == "__main__":
    unittest.main()
