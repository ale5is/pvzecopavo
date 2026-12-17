using UnityEngine;

/// <summary>
/// SeedBank state and selection operations required by chooser card views.
/// </summary>
public interface ISeedBankCardChooserContext
{
    Sprite NoCardSprite { get; }
    Vector3 WorldPosition { get; }
    bool IsFull { get; }
    bool ChooseCard(UIPlantCardNC card);
    int LastChosenCardId { get; }
    UIPlantCardNC GetPlantCardInfo(PlantType plantType);
}
