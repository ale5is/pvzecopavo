using System.Collections.Generic;

/// <summary>Owns the randomized, non-repeating row selection policy for map zombie spawns.</summary>
public static class MapSpawnLinePolicy
{
    public static int GetRandomLine(
        int lineCount,
        int spawnCode,
        ref List<int> remainingLines,
        IList<int> spawnLimitLines)
    {
        if (lineCount <= 0)
            return -1;

        int attempts = 0;
        while (attempts < lineCount)
        {
            if (remainingLines == null)
                remainingLines = new List<int>();

            if (remainingLines.Count == 0)
            {
                for (int i = 0; i < lineCount; i++)
                    remainingLines.Add(i);

                // Use the same legacy extension and forward Fisher-Yates order.
                remainingLines.Shuffle();
            }

            if (remainingLines.Count == 0)
                return -1;

            int candidate = remainingLines[0];
            remainingLines.RemoveAt(0);

            if (spawnCode != 1 ||
                spawnLimitLines == null ||
                !spawnLimitLines.Contains(candidate))
            {
                return candidate;
            }

            attempts++;
        }

        // Every line is excluded by the active spawn rule.
        return -1;
    }
}
