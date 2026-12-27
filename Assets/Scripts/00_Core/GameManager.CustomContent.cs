using System;
using System.Collections.Generic;
using System.IO;
using SaveClass;
using UnityEngine;

public partial class GameManager
{
    private string GetCustomContentPath(string category)
    {
        string root;
        if (LanNetworkSmokeOptions.Current != null)
        {
            root = SavePath;
        }
        else if (IsMobilePlatform || IsWindowsPlayer)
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

    public bool SaveCustomMapFile(CustomMapSave map)
    {
        return CustomContentStore.SaveMap(map, GetCustomContentPath("maps"), keyChars);
    }

    public bool SaveCustomLevelFile(CustomLevelSave level)
    {
        return CustomContentStore.SaveLevel(level, GetCustomContentPath("levels"), keyChars);
    }

    private bool DeleteManagedCustomContentFile(
        string file,
        string category,
        string context)
    {
        return CustomContentStore.DeleteManagedFile(
            file,
            GetCustomContentPath(category),
            FixedInfo.FileExtension,
            context);
    }

    public string GetCustomMapReference(CustomMapSave map)
    {
        return TryGetCustomMapReference(map, out string referencingLevel)
            ? referencingLevel
            : "custom levels could not be verified";
    }

    private bool TryGetCustomMapReference(CustomMapSave map, out string referencingLevel)
    {
        return CustomContentStore.TryFindMapReference(
            map,
            GetCustomContentPath("levels"),
            FixedInfo.FileExtension,
            keyChars,
            out referencingLevel);
    }

    public bool DeleteCustomMapFile(CustomMapSave map)
    {
        return DeleteCustomMapFile(map, out _);
    }

    public bool DeleteCustomMapFile(CustomMapSave map, out string reason)
    {
        reason = string.Empty;
        if (map == null)
        {
            reason = "invalid custom map";
            return false;
        }

        if (!TryGetCustomMapReference(map, out string referencingLevel))
        {
            reason = "custom-level references could not be verified";
            Debug.LogWarning(
                "[GameManager] Cannot delete custom map '" + map.MapName +
                "' because custom-level references could not be verified."
            );
            return false;
        }

        if (!string.IsNullOrEmpty(referencingLevel))
        {
            reason = referencingLevel;
            Debug.LogWarning(
                "[GameManager] Cannot delete custom map '" +
                map.MapName + "' because custom level '" +
                referencingLevel + "' references it."
            );
            return false;
        }

        bool deleted = DeleteManagedCustomContentFile(
            map.SavePath,
            "maps",
            "custom map"
        );
        if (!deleted)
            reason = "custom map file could not be deleted from the managed folder";
        return deleted;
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
        return LoadCustomMapFile(true);
    }

    public List<CustomMapSave> LoadCustomMapFile(bool createDefault)
    {
        return CustomContentStore.LoadMaps(
            GetCustomContentPath("maps"), FixedInfo.FileExtension, keyChars, createDefault, out _);
    }

    public void CreateNewCustomMap()
    {
        if (!CustomContentStore.CreateDefaultMap(
            GetCustomContentPath("maps"), FixedInfo.FileExtension, keyChars))
            Debug.LogError("[GameManager] Could not create a new custom map.");
    }

    public List<CustomLevelSave> LoadCustomLevelFile()
    {
        return LoadCustomLevelFileInternal(true);
    }

    private List<CustomLevelSave> LoadCustomLevelFileInternal(bool createDefault)
    {
        return LoadCustomLevelFileInternal(createDefault, out _);
    }

    private List<CustomLevelSave> LoadCustomLevelFileInternal(bool createDefault, out bool loadComplete)
    {
        return CustomContentStore.LoadLevels(GetCustomContentPath("levels"), FixedInfo.FileExtension, keyChars, createDefault, out loadComplete);
    }

    public void CreateNewCustomLv()
    {
        if (!CustomContentStore.CreateDefaultLevel(
            GetCustomContentPath("levels"), FixedInfo.FileExtension, keyChars))
            Debug.LogError("[GameManager] Could not create a new custom level.");
    }
}
