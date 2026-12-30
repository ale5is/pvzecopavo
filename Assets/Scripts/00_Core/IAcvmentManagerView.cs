using System.Collections.Generic;

public interface IAcvmentManagerView
{
    void ShowAchievements(IReadOnlyList<int> savedCounts);
}
