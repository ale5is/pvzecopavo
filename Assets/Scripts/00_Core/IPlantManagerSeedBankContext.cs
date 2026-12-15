/// <summary>
/// SeedBank capabilities composed by PlantManager for plant transformation and cooldown handling.
/// </summary>
public interface IPlantManagerSeedBankContext :
    ISeedBankPlantTransformationContext,
    ISeedBankCooldownContext
{
}
