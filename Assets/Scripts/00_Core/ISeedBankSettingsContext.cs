/// <summary>
/// Settings owned by SeedBank but edited by the battle settings UI.
/// </summary>
public interface ISeedBankSettingsContext
{
    bool CardSelector { get; set; }
    bool IsCooldownDown { get; set; }
}
