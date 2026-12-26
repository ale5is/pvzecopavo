using System;
using System.Collections.Generic;
using System.IO;

namespace Pavo.EditorAudit
{
    public static class PlantUnlockServiceMigration
    {
        public static void ValidateCurrentProject()
        {
            string manager = File.ReadAllText("Assets/Scripts/00_Core/GameManager.cs") +
                File.ReadAllText("Assets/Scripts/00_Core/GameManager.Progress.cs");
            string body = manager.Split(new[] { "public void AddNewPlant(" }, StringSplitOptions.None)[1]
                .Split(new[] { "public LvSave GetLvSave(" }, StringSplitOptions.None)[0];
            if (!body.Contains("PlantUnlockService.TryUnlock(LocalPlayerSave, plantType)") ||
                !body.Contains("UIManager.Instance.ChooserPresentation.UnlockPlantCard(plantType)") ||
                !body.Contains("SaveUserInfo()") || !body.Contains("result.UnlockedCount >= 49") ||
                !body.Contains("Acvname.Plant49") || body.Contains("UnlockedPlants.Add("))
                throw new InvalidOperationException("GameManager must remain the plant-unlock facade for presentation, persistence and achievement side effects.");

            var save = new SaveClass.UserSave { UnlockedPlants = null };
            PlantUnlockResult invalid = PlantUnlockService.TryUnlock(save, PlantType.Nope);
            if (invalid.Unlocked || invalid.UnlockedCount != 0 || save.UnlockedPlants == null || save.UnlockedPlants.Count != 0)
                throw new InvalidOperationException("Plant unlock must normalize a missing list and reject Nope.");

            PlantType[] forbidden =
            {
                PlantType.MoonTombStone, PlantType.RepeaterReverse, PlantType.ExplodeNut, PlantType.HugeNut
            };
            for (int i = 0; i < forbidden.Length; i++)
            {
                if (PlantUnlockService.TryUnlock(save, forbidden[i]).Unlocked)
                    throw new InvalidOperationException("Forbidden plant unlock became available: " + forbidden[i] + ".");
            }

            PlantUnlockResult first = PlantUnlockService.TryUnlock(save, PlantType.PeaShooter);
            PlantUnlockResult duplicate = PlantUnlockService.TryUnlock(save, PlantType.PeaShooter);
            if (!first.Unlocked || first.UnlockedCount != 1 || duplicate.Unlocked || duplicate.UnlockedCount != 1)
                throw new InvalidOperationException("Plant unlock must add once and report the current count.");

            var thresholdSave = new SaveClass.UserSave();
            foreach (PlantType plant in Enum.GetValues(typeof(PlantType)))
            {
                if (plant == PlantType.Nope || Array.IndexOf(forbidden, plant) >= 0)
                    continue;
                if (thresholdSave.UnlockedPlants.Count >= 48)
                    break;
                thresholdSave.UnlockedPlants.Add(plant);
            }
            PlantType thresholdPlant = PlantType.Nope;
            foreach (PlantType plant in Enum.GetValues(typeof(PlantType)))
            {
                if (plant != PlantType.Nope && !thresholdSave.UnlockedPlants.Contains(plant) && Array.IndexOf(forbidden, plant) < 0)
                {
                    thresholdPlant = plant;
                    break;
                }
            }
            PlantUnlockResult threshold = PlantUnlockService.TryUnlock(thresholdSave, thresholdPlant);
            if (thresholdSave.UnlockedPlants.Count != 49 || !threshold.Unlocked || threshold.UnlockedCount != 49)
                throw new InvalidOperationException("Plant unlock must report the 49-plant achievement threshold accurately.");

            if (PlantUnlockService.TryUnlock(null, PlantType.PeaShooter).Unlocked)
                throw new InvalidOperationException("Plant unlock must reject a missing profile.");
        }
    }
}
