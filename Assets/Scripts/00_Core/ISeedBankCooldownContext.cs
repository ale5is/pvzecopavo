/// <summary>
/// SeedBank cooldown operation required by gameplay plants.
/// </summary>
public interface ISeedBankCooldownContext
{
    bool ClearCooldown(PlantType plantType);
}
