"""Guards SkyManager time, wind and lightning partial extractions."""
import hashlib
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
WORLD = ROOT / "Assets/Scripts/01_Gameplay/World"
TIME_SIGNATURES = (
    "public void StartTime()",
    "public void StopTime()",
    "private IEnumerator TimeAdd()",
    "public void DirectSetTime(",
    "public bool GetIsDay()",
    "public bool GetIsDay(int time)",
)
TIME_HASHES = (
    "5769613abc735198e7d1cf68e6684c4c17ec504e953be4c3ea68751b2b639447",
    "64f2d4a23eb4d8227e1f47501b46287470a167743427b6b559fd94b05163b4d1",
    "8a09817d4283a25440319341150155808d1b461c08970288da96272f6b35646f",
    "968ebef6d9fa7d2e0dd18e65a2a625357a8193b06eb352b7260382952b2f72eb",
    "8b0ba944bf451df4b860b2b07814fb9452bff5bc9223bb21861e003ed6e86d0c",
    "6cfc7012d1414be0d995884987014e20a54ceff1ac2869ad3fb95c56ecdacb27",
)
WIND_SIGNATURES = (
    "public void SetWindScale(int scale)",
    "private void UpdateWind()",
    "private void SetWindToward(",
    "private void WindScaleReSet()",
    "public void AffectWind(",
    "private IEnumerator WaitLightning()",
    "private IEnumerator NormalLightningLight()",
    "public void ClientLightningThis(",
)
WIND_HASHES = (
    "dd3782cd65806f0a9bcefdc6f9555bdd3cf38fd5bca31a77a62ef7ae6120bccf",
    "defbbb95d0fc04bae2f34ee935a37e45716a9ab2d57988cc4dd634959d56bb97",
    "0c6da07d6d909e3b986f0d02ae83e896c5ca72a763d9963ce63fab8297c621e8",
    "7d09abb8ab467a7252de1e7af1e4c0f448d181770aaae2ebc396bf6d3e2bec08",
    "222c02144fed37d4bd8d2643d401dc3e0e9ea7a92db572bac9caff8e03acdc4f",
    "41e19da5392665d2a518de426f56ea707472e525699ec1297bb6e2096a86ae19",
    "5e58277b791f0bdf696e91fb17fc95bc7627d5a118cd964e36aeb68ffd8831a4",
    "9f151e76b4ad8df5e14408304fccfeee5c2c28c64756c7dc9db890811d2b7ae1",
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


class SkyManagerWorldSystemsPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (WORLD / "SkyManager.cs").read_text(encoding="utf-8")
        cls.time = (WORLD / "SkyManager.Time.cs").read_text(encoding="utf-8")
        cls.wind = (WORLD / "SkyManager.Wind.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/SkyManagerWorldSystemsPartialMigration.cs").read_text(encoding="utf-8")
        cls.policy_migration = (ROOT / "Assets/Editor/SkyWeatherPolicyMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_time_and_wind_methods_keep_their_original_bodies(self):
        self.assertIn("public partial class SkyManager", self.main)
        self.assertIn("public partial class SkyManager", self.time)
        self.assertIn("public partial class SkyManager", self.wind)
        for signature, expected_hash in zip(TIME_SIGNATURES, TIME_HASHES):
            self.assertNotIn(signature, self.main)
            self.assertIn(signature, self.time)
            self.assertEqual(expected_hash, hashlib.sha256(method_body(self.time, signature).encode()).hexdigest())
        for signature, expected_hash in zip(WIND_SIGNATURES, WIND_HASHES):
            self.assertNotIn(signature, self.main)
            self.assertIn(signature, self.wind)
            self.assertEqual(expected_hash, hashlib.sha256(method_body(self.wind, signature).encode()).hexdigest())

    def test_time_wind_network_and_lightning_contracts_remain_registered(self):
        self.assertIn("SkyManagerWorldSystemsPartialMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("SkyManager.Time.cs", self.policy_migration)
        self.assertIn("SkyWeatherPolicy.IsDay(time)", self.time)
        self.assertIn("NetworkCommands.SendTimeCmd(timeCmd)", self.time)
        self.assertIn("timeCmd.time =", self.time)
        self.assertIn("10000 + num", self.time)
        self.assertIn("weatherChange.type =", self.wind)
        self.assertIn("WeatherType.Wind", self.wind)
        self.assertIn("NetworkCommands.SendWeatherCmd(", self.wind)
        self.assertIn("WeatherAudio?.SetWindVolume(", self.wind)
        self.assertIn("lightningPresentation.LightGrid(", self.wind)
        self.assertIn("GetMethod", self.migration)


if __name__ == "__main__":
    unittest.main()
