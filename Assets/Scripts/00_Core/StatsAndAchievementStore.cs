using System.IO;
using SaveClass;
using UnityEngine;

/// <summary>
/// Owns encrypted statistics/achievement file recovery and persistence.
/// GameManager retains profile lifecycle and achievement presentation orchestration.
/// </summary>
public static class StatsAndAchievementStore
{
    public const string StatsSaveFileName = "SAAInfo.config";

    public static StatsAndAcvSave Load(string profileDirectory, string saveRoot, char[] keyChars)
    {
        if (!ProfileStorageService.IsValidProfileDirectory(profileDirectory, saveRoot))
            return new StatsAndAcvSave();

        string canonicalFile = Path.Combine(profileDirectory, StatsSaveFileName);
        string legacyFile = Path.Combine(profileDirectory, FixedInfo.SAAInfo);
        string[] candidates =
        {
            canonicalFile,
            canonicalFile + ".bak",
            legacyFile,
            legacyFile + ".bak"
        };

        for (int i = 0; i < candidates.Length; i++)
        {
            string candidate = candidates[i];
            if (!File.Exists(candidate))
                continue;

            try
            {
                if (!MyTool.TryParseJson<StatsAndAcvSave>(
                    ProfileStorageService.Decrypt(File.ReadAllText(candidate), keyChars),
                    out StatsAndAcvSave stats) ||
                    stats == null)
                {
                    continue;
                }

                if ((stats.OtherStats == null || stats.OtherStats.Count == 0) &&
                    (stats.OverAcvNum == null || stats.OverAcvNum.Count == 0))
                {
                    Debug.LogWarning(
                        "[GameManager] Ignoring empty statistics candidate: " + candidate);
                    continue;
                }

                if (i > 0)
                {
                    Debug.LogWarning(
                        "[GameManager] Recovered statistics from an alternate save file: " + candidate);
                    Save(profileDirectory, saveRoot, stats, keyChars, "Migrated statistics and achievements");
                }

                return stats;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning(
                    "[GameManager] Could not load statistics candidate '" +
                    candidate + "': " + exception.Message);
            }
        }

        return new StatsAndAcvSave();
    }

    public static bool Save(
        string profileDirectory,
        string saveRoot,
        StatsAndAcvSave stats,
        char[] keyChars,
        string context = "Statistics and achievements save")
    {
        if (stats == null ||
            !ProfileStorageService.IsValidProfileDirectory(profileDirectory, saveRoot))
        {
            return false;
        }

        string file = Path.Combine(profileDirectory, StatsSaveFileName);
        string contents = ProfileStorageService.Encrypt(JsonUtility.ToJson(stats), keyChars);
        return ProfileStorageService.TryWriteFile(
            file,
            contents,
            context);
    }
}
