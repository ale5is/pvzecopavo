using System.IO;
using SaveClass;
using UnityEngine;

/// <summary>
/// Loads, normalizes and persists the settings data contract without applying
/// presentation or runtime platform changes. GameManager remains the facade.
/// </summary>
public static class GameSettingsStore
{
    public static bool TryLoad(
        string file,
        int currentQualityLevel,
        int qualityLevelCount,
        out SettingSave setting,
        out string loadedFromPath)
    {
        setting = null;
        loadedFromPath = string.Empty;
        if (string.IsNullOrWhiteSpace(file))
            return false;

        string[] candidates = { file, file + ".bak" };

        for (int i = 0; i < candidates.Length; i++)
        {
            string candidate = candidates[i];
            if (!File.Exists(candidate))
                continue;

            try
            {
                string json = File.ReadAllText(candidate);
                if (!MyTool.TryParseJson<SettingSave>(json, out SettingSave parsed) || parsed == null)
                    continue;

                bool hasKnownSetting =
                    json.IndexOf("\"lastLoadSavePath\"", System.StringComparison.Ordinal) >= 0 ||
                    json.IndexOf("\"bgmVolume\"", System.StringComparison.Ordinal) >= 0 ||
                    json.IndexOf("\"soundVolume\"", System.StringComparison.Ordinal) >= 0 ||
                    json.IndexOf("\"isFullScreen\"", System.StringComparison.Ordinal) >= 0 ||
                    json.IndexOf("\"isF1080P\"", System.StringComparison.Ordinal) >= 0 ||
                    json.IndexOf("\"FrameType\"", System.StringComparison.Ordinal) >= 0 ||
                    json.IndexOf("\"isDisFrame\"", System.StringComparison.Ordinal) >= 0 ||
                    json.IndexOf("\"isVsync\"", System.StringComparison.Ordinal) >= 0 ||
                    json.IndexOf("\"isRainFog\"", System.StringComparison.Ordinal) >= 0 ||
                    json.IndexOf("\"isCardSelector\"", System.StringComparison.Ordinal) >= 0 ||
                    json.IndexOf("\"isMaxPerformance\"", System.StringComparison.Ordinal) >= 0 ||
                    json.IndexOf("\"normalQualityLevel\"", System.StringComparison.Ordinal) >= 0;

                if (!hasKnownSetting)
                {
                    Debug.LogWarning("[GameManager] Ignoring empty settings candidate: " + candidate);
                    continue;
                }

                parsed.bgmVolume = NormalizeVolume(json, "bgmVolume", parsed.bgmVolume);
                parsed.soundVolume = NormalizeVolume(json, "soundVolume", parsed.soundVolume);
                parsed.FrameType = Mathf.Clamp(parsed.FrameType, 0, 5);

                if (json.IndexOf("\"isMaxPerformance\"", System.StringComparison.Ordinal) < 0)
                    parsed.isMaxPerformance = false;
                if (json.IndexOf("\"normalQualityLevel\"", System.StringComparison.Ordinal) < 0)
                    parsed.normalQualityLevel = currentQualityLevel;
                if (qualityLevelCount > 0)
                    parsed.normalQualityLevel = Mathf.Clamp(parsed.normalQualityLevel, 0, qualityLevelCount - 1);

                setting = parsed;
                loadedFromPath = candidate;
                return true;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("[GameManager] Could not load settings candidate '" + candidate + "': " + exception.Message);
            }
        }

        return false;
    }

    public static bool Save(string file, SettingSave setting)
    {
        if (string.IsNullOrWhiteSpace(file) || setting == null)
            return false;

        return ProfileStorageService.TryWriteFile(file, JsonUtility.ToJson(setting), "Settings");
    }

    private static float NormalizeVolume(string json, string fieldName, float value)
    {
        if (json.IndexOf("\"" + fieldName + "\"", System.StringComparison.Ordinal) < 0 ||
            float.IsNaN(value) || float.IsInfinity(value))
        {
            return 1f;
        }

        return Mathf.Clamp01(value);
    }
}
