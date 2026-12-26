using System;
using System.Collections.Generic;

/// <summary>
/// Owns per-level duplicate suppression and persisted achievement counters.
/// Unity messaging, audio and save orchestration remain in AcvmentManager.
/// </summary>
public sealed class AchievementProgressService
{
    private static readonly HashSet<Acvname> singleCompletionAchievements = new HashSet<Acvname>
    {
        Acvname.Plant49,
        Acvname.Money100w
    };

    private readonly HashSet<Acvname> completedThisLevel = new HashSet<Acvname>();

    public void EnsureCapacity(List<int> savedCounts)
    {
        if (savedCounts == null)
            return;

        int requiredCount = Enum.GetValues(typeof(Acvname)).Length;
        while (savedCounts.Count < requiredCount)
            savedCounts.Add(0);
    }

    public void ResetLevel()
    {
        completedThisLevel.Clear();
    }

    public AchievementProgressResult TryRecord(Acvname achievement, List<int> savedCounts)
    {
        if (savedCounts == null)
            return default(AchievementProgressResult);

        int index = (int)achievement;
        int achievementCount = Enum.GetValues(typeof(Acvname)).Length;
        if (index < 0 || index >= achievementCount || completedThisLevel.Contains(achievement))
            return default(AchievementProgressResult);

        EnsureCapacity(savedCounts);
        completedThisLevel.Add(achievement);

        int previousCount = savedCounts[index];
        bool firstCompletion = previousCount == 0;
        if (singleCompletionAchievements.Contains(achievement))
            savedCounts[index] = 1;
        else if (previousCount < int.MaxValue)
            savedCounts[index] = previousCount + 1;

        return new AchievementProgressResult(true, firstCompletion, savedCounts[index]);
    }
}

public struct AchievementProgressResult
{
    public bool Recorded { get; }
    public bool FirstCompletion { get; }
    public int Count { get; }

    public AchievementProgressResult(bool recorded, bool firstCompletion, int count)
    {
        Recorded = recorded;
        FirstCompletion = firstCompletion;
        Count = count;
    }
}
