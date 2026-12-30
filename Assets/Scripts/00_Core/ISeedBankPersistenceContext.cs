using System.Collections.Generic;

/// <summary>
/// SeedBank state persisted by GameManager without coupling save logic to the UI MonoBehaviour.
/// </summary>
public interface ISeedBankPersistenceContext
{
    List<CardType> LastSelectCard { get; set; }
    bool IsCooldownDown { get; set; }
    bool CardSelector { get; }
    void SaveSelectedCard();
    void LoadLastCard();
}
