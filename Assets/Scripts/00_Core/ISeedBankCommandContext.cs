/// <summary>
/// SeedBank operations required by in-game commands and editor controls.
/// </summary>
public interface ISeedBankCommandContext
{
    bool IsNoCooldown { get; set; }
    void ClearAllCooldowns();
    bool CheckPlant(PlantBase plant, Grid grid, int needSun, string playerName);
    bool PlantConfirm(PlantBase plant, Grid grid, int needSun, int spCode, string playerName);
    void ChangeCard(int plantId, int cardId);
}
