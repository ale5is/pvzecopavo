using System;
using SocketSave;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class SeedBankSelectionMessageFactoryMigration
    {
        public static void ValidateCurrentProject()
        {
            PlantType plant = (PlantType)7;
            ZombieType zombie = (ZombieType)11;

            SelectCard clientSelect = SeedBankSelectionMessageFactory.CreateClientMessage(
                plant, zombie, false, true, 23);
            if (clientSelect.PlayerName != null || clientSelect.plantType != plant ||
                clientSelect.zombieType != zombie || clientSelect.isBack ||
                !clientSelect.noAnim || clientSelect.cardId != 23)
                throw new InvalidOperationException("Client SelectCard selection payload changed.");

            SelectCard clientBack = SeedBankSelectionMessageFactory.CreateClientMessage(
                plant, zombie, true, false, 24);
            if (clientBack.PlayerName != null || !clientBack.isBack ||
                clientBack.noAnim || clientBack.cardId != 24)
                throw new InvalidOperationException("Client SelectCard release payload changed.");

            SelectCard hostSelect = SeedBankSelectionMessageFactory.CreateHostMessage(
                "HostPlayer", plant, zombie, false, false, 25);
            if (hostSelect.PlayerName != "HostPlayer" || hostSelect.plantType != plant ||
                hostSelect.zombieType != zombie || hostSelect.isBack ||
                hostSelect.noAnim || hostSelect.cardId != 25)
                throw new InvalidOperationException("Host SelectCard selection payload changed.");

            SelectCard hostBack = SeedBankSelectionMessageFactory.CreateHostMessage(
                "HostPlayer", default(PlantType), default(ZombieType), true, true, 26);
            if (hostBack.PlayerName != "HostPlayer" || hostBack.plantType != default(PlantType) ||
                hostBack.zombieType != default(ZombieType) || !hostBack.isBack ||
                !hostBack.noAnim || hostBack.cardId != 26)
                throw new InvalidOperationException("Host SelectCard release payload changed.");

            string json = JsonUtility.ToJson(hostBack);
            SelectCard roundTrip = JsonUtility.FromJson<SelectCard>(json);
            if (roundTrip == null || roundTrip.PlayerName != hostBack.PlayerName ||
                roundTrip.plantType != hostBack.plantType ||
                roundTrip.zombieType != hostBack.zombieType ||
                roundTrip.isBack != hostBack.isBack ||
                roundTrip.noAnim != hostBack.noAnim ||
                roundTrip.cardId != hostBack.cardId)
                throw new InvalidOperationException("SelectCard JSON round-trip changed the wire contract.");

            Debug.Log("[SeedBankSelectionMessageFactoryMigration] PASS: client/host selection and release DTOs plus JSON round-trip.");
        }
    }
}
