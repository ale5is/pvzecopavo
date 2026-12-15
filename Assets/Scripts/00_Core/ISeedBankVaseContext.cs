using UnityEngine;

/// <summary>
/// SeedBank card lookup and drop-card spawning used by vase gameplay.
/// </summary>
public interface ISeedBankVaseContext
{
    UIPlantCardNC GetPlantCardInfo(PlantType plantType);
    void SpawnDropCard(PlantType plantType, ZombieType zombieType, Vector2 position);
}
