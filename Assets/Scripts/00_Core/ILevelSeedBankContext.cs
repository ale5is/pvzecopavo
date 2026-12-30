using System.Collections.Generic;

/// <summary>
/// Seed-bank operations required by level orchestration. Keeps LVManager
/// independent from the concrete UI MonoBehaviour while preserving its flow.
/// </summary>
public interface ILevelSeedBankContext
{
    int CardNum { get; set; }
    List<CardType> LastSelectCard { get; }
    bool IsCardClickEnabled { get; set; }

    void SpawnCardSlot();
    void ClearCardSlot();
    void StartMoveBack(bool fade);
    void CancelAllCardPlacement(bool cancelSelection);
    void StartMove(SeedBankType type);
    void AddCards(List<CardType> cardTypes, bool canAddSlot);
    void StartAllCooldowns();
    void ClearAllCooldowns();
}
