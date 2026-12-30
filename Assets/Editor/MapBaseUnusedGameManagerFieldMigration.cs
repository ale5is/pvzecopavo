using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Removes dormant MapBase manager references and their null prefab
    /// serializations. Null-dependent legacy behavior is intentionally preserved.
    /// </summary>
    public static class MapBaseUnusedGameManagerFieldMigration
    {
        private sealed class PrefabComponent
        {
            public string Path;
            public long ComponentFileId;
            public long GameObjectFileId;
            public string GameObjectName;
            public string ScriptGuid;
            public string PrefabGuid;
        }

        private static readonly PrefabComponent[] Components =
        {
            new PrefabComponent { Path = "Assets/GameObject/BackYard.prefab", ComponentFileId = 114808113985169905L, GameObjectFileId = 1709254077376921L, GameObjectName = "BackYard", ScriptGuid = "10d581c97de8aac23548e14ec985021f", PrefabGuid = "92ddc716598429945b3a7d16839b75ed" },
            new PrefabComponent { Path = "Assets/GameObject/CustomYard.prefab", ComponentFileId = 114918264173551851L, GameObjectFileId = 1709254077376921L, GameObjectName = "CustomYard", ScriptGuid = "187e8daf4175bf9a3f5a1b462dddff14", PrefabGuid = "52b419d25907c724595c773fc65cf0f7" },
            new PrefabComponent { Path = "Assets/GameObject/FrontSwamp.prefab", ComponentFileId = 114694121525821480L, GameObjectFileId = 1709254077376921L, GameObjectName = "FrontSwamp", ScriptGuid = "6883ee12e1969340529fa431b6d6ed50", PrefabGuid = "2c2266dbd0044744aad44ae9235791c0" },
            new PrefabComponent { Path = "Assets/GameObject/FrontYard.prefab", ComponentFileId = 114672306508523268L, GameObjectFileId = 1709254077376921L, GameObjectName = "FrontYard", ScriptGuid = "c57275d5eeeddb5c5153ef1d4a554897", PrefabGuid = "04f9f215f28946546bb4335fc5aeae11" },
            new PrefabComponent { Path = "Assets/GameObject/Roof.prefab", ComponentFileId = 114313026266067498L, GameObjectFileId = 1709254077376921L, GameObjectName = "Roof", ScriptGuid = "8561d27e44398ad72c520824277a46c1", PrefabGuid = "ede04db33cfbeef4086f7073818a80dc" },
            new PrefabComponent { Path = "Assets/GameObject/BackSwamp.prefab", ComponentFileId = 114642988549198181L, GameObjectFileId = 1709254077376921L, GameObjectName = "BackSwamp", ScriptGuid = "6b394bed7e452ce353a974aa6e14bc55", PrefabGuid = "c20e3e5f8538a4a4a8162d3d0dadcd16" },
            new PrefabComponent { Path = "Assets/GameObject/PvPYard.prefab", ComponentFileId = 114587765826080250L, GameObjectFileId = 1709254077376921L, GameObjectName = "PvPYard", ScriptGuid = "cf5c3ad7d365f5ed70973ae9463f0731", PrefabGuid = "efe5c9ed0692f6d4bbfb21e9f4fafa00" },
        };

        private static readonly string[] RemovedFields = { "gameManager", "skyManager", "lv", "seedBank", "playerManager" };

        [MenuItem("Tools/PvZ/Migrations/Remove dormant MapBase manager references")]
        public static void RunBatch()
        {
            foreach (PrefabComponent component in Components)
                RemoveNullFields(component);

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            ValidateCurrentProject();
            Debug.Log("[MapBaseUnusedGameManagerFieldMigration] PASS: no legacy GameManager or dormant MapBase manager fields/keys remain across all seven GameConf maps; null-derived behavior is preserved.");
        }

        public static void ValidateCurrentProject()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (string fieldName in RemovedFields)
                if (typeof(MapBase).GetField(fieldName, flags) != null)
                    throw new InvalidOperationException("MapBase still declares removed serialized field " + fieldName + ".");

            string gameConf = File.ReadAllText("Assets/Resources/GameConf.asset");

            foreach (PrefabComponent component in Components)
            {
                string yaml = File.ReadAllText(component.Path);
                string block = FindComponentBlock(yaml, component.ComponentFileId);
                if (!block.Contains("guid: " + component.ScriptGuid + ", type: 3}") ||
                    !block.Contains("m_GameObject: {fileID: " + component.GameObjectFileId + "}"))
                    throw new InvalidOperationException("Map prefab component identity or serialized-field cleanup failed: " + component.Path);

                foreach (string fieldName in RemovedFields)
                    if (Regex.IsMatch(block, @"(?m)^  " + Regex.Escape(fieldName) + @":"))
                        throw new InvalidOperationException("Removed MapBase serialized key remains: " + component.Path + ":" + fieldName);

                string prefabName = Path.GetFileNameWithoutExtension(component.Path);
                if (!Regex.IsMatch(gameConf, @"(?m)^  " + Regex.Escape(prefabName) + @": \{fileID: " + component.GameObjectFileId + @", guid: " + component.PrefabGuid + @", type: 2\}\r?$"))
                    throw new InvalidOperationException("GameConf no longer references the expected map prefab identity: " + prefabName);

                string prefabGuid = Regex.Match(File.ReadAllText(component.Path + ".meta"), @"(?m)^guid: ([0-9a-f]+)\r?$").Groups[1].Value;
                if (prefabGuid != component.PrefabGuid)
                    throw new InvalidOperationException("Map prefab asset GUID changed: " + component.Path);

                string gameObjectBlock = FindGameObjectBlock(yaml, component.GameObjectFileId);
                if (!Regex.IsMatch(gameObjectBlock, @"(?m)^  m_Name: " + Regex.Escape(component.GameObjectName) + @"\r?$"))
                    throw new InvalidOperationException("Map prefab root identity changed: " + component.Path);
            }

        }

        private static void RemoveNullFields(PrefabComponent component)
        {
            string yaml = File.ReadAllText(component.Path);
            string block = FindComponentBlock(yaml, component.ComponentFileId);
            if (!block.Contains("guid: " + component.ScriptGuid + ", type: 3}") ||
                !block.Contains("m_GameObject: {fileID: " + component.GameObjectFileId + "}"))
                throw new InvalidOperationException("Refusing to edit a changed map component identity: " + component.Path);

            string updatedBlock = block;
            foreach (string fieldName in RemovedFields)
            {
                string fieldPattern = @"(?m)^  " + Regex.Escape(fieldName) + @": \{fileID: 0\}\r?$";
                MatchCollection fields = Regex.Matches(updatedBlock, fieldPattern);
                if (fields.Count > 1)
                    throw new InvalidOperationException("Expected at most one null " + fieldName + " key in " + component.Path + ".");
                if (fields.Count == 1)
                    updatedBlock = Regex.Replace(updatedBlock, fieldPattern, string.Empty);
            }

            string updated = yaml.Replace(block, updatedBlock);
            if (updated != yaml && RemovedFields.Any(fieldName => Regex.IsMatch(FindComponentBlock(updated, component.ComponentFileId), @"(?m)^  " + Regex.Escape(fieldName) + @":")))
                throw new InvalidOperationException("Could not remove the exact null MapBase manager keys from " + component.Path + ".");
            if (updated == yaml)
                return;

            string temporaryPath = component.Path + ".mapbase-field.tmp";
            File.WriteAllText(temporaryPath, updated, new UTF8Encoding(false));
            if (File.ReadAllText(temporaryPath) != updated)
                throw new IOException("Could not verify temporary prefab after MapBase field removal: " + component.Path);
            File.Replace(temporaryPath, component.Path, null);
            AssetDatabase.ImportAsset(component.Path, ImportAssetOptions.ForceUpdate);
        }

        private static string FindComponentBlock(string yaml, long fileId)
        {
            Match match = Regex.Match(yaml, @"(?ms)^--- !u!114 &" + fileId + @"\r?\n.*?(?=^--- !u!|\z)");
            if (!match.Success)
                throw new InvalidOperationException("Could not find map MonoBehaviour block " + fileId + ".");
            return match.Value;
        }

        private static string FindGameObjectBlock(string yaml, long fileId)
        {
            Match match = Regex.Match(yaml, @"(?ms)^--- !u!1 &" + fileId + @"\r?\n.*?(?=^--- !u!|\z)");
            if (!match.Success)
                throw new InvalidOperationException("Could not find map GameObject block " + fileId + ".");
            return match.Value;
        }
    }
}
