/// <summary>
/// Commands for the inactive Battle root and its entry-presentation controls.
/// </summary>
public interface IBattleEntryPresentation
{
    bool HasLastStandButton { get; }
    void SetBattleRootActive(bool active);
    void SetBattleRootScale(UnityEngine.Vector3 scale);
    void SetLastStandButtonActive(bool active);
    void OpenBattleUI();
}
