using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using SaveClass;
using StartScene;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public string SavePath;
    public string lastSavePath;
    public bool isOnline;
    public bool isAndroid;
    public string VersionCode = "0.7";
    public string HostName;

    public UserSave LocalPlayerSave;
    public LvSeries CurrLvSeries;
    public StatsAndAcvSave StatsAcvSave;

    private SettingSave currentSetting;

    public static char[] keyChars =
    {
        's', 'm', 'a', 'r', 't', 'f', 'a', 'l', 'c', 'o', 'n'
    };

    public GameConf GameConf { get; private set; }
    public AudioConf AudioConf { get; private set; }

    public StatsManager StatsManager;

    public bool IsStartupReady { get; private set; }
    public float StartupProgress { get; private set; }
    private bool legacyStorageMigrationReady = true;
    private string legacyStorageMigrationError = string.Empty;

    public const string PlayerSaveFileName = "Player.config";
    private const string StatsSaveFileName = "SAAInfo.config";

    private bool TryWriteSaveFile(string path, string contents, string context)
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

    public bool SaveUserProfile(UserSave save, string profileDirectory)
    {
        if (save == null ||
            string.IsNullOrWhiteSpace(save.playerName) ||
            !IsValidProfileDirectory(profileDirectory))
        {
            return false;
        }

        string file = Path.Combine(profileDirectory, PlayerSaveFileName);
        return TryWriteSaveFile(
            file,
            Encrypt(JsonUtility.ToJson(save)),
            "User profile"
        );
    }

    public bool TryReadUserProfile(string profileDirectory, out UserSave save)
    {
        save = null;
        if (!IsValidProfileDirectory(profileDirectory))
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
                if (!MyTool.TryParseJson<UserSave>(
                    Decrypt(File.ReadAllText(candidate)),
                    out var parsed) ||
                    parsed == null)
                {
                    continue;
                }

                // An empty JSON object is syntactically valid but is not a
                // usable profile. Skip it so a backup/legacy candidate can
                // recover the real profile instead of loading blank defaults.
                if (string.IsNullOrWhiteSpace(parsed.playerName))
                {
                    Debug.LogWarning(
                        "[GameManager] Ignoring profile candidate without a player name: " +
                        candidate
                    );
                    continue;
                }

                save = parsed;
                if (i > 0)
                {
                    Debug.LogWarning(
                        "[GameManager] Recovered profile '" +
                        profileDirectory + "' from alternate save file: " +
                        candidate
                    );
                }

                // Migrate legacy profiles and backup recoveries to the canonical
                // filename without deleting the original until the new write succeeds.
                if (i >= 2 || i == 1)
                {
                    if (SaveUserProfile(parsed, profileDirectory))
                    {
                        Debug.Log(
                            "[GameManager] Migrated profile to " +
                            PlayerSaveFileName + ": " + profileDirectory
                        );
                    }
                }

                return true;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning(
                    "[GameManager] Could not read profile candidate '" +
                    candidate + "': " + exception.Message
                );
            }
        }

        return false;
    }

    public bool IsManagedProfileDirectory(string profileDirectory)
    {
        return IsValidProfileDirectory(profileDirectory);
    }

    public bool IsCurrentProfileDirectory(string profileDirectory)
    {
        if (string.IsNullOrWhiteSpace(lastSavePath) ||
            !IsValidProfileDirectory(profileDirectory))
        {
            return false;
        }

        try
        {
            string currentPath = Path.GetFullPath(lastSavePath)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string candidatePath = Path.GetFullPath(profileDirectory)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            System.StringComparison comparison =
                Path.DirectorySeparatorChar == '\\'
                    ? System.StringComparison.OrdinalIgnoreCase
                    : System.StringComparison.Ordinal;

            return string.Equals(currentPath, candidatePath, comparison);
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("[GameManager] Could not compare active profile path: " + exception.Message);
            return false;
        }
    }

    public bool isServer =>
        isOnline &&
        Unity.Netcode.NetworkManager.Singleton != null &&
        Unity.Netcode.NetworkManager.Singleton.IsServer;

    public bool isClient =>
        isOnline &&
        Unity.Netcode.NetworkManager.Singleton != null &&
        Unity.Netcode.NetworkManager.Singleton.IsClient &&
        !Unity.Netcode.NetworkManager.Singleton.IsServer;

    public MapStoneBase SelectedStone =>
        SelectMap.Instance != null
            ? SelectMap.Instance.SelectedStone
            : null;

    private bool IsMobilePlatform =>
        Application.platform == RuntimePlatform.Android ||
        Application.platform == RuntimePlatform.IPhonePlayer;

    private bool IsWindowsPlayer =>
        Application.platform == RuntimePlatform.WindowsPlayer;

    private string SaveRootPath
    {
        get
        {
            if (IsMobilePlatform || IsWindowsPlayer)
            {
                return Path.Combine(
                    Application.persistentDataPath,
                    "saves"
                );
            }

            DirectoryInfo directory =
                Directory.GetParent(Application.dataPath);

            string root = directory != null
                ? directory.FullName
                : Application.persistentDataPath;

            return Path.Combine(root, "saves");
        }
    }

    private string GetCustomContentPath(string category)
    {
        string root;
        if (IsMobilePlatform || IsWindowsPlayer)
        {
            root = Application.persistentDataPath;
        }
        else
        {
            DirectoryInfo directory = Directory.GetParent(Application.dataPath);
            root = directory != null
                ? directory.FullName
                : Application.persistentDataPath;
        }

        return Path.Combine(root, "custom", category);
    }

    private string GetLegacyWindowsInstallRoot()
    {
        DirectoryInfo directory = Directory.GetParent(Application.dataPath);
        return directory != null ? directory.FullName : string.Empty;
    }

    private static bool FilesAreIdentical(string leftPath, string rightPath)
    {
        FileInfo leftInfo = new FileInfo(leftPath);
        FileInfo rightInfo = new FileInfo(rightPath);
        if (!leftInfo.Exists || !rightInfo.Exists || leftInfo.Length != rightInfo.Length)
            return false;

        using (FileStream left = File.OpenRead(leftPath))
        using (FileStream right = File.OpenRead(rightPath))
        {
            byte[] leftBuffer = new byte[81920];
            byte[] rightBuffer = new byte[81920];
            while (true)
            {
                int leftRead = left.Read(leftBuffer, 0, leftBuffer.Length);
                int rightRead = right.Read(rightBuffer, 0, rightBuffer.Length);
                if (leftRead != rightRead)
                    return false;
                if (leftRead == 0)
                    return true;
                for (int i = 0; i < leftRead; i++)
                {
                    if (leftBuffer[i] != rightBuffer[i])
                        return false;
                }
            }
        }
    }

    private bool RecordLegacyMigrationConflict(string source, string preservedCopy)
    {
        try
        {
            string manifest = Path.Combine(
                Application.persistentDataPath,
                "legacy-migration-conflicts.txt");

            string suffix = "\t" + source + "\t" + preservedCopy;
            if (File.Exists(manifest))
            {
                string[] existingEntries = File.ReadAllLines(manifest);
                for (int i = 0; i < existingEntries.Length; i++)
                {
                    if (existingEntries[i].EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }

            File.AppendAllText(
                manifest,
                DateTime.UtcNow.ToString("O") + "\t" + source + "\t" + preservedCopy + "\n");
            return true;
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("[GameManager] Could not record legacy migration conflict: " + exception.Message);
            return false;
        }
    }

    private void CopyLegacyFilePreservingConflicts(string source, string destination)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        if (!File.Exists(destination))
        {
            CopyLegacyFileAtomically(source, destination);
            return;
        }

        if (FilesAreIdentical(source, destination))
            return;

        string conflictCopy = destination + ".legacy-conflict";
        int suffix = 1;
        while (File.Exists(conflictCopy) && !FilesAreIdentical(source, conflictCopy))
        {
            conflictCopy = destination + ".legacy-conflict-" + suffix;
            suffix++;
        }

        if (!File.Exists(conflictCopy))
            CopyLegacyFileAtomically(source, conflictCopy);
        if (!RecordLegacyMigrationConflict(source, conflictCopy))
            throw new IOException("Conflict data was copied, but its recovery manifest could not be written.");
        Debug.LogWarning(
            "[GameManager] Existing destination differs; legacy data was preserved separately at '" +
            conflictCopy + "'. The original file remains untouched.");
    }

    private void CopyLegacyFileAtomically(string source, string destination)
    {
        // A unique same-directory temporary avoids deleting or truncating an
        // orphan left by a previous interrupted migration attempt.
        string temporaryPath = destination + ".legacy-migration-" +
            Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (FileStream input = File.OpenRead(source))
            using (FileStream output = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None))
            {
                input.CopyTo(output);
                output.Flush(true);
            }

            if (!FilesAreIdentical(source, temporaryPath))
                throw new IOException("Copied legacy file failed byte-for-byte verification.");

            if (File.Exists(destination))
            {
                if (FilesAreIdentical(source, destination))
                {
                    File.Delete(temporaryPath);
                    return;
                }

                throw new IOException("Destination appeared during migration and contains different data.");
            }

            File.Move(temporaryPath, destination);
            if (!FilesAreIdentical(source, destination))
                throw new IOException("Final legacy copy failed byte-for-byte verification.");
        }
        catch
        {
            try
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
            catch (System.Exception cleanupException)
            {
                Debug.LogWarning(
                    "[GameManager] Could not remove interrupted migration temp '" +
                    temporaryPath + "': " + cleanupException.Message);
            }
            throw;
        }
    }

    private bool CopyLegacyDirectoryPreservingConflicts(string sourceDirectory, string destinationDirectory)
    {
        if (!Directory.Exists(sourceDirectory))
            return true;

        DirectoryInfo sourceInfo = new DirectoryInfo(sourceDirectory);
        if ((sourceInfo.Attributes & FileAttributes.ReparsePoint) != 0)
        {
            Debug.LogError(
                "[GameManager] Refusing to follow a legacy directory junction/symlink: " +
                sourceDirectory);
            return false;
        }

        if (Directory.Exists(destinationDirectory) &&
            (new DirectoryInfo(destinationDirectory).Attributes & FileAttributes.ReparsePoint) != 0)
        {
            Debug.LogError(
                "[GameManager] Refusing to migrate into a destination junction/symlink: " +
                destinationDirectory);
            return false;
        }

        Directory.CreateDirectory(destinationDirectory);
        string[] files;
        string[] directories;
        try
        {
            files = Directory.GetFiles(sourceDirectory);
            directories = Directory.GetDirectories(sourceDirectory);
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning(
                "[GameManager] Could not enumerate legacy data directory '" +
                sourceDirectory + "': " + exception.Message);
            return false;
        }

        bool complete = true;

        foreach (string sourceFile in files)
        {
            string destinationFile = Path.Combine(
                destinationDirectory,
                Path.GetFileName(sourceFile));
            try
            {
                if ((File.GetAttributes(sourceFile) & FileAttributes.ReparsePoint) != 0)
                {
                    Debug.LogError(
                        "[GameManager] Refusing to follow a legacy file symlink: " +
                        sourceFile);
                    complete = false;
                    continue;
                }

                CopyLegacyFilePreservingConflicts(sourceFile, destinationFile);
            }
            catch (System.Exception exception)
            {
                complete = false;
                Debug.LogError(
                    "[GameManager] Legacy save migration could not copy '" +
                    sourceFile + "': " + exception.Message +
                    ". The original file was not modified.");
            }
        }

        foreach (string sourceChild in directories)
        {
            if (!CopyLegacyDirectoryPreservingConflicts(
                sourceChild,
                Path.Combine(destinationDirectory, Path.GetFileName(sourceChild))))
            {
                complete = false;
            }
        }

        return complete;
    }

    private void MigrateLegacyWindowsStorage()
    {
        if (!IsWindowsPlayer)
            return;

        string legacyRoot = GetLegacyWindowsInstallRoot();
        if (string.IsNullOrWhiteSpace(legacyRoot))
            return;

        string legacySaves = Path.Combine(legacyRoot, "saves");
        string legacyCustom = Path.Combine(legacyRoot, "custom");
        if (!Directory.Exists(legacySaves) && !Directory.Exists(legacyCustom))
            return;

        try
        {
            string persistentRoot = Path.GetFullPath(Application.persistentDataPath);
            string normalizedLegacyRoot = Path.GetFullPath(legacyRoot);
            if (string.Equals(
                normalizedLegacyRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                persistentRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                System.StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            Directory.CreateDirectory(persistentRoot);
            if ((File.GetAttributes(persistentRoot) & FileAttributes.ReparsePoint) != 0)
            {
                throw new IOException(
                    "Refusing to migrate into a persistent-data root that is a junction/symlink: " +
                    persistentRoot);
            }
            // One exclusive lock prevents two game processes from interleaving
            // copies/conflict names. The lock file itself is intentionally kept.
            using (new FileStream(
                Path.Combine(persistentRoot, ".legacy-migration.lock"),
                FileMode.OpenOrCreate,
                FileAccess.ReadWrite,
                FileShare.None))
            {
                bool complete = true;

                // Copy, never move or delete. Include .bak/.tmp and all custom files so
                // an interrupted migration can be retried without losing legacy data.
                complete &= CopyLegacyDirectoryPreservingConflicts(
                    legacySaves,
                    Path.Combine(persistentRoot, "saves"));

                complete &= CopyLegacyDirectoryPreservingConflicts(
                    legacyCustom,
                    Path.Combine(persistentRoot, "custom"));

                if (!complete)
                {
                    legacyStorageMigrationReady = false;
                    legacyStorageMigrationError =
                        "La migración de saves/custom quedó incompleta. Los originales siguen intactos; revisa el log y reintenta tras corregir permisos o enlaces.";
                    File.WriteAllText(
                        Path.Combine(persistentRoot, "legacy-migration-incomplete.txt"),
                        DateTime.UtcNow.ToString("O") + Environment.NewLine +
                        legacyStorageMigrationError + Environment.NewLine);
                    string completedMarker = Path.Combine(persistentRoot, "legacy-migration-complete.txt");
                    if (File.Exists(completedMarker))
                        File.Delete(completedMarker);
                }
                else
                {
                    File.WriteAllText(
                        Path.Combine(persistentRoot, "legacy-migration-complete.txt"),
                        DateTime.UtcNow.ToString("O") + Environment.NewLine +
                        "saves/custom copied and verified; legacy originals retained." + Environment.NewLine);
                }
            }
        }
        catch (System.Exception exception)
        {
            legacyStorageMigrationReady = false;
            legacyStorageMigrationError = exception.Message;
            Debug.LogError("[GameManager] Could not initialize legacy Windows storage migration; source files remain untouched: " + exception.Message);
        }
    }

    private string ResolveSavedProfilePath(string savedPath)
    {
        if (IsValidProfileDirectory(savedPath))
            return Path.GetFullPath(savedPath);

        if (!IsWindowsPlayer || string.IsNullOrWhiteSpace(savedPath))
            return string.Empty;

        try
        {
            string fullPath = Path.GetFullPath(savedPath);
            string parent = Path.GetDirectoryName(fullPath);
            string legacyRoot = GetLegacyWindowsInstallRoot();
            if (string.IsNullOrWhiteSpace(parent) || string.IsNullOrWhiteSpace(legacyRoot))
                return string.Empty;

            string legacySaveRoot = Path.GetFullPath(Path.Combine(legacyRoot, "saves"));
            string normalizedParent = Path.GetFullPath(parent);
            if (!string.Equals(
                normalizedParent.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                legacySaveRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                System.StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            string migratedProfile = Path.Combine(SavePath, Path.GetFileName(fullPath));
            return IsValidProfileDirectory(migratedProfile)
                ? Path.GetFullPath(migratedProfile)
                : string.Empty;
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("[GameManager] Could not map legacy profile path: " + exception.Message);
            return string.Empty;
        }
    }

    public static string Encrypt(string data)
    {
        if (string.IsNullOrEmpty(data))
            return data;

        char[] chars = data.ToCharArray();

        for (int i = 0; i < chars.Length; i++)
        {
            chars[i] =
                (char)(chars[i] ^
                keyChars[i % keyChars.Length]);
        }

        return new string(chars);
    }

    public static string Decrypt(string data)
    {
        return Encrypt(data);
    }

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        MigrateLegacyWindowsStorage();
        SavePath = SaveRootPath;

        isAndroid =
            Application.platform == RuntimePlatform.Android;

        DontDestroyOnLoad(gameObject);

        GameConf =
            Resources.Load<GameConf>("GameConf");

        AudioConf =
            Resources.Load<AudioConf>("AudioConf");

        if (GameConf == null)
            Debug.LogError("[GameManager] Resources/GameConf is missing. Gameplay prefab creation will be unavailable.");
        if (AudioConf == null)
            Debug.LogWarning("[GameManager] Resources/AudioConf is missing. Audio configuration will use component defaults.");

        IsStartupReady = false;
        StartupProgress = 0f;
    }

    private void Start()
    {
        StartCoroutine(InitializeStartup());
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (!pauseStatus || string.IsNullOrEmpty(lastSavePath))
            return;

        SaveUserInfo();
        SaveSAInfo();
        SaveSetting();
    }

    private void OnApplicationQuit()
    {
        if (string.IsNullOrEmpty(lastSavePath))
            return;

        SaveUserInfo();
        SaveSAInfo();
        SaveSetting();
    }

    private IEnumerator InitializeStartup()
    {
        StartupProgress = 0.05f;

        if (!legacyStorageMigrationReady)
        {
            Debug.LogError(
                "[GameManager] Startup blocked to avoid creating/using an incomplete save root. " +
                legacyStorageMigrationError);
            StartupProgress = 1f;
            yield break;
        }

        try
        {
            LoadSetting();
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "[GameManager] Startup settings load failed: " +
                exception.Message
            );
        }

        StartupProgress = 0.15f;

        bool loaded = false;
        try
        {
            loaded = TryLoadLastSave();
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "[GameManager] Last profile load failed: " +
                exception.Message
            );
        }

        StartupProgress = 0.45f;

        if (!loaded)
        {
            try
            {
                loaded = TryLoadFirstAvailableSave();
            }
            catch (System.Exception exception)
            {
                Debug.LogError(
                    "[GameManager] Profile discovery failed: " +
                    exception.Message
                );
            }
        }

        StartupProgress = 0.60f;

        if (!loaded)
        {
            try
            {
                PrepareEmptySaveState();
            }
            catch (System.Exception exception)
            {
                Debug.LogError(
                    "[GameManager] Empty profile initialization failed: " +
                    exception.Message
                );

                LocalPlayerSave = null;
                CurrLvSeries = null;
                StatsAcvSave = new StatsAndAcvSave();
                lastSavePath = "";
            }

            StartupProgress = 1f;
            IsStartupReady = true;

            yield return null;

            if (ChooseSave.Instance != null &&
                ChooseSave.Instance.AddUser != null)
            {
                ChooseSave.Instance.AddUser.Display(false);
            }

            yield break;
        }

        yield return null;

        try
        {
            FirstLoadLvSeries();
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "[GameManager] Initial level-series selection failed: " +
                exception.Message
            );
        }

        StartupProgress = 0.75f;

        yield return null;

        try
        {
            LoadStatsAndAchievements();
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "[GameManager] Statistics/achievement initialization failed: " +
                exception.Message
            );

            StatsAcvSave = new StatsAndAcvSave();
        }

        StartupProgress = 0.95f;

        IsStartupReady = true;

        yield return null;

        SaveUserInfo();

        if (StatsManager.Instance != null)
        {
            StatsManager.Instance.AddStatsNum(
                StatsEnum.GameOpenNum
            );
        }

        yield return null;

        SaveSAInfo();

        StartupProgress = 1f;
    }

    private bool TryLoadSaveFile(
        string file,
        string directory)
    {
        if (!TryReadUserProfile(directory, out var save))
            return false;

        LoadSaveInternal(save, directory, true);
        return LocalPlayerSave != null;
    }

    private bool TryLoadLastSave()
    {
        if (!IsValidProfileDirectory(lastSavePath))
            return false;

        string file =
            Path.Combine(
                lastSavePath,
                PlayerSaveFileName
            );

        return TryLoadSaveFile(file, lastSavePath);
    }

    private bool TryLoadFirstAvailableSave()
    {
        lastSavePath = "";

        if (!Directory.Exists(SavePath))
        {
            try
            {
                Directory.CreateDirectory(SavePath);
            }
            catch (System.Exception exception)
            {
                Debug.LogError("[GameManager] Could not create save directory '" + SavePath + "': " + exception.Message);
                return false;
            }
            return false;
        }

        DirectoryInfo[] directories;

        try
        {
            directories =
                new DirectoryInfo(SavePath).GetDirectories();
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "[GameManager] Could not enumerate save directories '" +
                SavePath + "': " + exception.Message);
            return false;
        }

        for (int i = 0; i < directories.Length; i++)
        {
            DirectoryInfo directory =
                directories[i];

            string file =
                Path.Combine(
                    directory.FullName,
                    PlayerSaveFileName
                );

            if (TryLoadSaveFile(file, directory.FullName))
                return true;
        }

        return false;
    }

    private void PrepareEmptySaveState()
    {
        LocalPlayerSave = null;
        CurrLvSeries = null;
        StatsAcvSave = new StatsAndAcvSave();
        lastSavePath = "";

        if (StatsManager.Instance != null)
        {
            StatsManager.Instance.LoadStatsSave();
        }

        if (AcvmentManager.Instance != null)
        {
            AcvmentManager.Instance.LoadAcvSave();
        }
    }

    private void LoadStatsAndAchievements()
    {
        // A profile switch must never inherit the previous player's statistics.
        StatsAcvSave = new StatsAndAcvSave();

        if (!IsValidProfileDirectory(lastSavePath))
        {
            StatsAcvSave =
                new StatsAndAcvSave();

            if (StatsManager.Instance != null)
            {
                StatsManager.Instance.LoadStatsSave();
            }

            if (AcvmentManager.Instance != null)
            {
                AcvmentManager.Instance.LoadAcvSave();
            }

            return;
        }

        string file =
            Path.Combine(
                lastSavePath,
                StatsSaveFileName
            );

        string legacyFile = Path.Combine(
            lastSavePath,
            FixedInfo.SAAInfo
        );
        string[] statsCandidates =
        {
            file,
            file + ".bak",
            legacyFile,
            legacyFile + ".bak"
        };

        for (int i = 0; i < statsCandidates.Length; i++)
        {
            string candidate = statsCandidates[i];
            if (!File.Exists(candidate))
                continue;

            try
            {
                if (MyTool.TryParseJson<StatsAndAcvSave>(
                    Decrypt(File.ReadAllText(candidate)),
                    out var stats) &&
                    stats != null)
                {
                    if ((stats.OtherStats == null || stats.OtherStats.Count == 0) &&
                        (stats.OverAcvNum == null || stats.OverAcvNum.Count == 0))
                    {
                        Debug.LogWarning(
                            "[GameManager] Ignoring empty statistics candidate: " +
                            candidate
                        );
                        continue;
                    }

                    StatsAcvSave = stats;

                    if (i > 0)
                    {
                        Debug.LogWarning(
                            "[GameManager] Recovered statistics from an alternate save file: " +
                            candidate);
                    }

                    if (i >= 2 || i == 1)
                    {
                        TryWriteSaveFile(
                            file,
                            Encrypt(JsonUtility.ToJson(StatsAcvSave)),
                            "Migrated statistics and achievements"
                        );
                    }

                    break;
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning(
                    "[GameManager] Could not load statistics candidate '" +
                    candidate + "': " + exception.Message);
            }
        }

        if (StatsAcvSave == null)
        {
            StatsAcvSave =
                new StatsAndAcvSave();
        }

        if (StatsManager.Instance != null)
        {
            StatsManager.Instance.LoadStatsSave();
        }

        if (AcvmentManager.Instance != null)
        {
            AcvmentManager.Instance.LoadAcvSave();
        }

        if (LocalPlayerSave != null &&
            LocalPlayerSave.UnlockedPlants != null &&
            LocalPlayerSave.UnlockedPlants.Count >= 49 &&
            AcvmentManager.Instance != null)
        {
            AcvmentManager.Instance.GetAchievement(
                Acvname.Plant49
            );
        }
    }

    private void FirstLoadLvSeries()
    {
        if (LocalPlayerSave == null)
            return;

        if (SelectMap.Instance == null ||
            SelectMap.Instance.Stones == null ||
            SelectMap.Instance.Stones.Count == 0)
        {
            return;
        }

        int series =
            LocalPlayerSave.LastAdventureId / 10000;

        if (series > 0 &&
            series <= SelectMap.Instance.Stones.Count)
        {
            SelectMap.Instance.Stones[
                series - 1
            ].SelectThis();

            LoadLvInfo(series);
        }
        else
        {
            SelectMap.Instance.Stones[0].SelectThis();
            LoadLvInfo(1);
        }

        if (LevelSelector.Instance != null)
        {
            LevelSelector.Instance.LoadLastLv();
        }
    }

    public void LoadSave(
        UserSave save,
        string path)
    {
        if (save == null ||
            string.IsNullOrWhiteSpace(save.playerName) ||
            !IsValidProfileDirectory(path))
        {
            Debug.LogWarning(
                "[GameManager] Refusing to load an invalid profile or a profile outside the managed save directory."
            );
            return;
        }

        LoadSaveInternal(
            save,
            Path.GetFullPath(path),
            false
        );
    }

    private void LoadSaveInternal(
        UserSave save,
        string path,
        bool startupLoad)
    {
        if (save == null)
            return;

        if (lastSavePath != path)
        {
            // Flush the outgoing profile while its original save path is still active.
            if (!startupLoad && LocalPlayerSave != null)
            {
                SaveUserInfo();
                SaveSAInfo();
            }

            lastSavePath = path;

            if (!startupLoad)
            {
                SaveSetting();
            }
        }

        LocalPlayerSave = save;

        if (ChatInput.Instance != null)
        {
            ChatInput.Instance.ResetAllCmd();
        }

        if (LocalPlayerSave.UnlockedPlants == null)
        {
            LocalPlayerSave.UnlockedPlants =
                new List<PlantType>();
        }

        if (!LocalPlayerSave.UnlockedPlants.Contains(
                PlantType.PeaShooter))
        {
            LocalPlayerSave.UnlockedPlants.Add(
                PlantType.PeaShooter
            );
        }

        if (!LocalPlayerSave.UnlockedPlants.Contains(
                PlantType.SunFlower))
        {
            LocalPlayerSave.UnlockedPlants.Add(
                PlantType.SunFlower
            );
        }

        if (LocalPlayerSave.CardSlotNum < 6)
        {
            LocalPlayerSave.CardSlotNum = 6;
        }

        if (LocalPlayerSave.LastAdventureId <= 10000)
        {
            LocalPlayerSave.LastAdventureId = 10001;
        }

        if (LocalPlayerSave.LastMiniGameId <= 11000)
        {
            LocalPlayerSave.LastMiniGameId = 11001;
        }

        if (LocalPlayerSave.LastPuzzleId <= 12000)
        {
            LocalPlayerSave.LastPuzzleId = 12001;
        }

        if (LocalPlayerSave.MoreOptions == null)
        {
            LocalPlayerSave.MoreOptions =
                new List<bool>();
        }

        while (LocalPlayerSave.MoreOptions.Count < 10)
        {
            LocalPlayerSave.MoreOptions.Add(false);
        }

        if (LocalPlayerSave.LastSelectedCard == null)
        {
            LocalPlayerSave.LastSelectedCard = new List<CardType>();
        }

        if (LocalPlayerSave.SpItems == null)
        {
            LocalPlayerSave.SpItems = new List<SpItem>();
        }

        if (LocalPlayerSave.QuickChat == null)
        {
            LocalPlayerSave.QuickChat =
                new List<string>();
        }

        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.ReadSave(
                LocalPlayerSave.MoneyNum
            );
        }

        if (StartSceneManager.Instance != null &&
            StartSceneManager.Instance.changeUser != null &&
            StartSceneManager.Instance.changeUser.NameText != null)
        {
            StartSceneManager.Instance.changeUser.NameText.text =
                LocalPlayerSave.playerName + "!";
        }

        if (UIManager.Instance != null &&
            UIManager.Instance.SetPanel != null)
        {
            UIManager.Instance.SetPanel.MoreOptionRead(
                LocalPlayerSave.MoreOptions,
                LocalPlayerSave.OpenQuickChat,
                LocalPlayerSave.QuickChat
            );
        }

        if (SeedBank.Instance != null)
        {
            SeedBank.Instance.LastSelectCard =
                LocalPlayerSave.LastSelectedCard;
        }

        if (StartSceneManager.Instance != null)
        {
            StartSceneManager.Instance.LoadStartScence(false);
        }

        if (!startupLoad)
        {
            SaveUserInfo();

            FirstLoadLvSeries();

            LoadStatsAndAchievements();
        }
    }

    public void SaveUserInfo()
    {
        if (LocalPlayerSave == null ||
            !IsValidProfileDirectory(lastSavePath))
        {
            return;
        }

        if (PlayerManager.Instance != null)
        {
            LocalPlayerSave.MoneyNum =
                PlayerManager.Instance.Money;
        }

        LocalPlayerSave.VersionCode =
            VersionCode;

        if (LocalPlayerSave.MoreOptions == null)
        {
            LocalPlayerSave.MoreOptions = new List<bool>();
        }

        // Preserve saved values for managers that are not loaded in the current
        // scene (for example SeedBank/SkyManager while the user is in the menu).
        // Clearing and writing false defaults here would silently erase options
        // whenever a save occurs outside the gameplay scene.
        while (LocalPlayerSave.MoreOptions.Count < 5)
        {
            LocalPlayerSave.MoreOptions.Add(false);
        }

        if (GobalLight.Instance != null)
        {
            LocalPlayerSave.MoreOptions[0] =
                GobalLight.Instance.LightingNotDark;
        }

        if (SeedBank.Instance != null)
        {
            LocalPlayerSave.MoreOptions[1] =
                SeedBank.Instance.IsCdDown;

            LocalPlayerSave.LastSelectedCard =
                SeedBank.Instance.LastSelectCard != null
                    ? new List<CardType>(SeedBank.Instance.LastSelectCard)
                    : new List<CardType>();
        }

        if (PlayerManager.Instance != null)
        {
            LocalPlayerSave.MoreOptions[2] =
                PlayerManager.Instance.NormalSunUp;
            LocalPlayerSave.MoreOptions[3] =
                PlayerManager.Instance.GetSunUp;
        }

        if (SkyManager.Instance != null)
        {
            LocalPlayerSave.MoreOptions[4] =
                SkyManager.Instance.SlowSunAutoCollect;
        }

        if (UIManager.Instance != null &&
            UIManager.Instance.SetPanel != null)
        {
            LocalPlayerSave.OpenQuickChat =
                UIManager.Instance.SetPanel.OpenQuickChat;

            if (LocalPlayerSave.QuickChat == null)
            {
                LocalPlayerSave.QuickChat =
                    new List<string>();
            }

            LocalPlayerSave.QuickChat.Clear();

            if (UIManager.Instance.SetPanel.QuickChat1 != null)
            {
                LocalPlayerSave.QuickChat.Add(
                    UIManager.Instance.SetPanel.QuickChat1.text
                );
            }

            if (UIManager.Instance.SetPanel.QuickChat2 != null)
            {
                LocalPlayerSave.QuickChat.Add(
                    UIManager.Instance.SetPanel.QuickChat2.text
                );
            }
        }

        if (string.IsNullOrEmpty(lastSavePath))
            return;

        string file =
            Path.Combine(
                lastSavePath,
                PlayerSaveFileName
            );

        TryWriteSaveFile(
            file,
            Encrypt(JsonUtility.ToJson(LocalPlayerSave)),
            "Player save"
        );
    }

    public void SaveSAInfo()
    {
        if (StatsAcvSave == null ||
            !IsValidProfileDirectory(lastSavePath))
        {
            return;
        }

        string file =
            Path.Combine(
                lastSavePath,
                StatsSaveFileName
            );

        TryWriteSaveFile(
            file,
            Encrypt(JsonUtility.ToJson(StatsAcvSave)),
            "Statistics and achievements save"
        );
    }

    public void AddNewPlant(
        PlantType plantType)
    {
        if (LocalPlayerSave == null)
            return;

        if (LocalPlayerSave.UnlockedPlants == null)
            LocalPlayerSave.UnlockedPlants = new List<PlantType>();

        if (plantType == PlantType.Nope ||
            plantType == PlantType.MoonTombStone ||
            plantType == PlantType.RepeaterReverse ||
            plantType == PlantType.ExplodeNut ||
            plantType == PlantType.HugeNut ||
            LocalPlayerSave.UnlockedPlants.Contains(
                plantType))
        {
            return;
        }

        LocalPlayerSave.UnlockedPlants.Add(
            plantType
        );

        SaveUserInfo();

        if (LocalPlayerSave.UnlockedPlants.Count >= 49 &&
            AcvmentManager.Instance != null)
        {
            AcvmentManager.Instance.GetAchievement(
                Acvname.Plant49
            );
        }
    }

    public LvSave GetLvSave(int LVid)
    {
        if (CurrLvSeries == null)
            return null;

        int series = LVid / 10000;
        int currentSeries = 0;
        bool hasCurrentSeries = false;

        List<List<LvSave>> allSaveLists = new List<List<LvSave>>
        {
            CurrLvSeries.LvSaves,
            CurrLvSeries.LvSavesMiniGame,
            CurrLvSeries.LvSavesPuzzle
        };

        for (int i = 0; i < allSaveLists.Count && !hasCurrentSeries; i++)
        {
            List<LvSave> saves = allSaveLists[i];
            if (saves == null) continue;

            for (int j = 0; j < saves.Count; j++)
            {
                if (saves[j] == null) continue;
                currentSeries = saves[j].LvId / 10000;
                hasCurrentSeries = true;
                break;
            }
        }

        if (!hasCurrentSeries || series != currentSeries)
            LoadLvInfo(series);

        List<LvSave> targetSaves = GetLvSaves(LVid);
        if (targetSaves == null)
            return null;

        for (int i = 0; i < targetSaves.Count; i++)
        {
            LvSave save = targetSaves[i];
            if (save != null && save.LvId == LVid)
                return save;
        }

        return null;
    }

    public void LoadLvInfo(int SeriesId)
    {
        if (SelectMap.Instance == null ||
            SelectMap.Instance.SelectedStone == null)
        {
            return;
        }

        if (!IsValidProfileDirectory(lastSavePath))
        {
            Debug.LogWarning(
                "[GameManager] Refusing to load level progress outside the managed profile directory."
            );
            return;
        }

        string file =
            Path.Combine(
                lastSavePath,
                "Wsave" + SeriesId + ".config"
            );
        string legacyFile =
            Path.Combine(
                lastSavePath,
                "Wsave" + SeriesId + FixedInfo.FileExtension
            );

        bool loaded = false;
        bool migratedLegacy = false;

        string[] candidates =
        {
            file,
            file + ".bak",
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
                if (MyTool.TryParseJson<LvSeries>(
                    Decrypt(File.ReadAllText(candidate)),
                    out var series) &&
                    series != null)
                {
                    if ((series.LvSaves == null || series.LvSaves.Count == 0) &&
                        (series.LvSavesMiniGame == null || series.LvSavesMiniGame.Count == 0) &&
                        (series.LvSavesPuzzle == null || series.LvSavesPuzzle.Count == 0))
                    {
                        Debug.LogWarning(
                            "[GameManager] Ignoring empty level-progress candidate: " +
                            candidate
                        );
                        continue;
                    }

                    CurrLvSeries = series;
                    loaded = true;
                    migratedLegacy = i >= 2 || i == 1;

                    if (i > 0)
                    {
                        Debug.LogWarning(
                            "[GameManager] Recovered level progress from alternate save file: " +
                            candidate
                        );
                    }

                    break;
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning(
                    "[GameManager] Could not load level progress '" +
                    candidate + "': " + exception.Message
                );
            }
        }

        if (!loaded || CurrLvSeries == null)
        {
            CurrLvSeries = new LvSeries();
        }

        if (CurrLvSeries.LvSaves == null)
        {
            CurrLvSeries.LvSaves =
                new List<LvSave>();
        }

        if (CurrLvSeries.LvSavesMiniGame == null)
        {
            CurrLvSeries.LvSavesMiniGame =
                new List<LvSave>();
        }

        if (CurrLvSeries.LvSavesPuzzle == null)
        {
            CurrLvSeries.LvSavesPuzzle =
                new List<LvSave>();
        }

        int adventure =
            SelectMap.Instance.SelectedStone.AdventureLvNum;

        int miniGame =
            SelectMap.Instance.SelectedStone.MiniGameLvNum;

        int puzzle =
            SelectMap.Instance.SelectedStone.PuzzleLvNum;

        while (CurrLvSeries.LvSaves.Count < adventure)
        {
            CurrLvSeries.LvSaves.Add(
                new LvSave
                {
                    LvId =
                        SeriesId * 10000 +
                        CurrLvSeries.LvSaves.Count + 1
                }
            );
        }

        while (CurrLvSeries.LvSavesMiniGame.Count < miniGame)
        {
            CurrLvSeries.LvSavesMiniGame.Add(
                new LvSave
                {
                    LvId =
                        SeriesId * 11000 +
                        CurrLvSeries.LvSavesMiniGame.Count + 1
                }
            );
        }

        while (CurrLvSeries.LvSavesPuzzle.Count < puzzle)
        {
            CurrLvSeries.LvSavesPuzzle.Add(
                new LvSave
                {
                    LvId =
                        SeriesId * 12000 +
                        CurrLvSeries.LvSavesPuzzle.Count + 1
                }
            );
        }

        while (CurrLvSeries.LvSavesMiniGame.Count > miniGame)
        {
            CurrLvSeries.LvSavesMiniGame.RemoveAt(
                CurrLvSeries.LvSavesMiniGame.Count - 1
            );
        }

        while (CurrLvSeries.LvSavesPuzzle.Count > puzzle)
        {
            CurrLvSeries.LvSavesPuzzle.RemoveAt(
                CurrLvSeries.LvSavesPuzzle.Count - 1
            );
        }

        if (migratedLegacy)
        {
            TryWriteSaveFile(
                file,
                Encrypt(JsonUtility.ToJson(CurrLvSeries)),
                "Migrated level progress"
            );
        }
    }

    public void SaveLvInfo(bool saveCurrLv)
    {
        if (CurrLvSeries == null ||
            LV.Instance == null ||
            !IsValidProfileDirectory(lastSavePath))
        {
            return;
        }

        List<LvSave> saves =
            GetLvSaves(
                LV.Instance.CurrLvId
            );

        if (saves == null ||
            saves.Count == 0)
        {
            return;
        }

        if (saveCurrLv)
        {
            foreach (LvSave save in saves)
            {
                if (save == null || save.LvId != LV.Instance.CurrLvId)
                    continue;

                int passTime = LVManager.Instance != null
                    ? LVManager.Instance.PassTime
                    : 0;

                if (LV.Instance.IsEasy)
                {
                    if (passTime > 10 &&
                        (save.PassTime <= 10 || passTime < save.PassTime))
                    {
                        save.PassTime = passTime;
                    }

                    save.PassNum++;
                }
                else
                {
                    if (passTime > 10 &&
                        (save.HardPTime <= 10 || passTime < save.HardPTime))
                    {
                        save.HardPTime = passTime;
                    }

                    save.HardPNum++;
                }

                break;
            }
        }

        int firstValidIndex = saves.FindIndex(save => save != null);
        if (firstValidIndex < 0)
            return;

        int series =
            saves[firstValidIndex].LvId / 10000;

        string file =
            Path.Combine(
                lastSavePath,
                "Wsave" + series + ".config"
            );

        TryWriteSaveFile(
            file,
            Encrypt(JsonUtility.ToJson(CurrLvSeries)),
            "Level progress save"
        );
    }

    private List<LvSave> GetLvSaves(int lvid)
    {
        int type =
            (lvid % 10000) / 1000;

        if (CurrLvSeries == null)
            return null;

        if (type == 1)
            return CurrLvSeries.LvSavesMiniGame;

        if (type == 2)
            return CurrLvSeries.LvSavesPuzzle;

        return CurrLvSeries.LvSaves;
    }

    private bool IsValidProfileDirectory(string path)
    {
        if (string.IsNullOrWhiteSpace(path) ||
            string.IsNullOrWhiteSpace(SavePath))
        {
            return false;
        }

        try
        {
            string saveRoot = Path.GetFullPath(SavePath)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string profilePath = Path.GetFullPath(path)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string parentPath = Path.GetDirectoryName(profilePath);

            System.StringComparison comparison =
                Path.DirectorySeparatorChar == '\\'
                    ? System.StringComparison.OrdinalIgnoreCase
                    : System.StringComparison.Ordinal;

            // A profile must be a direct child of the managed saves folder.
            // Settings must never redirect profile reads/writes to arbitrary paths.
            return !string.IsNullOrEmpty(parentPath) &&
                string.Equals(
                    parentPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                    saveRoot,
                    comparison
                ) &&
                Directory.Exists(profilePath);
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("[GameManager] Ignoring invalid last-save path: " + exception.Message);
            return false;
        }
    }

    private void LoadSetting()
    {
        string file =
            Path.Combine(
                SavePath,
                FixedInfo.SettingInfoName
            );

        string[] candidates =
        {
            file,
            file + ".bak"
        };

        for (int i = 0; i < candidates.Length; i++)
        {
            string candidate = candidates[i];
            if (!File.Exists(candidate))
                continue;

            try
            {
                string json = File.ReadAllText(candidate);
                if (!MyTool.TryParseJson<SettingSave>(
                    json,
                    out var setting) ||
                    setting == null)
                {
                    continue;
                }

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

                // Empty JSON objects are parseable but cannot represent saved
                // settings. Keep trying the backup instead of accepting defaults.
                if (!hasKnownSetting)
                {
                    Debug.LogWarning(
                        "[GameManager] Ignoring empty settings candidate: " +
                        candidate
                    );
                    continue;
                }

                // Distinguish a missing volume field from an intentional mute.
                setting.bgmVolume =
                    json.IndexOf("\"bgmVolume\"", System.StringComparison.Ordinal) < 0 ||
                    float.IsNaN(setting.bgmVolume) ||
                    float.IsInfinity(setting.bgmVolume)
                        ? 1f
                        : Mathf.Clamp01(setting.bgmVolume);
                setting.soundVolume =
                    json.IndexOf("\"soundVolume\"", System.StringComparison.Ordinal) < 0 ||
                    float.IsNaN(setting.soundVolume) ||
                    float.IsInfinity(setting.soundVolume)
                        ? 1f
                        : Mathf.Clamp01(setting.soundVolume);
                setting.FrameType = Mathf.Clamp(setting.FrameType, 0, 5);

                // Older settings files predate the optional performance preset.
                // Preserve the platform's current quality as their normal profile.
                if (json.IndexOf("\"isMaxPerformance\"", System.StringComparison.Ordinal) < 0)
                    setting.isMaxPerformance = false;

                if (json.IndexOf("\"normalQualityLevel\"", System.StringComparison.Ordinal) < 0)
                    setting.normalQualityLevel = QualitySettings.GetQualityLevel();

                int qualityLevelCount = QualitySettings.names != null
                    ? QualitySettings.names.Length
                    : 0;
                if (qualityLevelCount > 0)
                    setting.normalQualityLevel = Mathf.Clamp(
                        setting.normalQualityLevel,
                        0,
                        qualityLevelCount - 1
                    );

                currentSetting = setting;

                if (i > 0)
                {
                    Debug.LogWarning(
                        "[GameManager] Recovered settings from backup: " +
                        candidate
                    );
                }

                if (UIManager.Instance != null &&
                    UIManager.Instance.SetPanel != null)
                {
                    UIManager.Instance.SetPanel.SaveInit(setting);
                }

                lastSavePath = ResolveSavedProfilePath(setting.lastLoadSavePath);

                if (!string.IsNullOrWhiteSpace(setting.lastLoadSavePath) &&
                    string.IsNullOrEmpty(lastSavePath))
                {
                    Debug.LogWarning("[GameManager] The saved profile path is outside the managed saves directory or no longer exists. Startup will select a valid profile instead.");
                }

                Screen.fullScreen = setting.isFullScreen;
                return;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning(
                    "[GameManager] Could not load settings candidate '" +
                    candidate + "': " + exception.Message
                );
            }
        }
    }

    public void SaveSetting()
    {
        if (string.IsNullOrEmpty(SavePath))
            return;

        var setPanel = UIManager.Instance != null
            ? UIManager.Instance.SetPanel
            : null;

        // Preserve values loaded from disk when a scene-local manager is not
        // alive (for example, saving from the start menu after leaving gameplay).
        SettingSave setting = currentSetting ?? new SettingSave();

        if (AudioManager.Instance != null)
        {
            setting.bgmVolume = AudioManager.Instance.BgmVolume;
            setting.soundVolume = AudioManager.Instance.SoundVolume;
        }
        else if (currentSetting == null)
        {
            setting.bgmVolume = 1f;
            setting.soundVolume = 1f;
        }

        setting.lastLoadSavePath = lastSavePath;
        setting.isFullScreen = Screen.fullScreen;

        if (setPanel != null)
        {
            setting.isF1080P = setPanel.is1080P;
            setting.FrameType = setPanel.FrameType;
            setting.isVsync = setPanel.isVsync;
            setting.isDisFrame = setPanel.isDisFrame;
            setting.isMaxPerformance = setPanel.IsMaxPerformance;
            setting.normalQualityLevel = setPanel.NormalQualityLevel;
        }
        else if (currentSetting == null)
        {
            setting.FrameType = 0;
            setting.isMaxPerformance = false;
            setting.normalQualityLevel = QualitySettings.GetQualityLevel();
        }

        if (SkyManager.Instance != null)
            setting.isRainFog = SkyManager.Instance.isRainFog;

        if (SeedBank.Instance != null)
            setting.isCardSelector = SeedBank.Instance.CardSelector;

        currentSetting = setting;

        TryWriteSaveFile(
            Path.Combine(SavePath, FixedInfo.SettingInfoName),
            JsonUtility.ToJson(setting),
            "Settings"
        );
    }

    private bool IsManagedCustomContentFile(string file, string category)
    {
        if (string.IsNullOrWhiteSpace(file))
            return false;

        try
        {
            string root = Path.GetFullPath(GetCustomContentPath(category))
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string fullPath = Path.GetFullPath(file);
            string parent = Path.GetDirectoryName(fullPath);

            System.StringComparison comparison =
                Path.DirectorySeparatorChar == '\\'
                    ? System.StringComparison.OrdinalIgnoreCase
                    : System.StringComparison.Ordinal;

            return !string.IsNullOrEmpty(parent) &&
                string.Equals(
                    parent.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                    root,
                    comparison
                ) &&
                string.Equals(Path.GetExtension(fullPath), ".config", System.StringComparison.OrdinalIgnoreCase);
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("[GameManager] Invalid custom-content save path: " + exception.Message);
            return false;
        }
    }

    public bool SaveCustomMapFile(CustomMapSave map)
    {
        if (map == null || !IsManagedCustomContentFile(map.SavePath, "maps"))
            return false;

        return TryWriteSaveFile(
            map.SavePath,
            Encrypt(JsonUtility.ToJson(map)),
            "Custom map"
        );
    }

    public bool SaveCustomLevelFile(CustomLevelSave level)
    {
        if (level == null || !IsManagedCustomContentFile(level.SavePath, "levels"))
            return false;

        return TryWriteSaveFile(
            level.SavePath,
            Encrypt(JsonUtility.ToJson(level)),
            "Custom level"
        );
    }

    private bool DeleteManagedCustomContentFile(
        string file,
        string category,
        string context)
    {
        if (!IsManagedCustomContentFile(file, category))
            return false;

        string legacyFile = Path.ChangeExtension(
            file,
            FixedInfo.FileExtension
        );
        // Remove backups first and the canonical file last. If deletion fails,
        // at least one primary copy remains available for recovery.
        string[] candidates =
        {
            file + ".bak",
            legacyFile + ".bak",
            legacyFile,
            file
        };

        try
        {
            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(candidates[i]))
                    File.Delete(candidates[i]);
            }

            return true;
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "[GameManager] Could not delete " + context +
                " '" + file + "': " + exception.Message
            );
            return false;
        }
    }

    public string GetCustomMapReference(CustomMapSave map)
    {
        if (map == null || string.IsNullOrWhiteSpace(map.SavePath))
            return string.Empty;

        string mapFileName = Path.GetFileName(map.SavePath);
        if (string.IsNullOrEmpty(mapFileName))
            return string.Empty;

        List<CustomLevelSave> levels = LoadCustomLevelFileInternal(false);
        if (levels == null)
            return string.Empty;

        for (int i = 0; i < levels.Count; i++)
        {
            CustomLevelSave level = levels[i];
            if (level == null ||
                level.mapTypes == null ||
                level.customMapFiles == null)
            {
                continue;
            }

            for (int slot = 0; slot < level.mapTypes.Count; slot++)
            {
                if (level.mapTypes[slot] != MapType.CustomYard)
                    continue;

                string referencedFile =
                    level.customMapFiles != null &&
                    slot < level.customMapFiles.Count
                        ? Path.GetFileName(level.customMapFiles[slot])
                        : string.Empty;

                // Legacy levels did not store the selected custom-map filename.
                // Treat an unresolved custom-map slot conservatively: until the
                // level is opened and saved with an explicit reference, any map
                // could be the one it depends on, so do not allow deletion.
                if (string.IsNullOrWhiteSpace(referencedFile) ||
                    string.Equals(
                        referencedFile,
                        mapFileName,
                        System.StringComparison.OrdinalIgnoreCase
                    ))
                {
                    return string.IsNullOrWhiteSpace(level.LvName)
                        ? "a custom level"
                        : level.LvName;
                }
            }
        }

        return string.Empty;
    }

    public bool DeleteCustomMapFile(CustomMapSave map)
    {
        if (map == null)
            return false;

        string referencingLevel = GetCustomMapReference(map);
        if (!string.IsNullOrEmpty(referencingLevel))
        {
            Debug.LogWarning(
                "[GameManager] Cannot delete custom map '" +
                map.MapName + "' because custom level '" +
                referencingLevel + "' references it."
            );
            return false;
        }

        return DeleteManagedCustomContentFile(
            map.SavePath,
            "maps",
            "custom map"
        );
    }

    public bool DeleteCustomLevelFile(CustomLevelSave level)
    {
        return level != null &&
            DeleteManagedCustomContentFile(
                level.SavePath,
                "levels",
                "custom level"
            );
    }

    public List<CustomMapSave> LoadCustomMapFile()
    {
        return LoadCustomMapFileInternal(true);
    }

    public List<CustomMapSave> LoadCustomMapFile(bool createDefault)
    {
        return LoadCustomMapFileInternal(createDefault);
    }

    private List<CustomMapSave> LoadCustomMapFileInternal(bool createDefault)
    {
        List<CustomMapSave> list =
            new List<CustomMapSave>();

        string path =
            GetCustomContentPath("maps");

        string[] files;
        try
        {
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);

            List<string> discoveredFiles =
                new List<string>(Directory.GetFiles(path, "*.config"));
            discoveredFiles.AddRange(
                Directory.GetFiles(path, "*.config.bak")
            );
            discoveredFiles.AddRange(
                Directory.GetFiles(path, "*" + FixedInfo.FileExtension)
            );
            discoveredFiles.AddRange(
                Directory.GetFiles(path, "*" + FixedInfo.FileExtension + ".bak")
            );
            files = discoveredFiles.ToArray();
        }
        catch (System.Exception exception)
        {
            Debug.LogError("[GameManager] Could not enumerate custom maps in '" + path + "': " + exception.Message);
            return list;
        }

        HashSet<string> loadedCanonicalPaths =
            new HashSet<string>();

        foreach (string file in files)
        {
            if (!File.Exists(file))
                continue;

            bool isBackupFile = file.EndsWith(
                ".bak",
                System.StringComparison.OrdinalIgnoreCase
            );
            string sourcePath = isBackupFile
                ? file.Substring(0, file.Length - ".bak".Length)
                : file;
            bool isLegacyFile = sourcePath.EndsWith(
                FixedInfo.FileExtension,
                System.StringComparison.OrdinalIgnoreCase
            );
            string canonicalPath = isLegacyFile
                ? Path.ChangeExtension(sourcePath, ".config")
                : sourcePath;

            // Prefer a valid canonical file; a corrupt current file can recover from backup or legacy data.
            if ((isBackupFile || isLegacyFile) &&
                loadedCanonicalPaths.Contains(canonicalPath))
            {
                continue;
            }

            try
            {
                if (MyTool.TryParseJson<CustomMapSave>(
                    Decrypt(File.ReadAllText(file)),
                    out var map) && map != null)
                {
                    // A JSON object with no map fields is parseable but cannot
                    // represent a usable map. Skip it so backup/legacy files
                    // remain eligible for recovery.
                    if (map.HorizontalNum <= 0 || map.VerticalNum <= 0)
                    {
                        Debug.LogWarning(
                            "[GameManager] Ignoring custom map candidate with invalid dimensions: " +
                            file
                        );
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(map.MapName))
                        map.MapName = Path.GetFileNameWithoutExtension(canonicalPath);

                    if (map.tileTypes == null)
                        map.tileTypes = new List<TileType>();

                    map.SavePath = canonicalPath;
                    loadedCanonicalPaths.Add(canonicalPath);

                    if (isLegacyFile || isBackupFile)
                    {
                        SaveCustomMapFile(map);
                        Debug.Log(
                            "[GameManager] Recovered custom map from " +
                            (isLegacyFile
                                ? (isBackupFile ? "legacy backup: " : "legacy file: ")
                                : "backup file: ") +
                            Path.GetFileName(file)
                        );
                    }

                    list.Add(map);
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("[GameManager] Skipping unreadable custom map '" + file + "': " + exception.Message);
            }
        }

        if (list.Count == 0 && createDefault)
        {
            try
            {
                CreateNewCustomMap();
                return LoadCustomMapFileInternal(false);
            }
            catch (System.Exception exception)
            {
                Debug.LogError("[GameManager] Could not create the default custom map: " + exception.Message);
            }
        }

        return list;
    }

    public void CreateNewCustomMap()
    {
        string path =
            GetCustomContentPath("maps");

        try
        {
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "[GameManager] Could not create the custom maps directory: " +
                exception.Message
            );
            return;
        }

        CustomMapSave map =
            new CustomMapSave
            {
                MapBrief =
                    "Un nuevo mapa personalizado",

                mapType =
                    MapType.CustomYard,

                VerticalNum = 5,
                HorizontalNum = 9,
                MapName = "newmap"
            };

        for (int i = 0; i < 45; i++)
        {
            map.tileTypes.Add(
                TileType.Grass
            );
        }

        int n = 0;
        string name = map.MapName;

        while (File.Exists(Path.Combine(path, name + ".config")) ||
            File.Exists(Path.Combine(path, name + ".config.bak")) ||
            File.Exists(Path.Combine(path, name + FixedInfo.FileExtension)) ||
            File.Exists(Path.Combine(path, name + FixedInfo.FileExtension + ".bak")))
        {
            n++;
            name = "newmap" + n;
        }
        map.MapName = name;

        TryWriteSaveFile(
            Path.Combine(path, name + ".config"),
            Encrypt(JsonUtility.ToJson(map)),
            "Default custom map"
        );
    }

    public List<CustomLevelSave> LoadCustomLevelFile()
    {
        return LoadCustomLevelFileInternal(true);
    }

    private List<CustomLevelSave> LoadCustomLevelFileInternal(bool createDefault)
    {
        List<CustomLevelSave> list =
            new List<CustomLevelSave>();

        string path =
            GetCustomContentPath("levels");

        string[] files;
        try
        {
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);

            List<string> discoveredFiles =
                new List<string>(Directory.GetFiles(path, "*.config"));
            discoveredFiles.AddRange(
                Directory.GetFiles(path, "*.config.bak")
            );
            discoveredFiles.AddRange(
                Directory.GetFiles(path, "*" + FixedInfo.FileExtension)
            );
            discoveredFiles.AddRange(
                Directory.GetFiles(path, "*" + FixedInfo.FileExtension + ".bak")
            );
            files = discoveredFiles.ToArray();
        }
        catch (System.Exception exception)
        {
            Debug.LogError("[GameManager] Could not enumerate custom levels in '" + path + "': " + exception.Message);
            return list;
        }

        HashSet<string> loadedCanonicalPaths =
            new HashSet<string>();

        foreach (string file in files)
        {
            if (!File.Exists(file))
                continue;

            bool isBackupFile = file.EndsWith(
                ".bak",
                System.StringComparison.OrdinalIgnoreCase
            );
            string sourcePath = isBackupFile
                ? file.Substring(0, file.Length - ".bak".Length)
                : file;
            bool isLegacyFile = sourcePath.EndsWith(
                FixedInfo.FileExtension,
                System.StringComparison.OrdinalIgnoreCase
            );
            string canonicalPath = isLegacyFile
                ? Path.ChangeExtension(sourcePath, ".config")
                : sourcePath;

            // Prefer a valid canonical file; a corrupt current file can recover from backup or legacy data.
            if ((isBackupFile || isLegacyFile) &&
                loadedCanonicalPaths.Contains(canonicalPath))
            {
                continue;
            }

            try
            {
                if (MyTool.TryParseJson<CustomLevelSave>(
                    Decrypt(File.ReadAllText(file)),
                    out var level) && level != null)
                {
                    // Do not let an empty JSON object mask a recoverable backup.
                    if (string.IsNullOrWhiteSpace(level.LvName) &&
                        (level.mapTypes == null || level.mapTypes.Count == 0))
                    {
                        Debug.LogWarning(
                            "[GameManager] Ignoring empty custom level candidate: " +
                            file
                        );
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(level.LvName))
                        level.LvName = Path.GetFileNameWithoutExtension(canonicalPath);

                    if (level.mapTypes == null)
                        level.mapTypes = new List<MapType>();

                    level.SavePath = canonicalPath;
                    loadedCanonicalPaths.Add(canonicalPath);

                    if (isLegacyFile || isBackupFile)
                    {
                        SaveCustomLevelFile(level);
                        Debug.Log(
                            "[GameManager] Recovered custom level from " +
                            (isLegacyFile
                                ? (isBackupFile ? "legacy backup: " : "legacy file: ")
                                : "backup file: ") +
                            Path.GetFileName(file)
                        );
                    }

                    list.Add(level);
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("[GameManager] Skipping unreadable custom level '" + file + "': " + exception.Message);
            }
        }

        if (list.Count == 0 && createDefault)
        {
            try
            {
                CreateNewCustomLv();
                return LoadCustomLevelFileInternal(false);
            }
            catch (System.Exception exception)
            {
                Debug.LogError("[GameManager] Could not create the default custom level: " + exception.Message);
            }
        }

        return list;
    }

    public void CreateNewCustomLv()
    {
        string path =
            GetCustomContentPath("levels");

        try
        {
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "[GameManager] Could not create the custom levels directory: " +
                exception.Message
            );
            return;
        }

        CustomLevelSave level =
            new CustomLevelSave
            {
                LvBrief =
                    "Un nuevo nivel personalizado",

                lVType =
                    LVType.Normal,

                series =
                    MapSeries.Yard,

                mapTypes =
                    new List<MapType>
                    {
                        MapType.FrontYard
                    },

                customMapFiles = new List<string>
                {
                    string.Empty
                },

                LvName = "newlv"
            };

        int n = 0;
        string name = level.LvName;

        while (File.Exists(Path.Combine(path, name + ".config")) ||
            File.Exists(Path.Combine(path, name + ".config.bak")) ||
            File.Exists(Path.Combine(path, name + FixedInfo.FileExtension)) ||
            File.Exists(Path.Combine(path, name + FixedInfo.FileExtension + ".bak")))
        {
            n++;
            name = "newlv" + n;
        }
        level.LvName = name;

        TryWriteSaveFile(
            Path.Combine(path, name + ".config"),
            Encrypt(JsonUtility.ToJson(level)),
            "Default custom level"
        );
    }
}
