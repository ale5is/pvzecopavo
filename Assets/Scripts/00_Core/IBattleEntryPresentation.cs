/// <summary>
/// Cached access to the inactive Battle root and its entry-presentation commands.
/// </summary>
public interface IBattleEntryPresentation
{
    UnityEngine.GameObject BattleRoot { get; }
    UnityEngine.GameObject LastStandButton { get; }
    void OpenBattleUI();
}
