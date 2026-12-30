/// <summary>
/// SeedBank capabilities composed by PlayerManager for card inventory and resource display.
/// </summary>
public interface IPlayerManagerSeedBankContext : ISeedBankCardInventoryContext
{
    ISeedBankResourcePresentation ResourcePresentation { get; }
}
