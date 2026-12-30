using System.Collections.Generic;

public interface ISeedBankCardSelectionPresentation
{
    void PlayChooseAnimation(UIPlantCardNC cardInfo, PlantCard target, bool needAnimation = true);
    void PlayClearChooseAnimation(UIPlantCardNC cardInfo, PlantCard target, bool needAnimation = true);
    void RegisterAnimation(IList<UIPlantCardAnimation> registry, UIPlantCardAnimation animation);
    void UnregisterAnimation(IList<UIPlantCardAnimation> registry, UIPlantCardAnimation animation);
    void ClearAnimations(IList<UIPlantCardAnimation> registry);
}
