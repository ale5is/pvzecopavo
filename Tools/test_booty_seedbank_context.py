import unittest
from pathlib import Path
from seedbank_source import read_seed_bank_source
from chat_input_source import read_chat_input_source
from online_network_server_source import read_online_network_server_source
from online_network_client_source import read_online_network_client_source


ROOT = Path(__file__).resolve().parents[1]


def read(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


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
                return source[opening:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class BootySeedBankContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.booty = read("Assets/Scripts/00_Core/Booty.cs")
        cls.level = (
            read("Assets/Scripts/01_Gameplay/World/LVManager.cs")
            + read("Assets/Scripts/01_Gameplay/World/LVManager.GameOver.cs")
        )
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankCardChooserContext.cs")
        cls.editor = read("Assets/Editor/LVManagerSeedBankContextMigration.cs")
        cls.game_manager = (
            read("Assets/Scripts/00_Core/GameManager.cs")
            + read("Assets/Scripts/00_Core/GameManager.Progress.cs")
        )

    def test_booty_uses_injected_card_lookup_for_local_and_network_rewards(self):
        self.assertNotIn("SeedBank.Instance", self.booty)
        local = method_body(self.booty, "public void InitThis(ISeedBankCardChooserContext cardChooserContext)")
        network = method_body(self.booty, "public void InitThis(SynBooty syn, ISeedBankCardChooserContext cardChooserContext)")
        self.assertIn("SetPlantRewardCard(LV.Instance.BootyPlant, cardChooserContext)", local)
        self.assertIn("SetPlantRewardCard(syn.BootyPlant, cardChooserContext)", network)

    def test_missing_card_data_hides_only_the_preview_without_changing_reward_flow(self):
        preview = method_body(self.booty, "private void SetPlantRewardCard(")
        self.assertIn("cardChooserContext.GetPlantCardInfo(plantType)", preview)
        self.assertIn("if (plantCard == null || plantCard.OwnerSprite == null)", preview)
        self.assertIn("CardREderer.transform.localScale = Vector3.zero", preview)
        self.assertIn("MoneyREderer.transform.localScale = Vector3.zero", preview)
        self.assertIn("CardREderer.sprite = plantCard.OwnerSprite", preview)
        self.assertIn("CardREderer.transform.localScale = Vector3.one", preview)
        self.assertIn("SunNumText != null", preview)
        seed_chooser = read("Assets/Scripts/05_UI/SeedChooser.cs")
        card_lookup = method_body(seed_chooser, "public UIPlantCardNC GetCardInfo(PlantType plantType)")
        self.assertIn("pageCards[j].EnsureOwnerSprite()", card_lookup)
        collect = method_body(self.booty, "public void CollectBooty()")
        self.assertIn("GameManager.Instance.AddNewPlant(LV.Instance.BootyPlant)", collect)

    def test_lvmanager_passes_card_context_to_both_booty_initializers(self):
        spawn = method_body(self.level, "public void SpawnBooty(")
        self.assertIn("booty.InitThis(syn1, seedBankCardChooserContext)", spawn)
        self.assertIn("booty.InitThis(seedBankCardChooserContext)", spawn)
        self.assertIn("UIPlantCardNC GetPlantCardInfo(PlantType plantType)", self.contract)
        self.assertIn("ISeedBankCardChooserContext.GetPlantCardInfo(PlantType plantType) => GetPlantNc(plantType)", self.seed_bank)
        self.assertIn("LVManagerSeedBankContextMigration.ValidateCurrentProject()", read("Assets/Editor/ProjectAuditRunner.cs"))
        self.assertIn("SeedBank card chooser context was not injected", self.editor)

    def test_unlocking_first_plant_refreshes_the_live_chooser_card(self):
        add = method_body(self.game_manager, "public void AddNewPlant(")
        self.assertIn("PlantUnlockService.TryUnlock(LocalPlayerSave, plantType)", add)
        self.assertIn("save.UnlockedPlants.Add(plantType)", read("Assets/Scripts/00_Core/PlantUnlockService.cs"))
        self.assertIn("UIManager.Instance.ChooserPresentation.UnlockPlantCard(plantType)", add)
        unlock = method_body(read("Assets/Scripts/05_UI/ChooserPresentationAdapter.cs"), "public bool UnlockPlantCard(")
        self.assertIn("card.IsUnLock = true", unlock)
        self.assertIn("card.isForCreate = false", unlock)

    def test_booty_click_guard_is_separate_from_authoritative_collection_entrypoint(self):
        click = method_body(self.booty, "public void OnMouseDown()")
        collect = method_body(self.booty, "public void CollectBooty()")
        self.assertIn("!GameManager.Instance.isClient && !isClicked", click)
        self.assertIn("CollectBooty()", click)
        self.assertIn("isClicked = true", collect)
        self.assertIn("if (GameManager.Instance.isServer)", collect)
        self.assertIn("OnlineNetworkServer.Instance.SendSynBooty(synBooty)", collect)
        self.assertNotIn("GameManager.Instance.isClient", collect)

    def test_booty_collection_is_shared_by_win_command_and_server_replica_sync(self):
        chat = read_chat_input_source(ROOT)
        win = method_body(chat, "private void WinCommand(string[] str)")
        self.assertIn("if (GameManager.Instance.isClient)", win)
        self.assertIn("LVManager.Instance.OnlyBooty.CollectBooty()", win)

        client = read_online_network_client_source(ROOT)
        receive = method_body(client, "public void ReceiveMessage(\n        ulong senderClientId,")
        self.assertIn("senderClientId != NetworkManager.ServerClientId", receive)
        self.assertIn("ProcessMessage(", receive)
        world = method_body(client, "private void ProcessWorld(")
        self.assertIn("if (type == 8)", world)
        self.assertIn("if (booty.isSpawn)", world)
        self.assertIn("LVManager.Instance.SpawnBooty(", world)
        self.assertIn("LVManager.Instance.OnlyBooty?", world)
        self.assertIn(".CollectBooty()", world)

        server = read_online_network_server_source(ROOT)
        send = method_body(server, "public void SendSynBooty(")
        self.assertIn("SendJson(3, 8, booty)", send)

    def test_booty_shine_animation_event_reaches_the_real_award_transition(self):
        collect = method_body(self.booty, "public void CollectBooty()")
        self.assertIn('GetComponent<Animator>().Play("BootyShine")', collect)

        controller = read("Assets/AnimatorController/Booty.controller")
        self.assertIn("m_Name: BootyShine", controller)
        self.assertIn("guid: ce5e42efa56a8fb41893fc933864d54a", controller)

        clip = read("Assets/AnimationClip/BootyShine.anim")
        self.assertIn("m_Events:", clip)
        self.assertIn("- time: 3", clip)
        self.assertIn("functionName: FillScreen", clip)

        fill = method_body(self.booty, "public void FillScreen()")
        self.assertIn("EffectPanel.Instance.WinGame(this)", fill)
        effect = read("Assets/Scripts/05_UI/EffectPanel.cs")
        win = method_body(effect, "public void WinGame(Booty moneyBag)")
        self.assertIn("if (Displaying || panel == null)", win)
        self.assertIn("StartCoroutine(PanelColorEF(moneyBag))", win)
        transition = method_body(effect, "private IEnumerator PanelColorEF(Booty moneyBag)")
        self.assertIn("LVManager.Instance.GameWin(moneyBag)", transition)


if __name__ == "__main__":
    unittest.main()
