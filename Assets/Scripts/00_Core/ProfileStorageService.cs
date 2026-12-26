using System.IO;
using SaveClass;
using UnityEngine;

/// <summary>
/// Owns profile-file validation, encryption and durable file operations.
/// GameManager remains the compatibility facade for profile selection and lifecycle.
/// </summary>
public static class ProfileStorageService
{
    public const string PlayerSaveFileName = "Player.config";

    public static bool TryWriteFile(string path, string contents, string context)
    {
        try
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            string temporaryPath = path + ".tmp";
            File.WriteAllText(temporaryPath, contents);

            if (File.Exists(path))
            {
                string backupPath = path + ".bak";
                try
                {
                    File.Replace(temporaryPath, path, backupPath);
                }
                catch (System.Exception)
                {
                    if (!File.Exists(temporaryPath))
                        throw;

                    File.Copy(path, backupPath, true);
                    File.Delete(path);
                    File.Move(temporaryPath, path);
                }

                try
                {
                    if (File.Exists(backupPath))
                        File.Delete(backupPath);
                }
                catch (System.Exception cleanupException)
                {
                    Debug.LogWarning("[GameManager] Could not remove save backup '" + backupPath + "': " + cleanupException.Message);
                }
            }
            else
            {
                File.Move(temporaryPath, path);
            }

            return true;
        }
        catch (System.Exception exception)
        {
            try
            {
                string backupPath = path + ".bak";
                if (!File.Exists(path) && File.Exists(backupPath))
                    File.Move(backupPath, path);

                string temporaryPath = path + ".tmp";
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
            catch (System.Exception recoveryException)
            {
                Debug.LogError("[GameManager] Save recovery also failed for '" + path + "': " + recoveryException.Message);
            }

            Debug.LogError("[GameManager] " + context + " could not be saved to '" + path + "': " + exception.Message);
            return false;
        }
    }

    public static bool SaveUserProfile(UserSave save, string profileDirectory, string saveRoot, char[] keyChars)
    {
        if (save == null ||
            string.IsNullOrWhiteSpace(save.playerName) ||
            !IsValidProfileDirectory(profileDirectory, saveRoot))
        {
            return false;
        }

        string file = Path.Combine(profileDirectory, PlayerSaveFileName);
        return TryWriteFile(file, Encrypt(JsonUtility.ToJson(save), keyChars), "User profile");
    }

    public static bool TryReadUserProfile(string profileDirectory, string saveRoot, char[] keyChars, out UserSave save)
    {
        save = null;
        if (!IsValidProfileDirectory(profileDirectory, saveRoot))
            return false;

        string canonicalFile = Path.Combine(profileDirectory, PlayerSaveFileName);
        string legacyFile = Path.Combine(profileDirectory, FixedInfo.PlayerInfoName);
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
                if (!MyTool.TryParseJson<UserSave>(Decrypt(File.ReadAllText(candidate), keyChars), out var parsed) ||
                    parsed == null)
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(parsed.playerName))
                {
                    Debug.LogWarning("[GameManager] Ignoring profile candidate without a player name: " + candidate);
                    continue;
                }

                save = parsed;
                if (i > 0)
                {
                    Debug.LogWarning("[GameManager] Recovered profile '" + profileDirectory + "' from alternate save file: " + candidate);
                    if (SaveUserProfile(parsed, profileDirectory, saveRoot, keyChars))
                    {
                        Debug.Log("[GameManager] Migrated profile to " + PlayerSaveFileName + ": " + profileDirectory);
                    }
                }

                return true;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("[GameManager] Could not read profile candidate '" + candidate + "': " + exception.Message);
            }
        }

        return false;
    }

    public static bool IsValidProfileDirectory(string path, string saveRoot)
    {
        if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(saveRoot))
            return false;

        try
        {
            string normalizedRoot = Path.GetFullPath(saveRoot)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string profilePath = Path.GetFullPath(path)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string parentPath = Path.GetDirectoryName(profilePath);
            System.StringComparison comparison = Path.DirectorySeparatorChar == '\\'
                ? System.StringComparison.OrdinalIgnoreCase
                : System.StringComparison.Ordinal;

            return !string.IsNullOrEmpty(parentPath) &&
                string.Equals(parentPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), normalizedRoot, comparison) &&
                Directory.Exists(profilePath);
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("[GameManager] Ignoring invalid last-save path: " + exception.Message);
            return false;
        }
    }

    public static bool IsCurrentProfileDirectory(string currentPath, string candidatePath, string saveRoot)
    {
        if (string.IsNullOrWhiteSpace(currentPath) || !IsValidProfileDirectory(candidatePath, saveRoot))
            return false;

        try
        {
            string normalizedCurrent = Path.GetFullPath(currentPath)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string normalizedCandidate = Path.GetFullPath(candidatePath)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            System.StringComparison comparison = Path.DirectorySeparatorChar == '\\'
                ? System.StringComparison.OrdinalIgnoreCase
                : System.StringComparison.Ordinal;
            return string.Equals(normalizedCurrent, normalizedCandidate, comparison);
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("[GameManager] Could not compare active profile path: " + exception.Message);
            return false;
        }
    }

    public static string ResolveSavedProfilePath(
        string savedPath,
        bool isWindowsPlayer,
        string legacyInstallRoot,
        string saveRoot)
    {
        if (IsValidProfileDirectory(savedPath, saveRoot))
            return Path.GetFullPath(savedPath);

        if (!isWindowsPlayer || string.IsNullOrWhiteSpace(savedPath))
            return string.Empty;

        try
        {
            string fullPath = Path.GetFullPath(savedPath);
            string parent = Path.GetDirectoryName(fullPath);
            if (string.IsNullOrWhiteSpace(parent) || string.IsNullOrWhiteSpace(legacyInstallRoot))
                return string.Empty;

            string legacySaveRoot = Path.GetFullPath(Path.Combine(legacyInstallRoot, "saves"));
            string normalizedParent = Path.GetFullPath(parent);
            if (!string.Equals(
                normalizedParent.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                legacySaveRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                System.StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            string migratedProfile = Path.Combine(saveRoot, Path.GetFileName(fullPath));
            return IsValidProfileDirectory(migratedProfile, saveRoot)
                ? Path.GetFullPath(migratedProfile)
                : string.Empty;
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("[GameManager] Could not map legacy profile path: " + exception.Message);
            return string.Empty;
        }
    }

    public static string Encrypt(string data, char[] keyChars)
    {
        if (string.IsNullOrEmpty(data))
            return data;

        char[] chars = data.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            chars[i] = (char)(chars[i] ^ keyChars[i % keyChars.Length]);
        return new string(chars);
    }

    public static string Decrypt(string data, char[] keyChars)
    {
        return Encrypt(data, keyChars);
    }
}
