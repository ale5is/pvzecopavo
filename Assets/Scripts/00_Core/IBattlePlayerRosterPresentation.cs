using System.Collections.Generic;

/// <summary>
/// Presentation boundary used by the level lifecycle to display the PvP roster.
/// The gameplay/world layer does not own the Canvas component or its lifecycle.
/// </summary>
public interface IBattlePlayerRosterPresentation
{
    bool LoadAllSeedBank(List<string> players, List<int> cardNumbers);
}
