/// <summary>
/// Runtime registry used by card-selection animation instances for their lifetime.
/// </summary>
public interface ISeedBankCardAnimationRegistry
{
    void RegisterCardAnimation(UIPlantCardAnimation animation);
    void UnregisterCardAnimation(UIPlantCardAnimation animation);
}
