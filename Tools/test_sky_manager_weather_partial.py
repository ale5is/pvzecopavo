"""Guards SkyManager weather and weather-network partial extraction."""
import hashlib
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
WORLD = ROOT / "Assets/Scripts/01_Gameplay/World"
SIGNATURES = (
    "public bool TryGetCurrentTemperature(out float temperature)",
    "public void UpdateWeatherReport()",
    "public void RefreshGlobalEffects()",
    "public void OnFocusedMapChanged()",
    "public void RefreshPerformanceWeatherParticles()",
    "public int GetWeatherTempt()",
    "public void SetRainScale(",
    "private IEnumerator ChangeRain(int scale)",
    "public void SetSnowScale(",
    "private IEnumerator ChangeSnow(int scale)",
    "public void SetHailScale(",
    "private IEnumerator ChangeHail(float scale)",
    "public void ClientSynWeather(",
    "public void ClearAllWeather(",
    "public void PlayWeather(",
    "public int GetShadowNum(",
)
BODY_HASHES = (
    "b06c88a63ca17c665d56a97413b4ff75336403e65211cbe3cee25f0486a27248",
    "efb33c3ee63409ab64ab2da3ce67e4b6a4a76c8f2ee9c9182d15c6273436dcc6",
    "679b8a538569e4bfaca8bda3e8545bd3fb183121d480db1a99aaba2a0a3626a3",
    "ce9a2bad8aa94895c813ffd92f49fc0d9c303c1339fdbbcbe515fc0f555f1d20",
    "f1408dbdf00cb25c326a7d6854f4ff74b1709fa1754b845e1b5b97749ee2a7c6",
    "8eb9f305e2fffbbacd652c594fc752d4f871bafe3e9d0dea476ff08fd671c6cc",
    "f0686dceb33e51f126f0dab781fc010ac781c13eca4ef45609105c12bb7ad747",
    "446c0baa4344d6cf63b7bd3e5c25a6bb2e88b7cb55c7cbd50e6ea0ce25b7e5c7",
    "b0612a8dfa859361c60cdd90eb2897fed01c848abdc5f0b3d466b9865f7db7f0",
    "5cf8e4ae66b0d180c13ab40527810cf25b2abd265146e85346e76098fbebdbdb",
    "87576105601cf6c12a552230ba6f31e3ad8d3d63a820b8e4591a5d6e17cb5d42",
    "0e509e6afdfbcfd60d7e78a360ae79190091d695fdbad7acd28f93ddc0f10167",
    "7010f99fe0e90a3aa9bf99ae36e600a05aecdf9d6511cb8b35f3efb549384b97",
    "bf2fd2ac62931b7389d26f6cbda7c7cc5a31236870ba8f66d8eb91815b25bc5d",
    "ca6c51506299f5ce21f2089f639b313de0036f6a7e4ebf20e27036f586063695",
    "1b7e5455aef56dfcf5df12965ad7e5b45662184d95537d96c9e043c7c1abdd76",
)


def method_body(source, signature):
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    state = "code"
    escaped = False
    index = opening
    while index < len(source):
        char = source[index]
        next_char = source[index + 1] if index + 1 < len(source) else ""
        if state == "code":
            if char == '"':
                state = "string"
            elif char == "'":
                state = "char"
            elif char == "/" and next_char == "/":
                state = "line_comment"
                index += 1
            elif char == "/" and next_char == "*":
                state = "block_comment"
                index += 1
            elif char == "{":
                depth += 1
            elif char == "}":
                depth -= 1
                if depth == 0:
                    return "".join(source[opening:index + 1].split())
        elif state == "string":
            if escaped:
                escaped = False
            elif char == "\\":
                escaped = True
            elif char == '"':
                state = "code"
        elif state == "char":
            if escaped:
                escaped = False
            elif char == "\\":
                escaped = True
            elif char == "'":
                state = "code"
        elif state == "line_comment":
            if char == "\n":
                state = "code"
        elif state == "block_comment" and char == "*" and next_char == "/":
            state = "code"
            index += 1
        index += 1
    raise AssertionError(f"Unclosed method: {signature}")


class SkyManagerWeatherPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (WORLD / "SkyManager.cs").read_text(encoding="utf-8")
        cls.partial = (WORLD / "SkyManager.Weather.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/SkyManagerWeatherPartialMigration.cs").read_text(encoding="utf-8")
        cls.policy_migration = (ROOT / "Assets/Editor/SkyWeatherPolicyMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_weather_methods_keep_their_original_bodies(self):
        self.assertIn("public partial class SkyManager : MonoBehaviour, IWeatherStateProvider, IMapFocusWorldState", self.main)
        self.assertIn("public partial class SkyManager", self.partial)
        for signature, expected_hash in zip(SIGNATURES, BODY_HASHES):
            self.assertNotIn(signature, self.main)
            self.assertIn(signature, self.partial)
            self.assertEqual(expected_hash, hashlib.sha256(method_body(self.partial, signature).encode()).hexdigest())

    def test_editor_migration_checks_weather_provider_and_network_contracts(self):
        self.assertIn("SkyManagerWeatherPartialMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("GetInterfaceMap(typeof(IWeatherStateProvider))", self.migration)
        self.assertIn("GetInterfaceMap(typeof(IMapFocusWorldState))", self.migration)
        self.assertIn("SkyManager.Weather.cs", self.policy_migration)
        for marker in (
            "SkyWeatherPolicy.GetTemperatureContribution(", "SkyWeatherPolicy.GetShadowCount(",
            "WeatherAudio.SetRainVolume(", "WeatherAudio.SetHailVolume(",
            "WeatherChange weatherChange", "RainChangeCoroutine =", "ChangeRain(scale)",
        ):
            self.assertIn(marker, self.partial)


if __name__ == "__main__":
    unittest.main()
