"""Guards CreatePanel partial extraction without changing callback bodies."""
import hashlib
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "Assets/Scripts/05_UI"
METHOD_HASHES = {
    'CreatePanel.Navigation.cs': {
        'Openthis': 'e3432416631574653a85f78ad5e7e8c232efa37cc0a713331057a1c0d56b9815',
        'OpenCustomMode': 'e2d29e607f39cb33107addf57517d512bd6e7d4b3e148403a4896855806f17c5',
        'CloseAll': '5bd96a4e760e5dc42eec286da6c96359c408c7b6fe6b5c8fae0fff1d5e003499',
        'BattleUIOpen': '0aad332f0f2813e1693bbcc48f111baab0a209a9ca573c8bea346ea471777e16',
        'LvRest': '889e2e105b13b857271120f91405d881a4d0957bf95c8f0f731523a4ff7ddbe8',
        'OpenNormalPage': '2b9b8355910e906130a9a6b6ce294e715219ed90aed0879bb21b48ea3791b6b8',
        'OpenTimePage': '34e3c18f37f25149449916e91ec8c4ff430c64b6d8313d72f1654637a8b07b65',
        'OpenMapPage': '08f0493e1bd7e9e1d5a7a19dc2f6891825df19d7d3635cd0025a5bc5208cf8e3',
        'OpenPlantPage': '43d9eb48e11cf7e8cbeb8c342ba5a062a3ab17e9375825c23e064572f1b42168',
        'OpenZombiePage': 'e93b5322c90f0f7104f825e12a5de47919307001a0d9e4fce1de223245812cc3',
        'OpenCustomInfoPage': '9d1f42b2d3f67e0880fcf6fe01cfa00d2ca7b57260e23537130df4aeb724c2e0',
        'OpenCustomTilePage': 'e0483296330fa23129c0a3ede1981c427e9a322416a2e808aa164f179c7cbe98',
        'OpenCustomDecorationPage': '62f4b80960c0c29004ef2eb56f944bd84825594d1c61cc7642ea45208cebfc6a',
    },
    'CreatePanel.WorldSettings.cs': {
        'RefreshNormalPage': '07b2484aa922e8130f88b63fdad3e196dd9a00fff81307b302bd28674c6a68a6',
        'SunInfiniteBtnEvent': 'fb5159e1f0b0e5e94bef2d6cec52914629b564c6dbb975458c82e3b80cd44438',
        'CDInfiniteBtnEvent': '3dd7b52c221b25cbc322ad3a9dce832dfaf16a0889c65eebd1a034b480aeed5f',
        'PlantDontSleepBtnEvent': '5c05131f1529b895b62cf4054e9b50be82eb01c3fd324a403cf242aa8b74ccd0',
        'PlantInvincibleBtnEvent': 'db6d03e7f72b65dd9a19864f4a1a8508936da985ccd2280967a1939ea5bda6a3',
        'ZombieInvincibleBtnEvent': '02385a6f2900868710d544a39500b097dae3c76cfe5b569684297329f5d374f7',
        'StopSpawnBtnEvent': '618df36d3d02a6293d24bab397df2f2b14fa814db77f6e20d6df40fac6509ec1',
        'ZombieMoveBtnEvent': '726b893c03a24a539be12b26f8416dbcf462cb28b45d420e6ede7d7ceae4c2ac',
        'VaseXRayBtnEvent': '65988ecc16e424714e3f564c325e5e5bf3c380672c70fb9611b55cf6aa511d18',
        'TimeSetDay': '60bd0e3d147c814fb16d3590bb06a87b0e93092f94630f2ce53332c3dc152fdf',
        'TimeSetNoon': '3718b2dafb078d82450e0cb9f738b676859159b912cca2f0635a64f2a5458787',
        'TimeSetNight': '89a4276bf9ff7ee0d2f9e1419bf59b499ee493c77e9b1a1c74f70ed356759ab9',
        'TimeSetMidnight': 'a176df788d6cd700cc52feef7d99eb943475790b5f0fab9466a214178630b0ac',
        'ChangeStopTime': '04e4731f0d4e8c43b9cc07c031174bba2fdfbebdf3faf86af6bb922c9a507d1f',
        'RefreshDayCycle': 'adc50dd5ba645d5bf6a7471f1e12d1aebad404fad117516ebb3e242d8c3dac8c',
        'NopeBoxEvent': '5ed5e7f6328f99aee34ba39d652d46629ededbad0201437a96bb6206b4baede4',
        'RainBoxEvent': '8571a62e71c286652d110c2c8647cd59f78d0aa040c46c678959de8b3aa8ef67',
        'SnowBoxEvent': '85acd7627bd2961861fb4880317b3ce174405ee5a90dd0596b443c666f960c05',
        'HailBoxEvent': 'ccd57e9e7f23fb76d3b8394b3875006d923fcf10d8a753c157bb3b58db7eabb6',
        'ThunderBoxEvent': '9ee9d56ac84edc50d4647b250120e56befdc5c1cf726dcfda38f2113327d1fe7',
        'WeatherScaleChange': 'e018b99845727f71a9836c50ee930609791014f9b5ea54377d808d5c613de78d',
        'ConfirmWeather': 'fd91f46fa21878ce0a86976e1fe3d11fceb8cd0bf610bd82793eecbca604cdb3',
        'WindScaleChange': 'd948ef416fb7666083aee56bb9d1f92f3434e9840b04e97bda7408d1ab081d06',
        'RefreshWeatherBox': '0ced224f61846b3be87c41c11e238138627015451d0100f42e2237545d1e2558',
    },
    'CreatePanel.GridEditing.cs': {
        'AddGridSelection': '5605e1473f173247f19f3df93c377221c07d041e76cb2f445b717fca83b8ce14',
        'RemoveGridSelection': 'b7a28e095c2c899124ef1d4130b43207bc51d460ab508fbe622e4469b8529c1a',
        'SelectorMouseDown': '8d4724984550c0b1b870669a0630e0a181a54e29447e34b2fbd69e2b0ae09ca0',
        'CancelSelectorDrag': 'e67fb1687eee266b97818a3ef4efd5fbb42a5c13a3410f5aecf2be965146391d',
        'SelectorMouseUp': '3b3aff8d01c2ee9d8ea9719af4a3fb79b1de741483583060dde9903cd98dfab5',
        'SelectCard': 'bd4ea34c14f25f24b96b4fc07466707a63a4c8a8679da3497f15918348376c22',
        'LeftLadderBtnEvent': '0292747a26495fbb7ac73054f0ccb0a787650caedab3a43291d687a379eb4ab1',
        'RightLadderBtnEvent': '737f5a18618658ee7db59157e531dc82e0a94c8048261bf204277bccbbbf7729',
        'TombBtnEvent': '4ef10b9d0fbed0107db610e34e1399f75a9864814e91ebe6cd681613e3edc0e1',
        'CraterBtnEvent': '3666eab7a84177a0f933bf60b9ac3eeb8b3435cddbd08a51292df4fa5c10c9f4',
        'ClearPlantBtnEvent': '678550c27cf3938686c402d6fd122093d77b5447636d1781e4795f2a21b473dc',
        'ClearGridBtnEvent': 'c531b7e56fed041e6672bfb9e6f11e9bd4fc36e93c4c1e7e693cbb56415e55a4',
        'ChoosePlantBtnEvent': 'fda7cca68ebf40371aeb2aad34b60bd2e1b5dd6db479835d3b85bd3703e9a09d',
        'PlacePlantBtnEvent': '0d1545911e306efbbb85dcc87baac9cf414a059e92b7315e3b40a437740858be',
        'PlacePlant': '6b1d8ade14d9c831cdbd2e122820a5aa0842eb4a24da75ba611d9b7dd5f25f56',
        'ChooseZombieBtnEvent': '6f7f269b855a196cabc6be1bfabb5b18662fb7ea7b6622e9cf87668ec4106f10',
        'PlaceZombieBtnEvent': 'd9891c077625e7304a629ec1914545b7063a068f8ec1346bfed3e915c25c4115',
        'SelectPlant': 'bb8fb39bf0109265a0de853ad5f6c0b8a49422faf0fc99322b5f62849a035515',
        'SelectZombie': '5be9d7750c78e99b94539066935c95d4ae3dcdf5800af7eaf9586a7a8d7c6fbf',
    },
    'CreatePanel.EntityEditing.cs': {
        'ChangeHp': 'ee98e35a2cd76cfc8a5af16b0e72c3768aca73255731d7b97b130c95eaf206e9',
        'PlantDeadEvent': '4a862efd9d8427baf4d53d7a7def910e009613186be18bc4ab9db7adc59ba820',
        'ZombieDeadEvent': 'fdbc04a1f89ab40164dabaee745358a577bda8690f9f12747003649cc477c077',
        'ChangeHpBtnEvent': '06d4019ba84c7fd9433416a19d1586012eecccd0b4e226960979220a0eaa7622',
        'HypnoBtnEvent': 'b08f017e0701f2527c081afbb77b5ac51c6be9502af62a42f1a4c273a2106fe7',
        'DizzyBtnEvent': 'ad9400d89c263c337977984cdd61dbbe579dbe87720507142324ed2ed084f8d1',
        'IceBtnEvent': 'c52bdf23c79c3533de72109f36d8fe85c2633f0ce375b0c60869db0228dcc115',
        'ButterBtnEvent': 'bc9eca7e4b9bdfcc8183f4c4b4fc5f5ce1bb494c31f87ff65d3f08c6877b6cdc',
        'SpeedSliderEvent': '9057ddffb674e5f2ac26bc28b9576e9f653c3bfacea5cb6cc443d3aeddf691ae',
        'AttackSliderEvent': 'e6621cec2961e5d876783d7301fc05f2d4d417bba749bd76da706634f0a14647',
    },
    'CreatePanel.Persistence.cs': {
        'CustomSaveClose': '141f627e4939f4f3525047c6c4f4762a67bf239992cc3398905c37c1eb72d582',
        'SetNopeGrid': 'b25780ef90b4e6e3f0b78636b6ded4e53f8d3aa540b64008595abef31726937a',
        'SetGrassGrid': 'b1e9d04e281d4381e26aabaec002b2c33645250883a32c012672ae94130992f2',
        'SetWaterGrid': '7b4f7ed5e53632a98bd0c6b71677ebb06576d0ed99db5578ce7e82398d573656',
        'SetStoneGrid': '613dd823ecb380845e9fa0bb093b16e7d6c6037793a5397beff13f4b93e22c8c',
        'ChangeHouseTypeBtn': 'ed5d0e0b028d5f7c475bd3f1d0e3c489d643aba841f693a4498918c9b2c95505',
        'ChangeFenceTypeBtn': '3f17f0b4fca2c6b5166853fc20bcf640e2457778c353d1d9aeda068179df2a69',
        'ChangeFenceBackTypeBtn': 'c874a9694ef077ea5b6284f1a426859233c8c54b70dc8988f5da6f197758cd1f',
        'BtnSound': 'e30680801ad2c418edb16edbf2bf5d6b9c8514e6b7b8b8db049a74f416c11e39',
    },
}


def declaration_matches(source, name):
    pattern = r"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" + re.escape(name) + r"\s*\("
    return list(re.finditer(pattern, source))


def method_body(source, name):
    matches = declaration_matches(source, name)
    if len(matches) != 1:
        raise AssertionError(f"Expected one declaration for {name}, found {len(matches)}")
    opening = source.index("{", matches[0].end())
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
            elif char == "\'":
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
            if escaped: escaped = False
            elif char == "\\": escaped = True
            elif char == '"': state = "code"
        elif state == "char":
            if escaped: escaped = False
            elif char == "\\": escaped = True
            elif char == "\'": state = "code"
        elif state == "line_comment" and char == "\n":
            state = "code"
        elif state == "block_comment" and char == "*" and next_char == "/":
            state = "code"
            index += 1
        index += 1
    raise AssertionError(f"Unclosed method: {name}")


class CreatePanelPartialMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (UI / "CreatePanel.cs").read_text(encoding="utf-8")
        cls.partials = {name: (UI / name).read_text(encoding="utf-8") for name in METHOD_HASHES}
        cls.editor = (ROOT / "Assets/Editor/CreatePanelPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.presentation_migration = (ROOT / "Assets/Editor/CreatePanelPresentationMigration.cs").read_text(encoding="utf-8")

    def test_all_seventy_five_method_bodies_match_the_original(self):
        self.assertIn("public partial class CreatePanel : MonoBehaviour", self.main)
        total = 0
        for file, methods in METHOD_HASHES.items():
            partial = self.partials[file]
            self.assertIn("public partial class CreatePanel", partial)
            for name, expected_hash in methods.items():
                self.assertEqual([], declaration_matches(self.main, name), name)
                self.assertEqual(1, len(declaration_matches(partial, name)), name)
                actual = hashlib.sha256(method_body(partial, name).encode()).hexdigest()
                self.assertEqual(expected_hash, actual, f"{file}:{name}")
                total += 1
        self.assertEqual(75, total)

    def test_original_component_lifecycle_and_scene_callback_contract_remain(self):
        for marker in ("private void Awake()", "private void OnDestroy()", "BindSeedBankCommandContext(SeedBankCommandContextRegistry.Current)", "ResolveView();", "seedBankCommandContext = null;"):
            self.assertIn(marker, self.main)
        self.assertIn("CreatePanelPartialMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("PersistentEventCount = 63", self.presentation_migration)
        self.assertIn("63 persistent UnityEvent callbacks", self.presentation_migration)

    def test_seedbank_context_and_placement_contracts_are_preserved_in_the_combined_type(self):
        combined = self.main + "\n" + "\n".join(self.partials.values())
        self.assertNotIn("SeedBank.Instance", combined)
        self.assertIn("seedBankCommandContext.CheckPlant(newPlant, grid, -2, null)", combined)
        self.assertIn("seedBankCommandContext.PlantConfirm(newPlant, grid, -2, 3, null)", combined)
        self.assertIn("if (ReferenceEquals(seedBankCommandContext, context))", combined)


if __name__ == "__main__":
    unittest.main()
