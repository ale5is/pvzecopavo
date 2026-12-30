/// <summary>
/// Narrow access to the existing gameplay chooser presentation and its Almanac card pages.
/// The contract deliberately hides the concrete chooser components.
/// </summary>
public interface IChooserPresentation
{
    void SetChooserType(SeedBankType type);
    void ChangeChooser();
    int GetPlantPageCount();
    int GetZombiePageCount();
    UIPlantCardNC GetPlantCardInfo(PlantType plantType);
    bool UnlockPlantCard(PlantType plantType);
    UIPlantCardNC[] GetPlantCardInfos(int page);
    UIPlantCardNC[] GetZombieCardInfos(int page);
}
