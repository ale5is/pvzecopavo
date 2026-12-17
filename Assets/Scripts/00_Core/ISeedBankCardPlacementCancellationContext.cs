/// <summary>
/// SeedBank operation used by gameplay tools to cancel an active card placement.
/// </summary>
public interface ISeedBankCardPlacementCancellationContext
{
    void CancelAllCardPlacement(bool cancelSelection);
}
