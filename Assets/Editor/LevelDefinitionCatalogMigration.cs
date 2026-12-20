using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Removes the former LV2 scene component after its immutable definition-building
    /// responsibility has become a pure catalog. The catalog returns fresh mutable
    /// data graphs, so callers retain their existing ownership of each SubLv instance.
    /// </summary>
    public static class LevelDefinitionCatalogMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayWorld.unity";
        private const string LegacyScriptGuid = "f3a8a91f3eda4edbbe4d6e3fc634acc4";

        [MenuItem("Tools/PvZ/Migrations/Extract LV2 level-definition catalog")]
        public static void RunBatch()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            if (scene.IsValid() && scene.isLoaded)
                throw new InvalidOperationException("Close GameplayWorld before applying the serialized LV2 component extraction.");

            RemoveLegacyComponentFromSceneYaml();
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            try
            {
                GameObject managers = scene.GetRootGameObjects()
                    .SingleOrDefault(root => root != null && root.name == "Managers");
                if (managers == null)
                    throw new InvalidOperationException("GameplayWorld/Managers root was not found.");
                ValidateSceneAndCatalog(scene);
                Debug.Log("[LevelDefinitionCatalogMigration] PASS: LV2 scene component removed; both conveyor definition factories preserve their data contract.");
            }
            finally
            {
                if (scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void RemoveLegacyComponentFromSceneYaml()
        {
            string yaml = File.ReadAllText(ScenePath);
            string reference = "guid: " + LegacyScriptGuid + ", type: 3}";
            if (!yaml.Contains(reference))
                return;

            const string managersHeader = "--- !u!1 &597\n";
            int managersStart = yaml.IndexOf(managersHeader, StringComparison.Ordinal);
            if (managersStart < 0)
                throw new InvalidOperationException("Could not find the exact Managers GameObject block (fileID 597).");
            int managersEnd = yaml.IndexOf("\n--- !u!", managersStart + managersHeader.Length, StringComparison.Ordinal);
            if (managersEnd < 0)
                throw new InvalidOperationException("Managers GameObject block has no following YAML document boundary.");
            string managersBlock = yaml.Substring(managersStart, managersEnd - managersStart);
            if (!managersBlock.Contains("  m_Name: Managers\n"))
                throw new InvalidOperationException("GameObject fileID 597 is no longer the Managers root.");

            int componentHeader = yaml.IndexOf("--- !u!114 &", StringComparison.Ordinal);
            int componentStart = -1;
            int componentFileId = 0;
            while (componentHeader >= 0)
            {
                int lineEnd = yaml.IndexOf('\n', componentHeader);
                if (lineEnd < 0)
                    break;
                string header = yaml.Substring(componentHeader, lineEnd - componentHeader);
                int ampersand = header.LastIndexOf('&');
                if (ampersand >= 0 && int.TryParse(header.Substring(ampersand + 1), out int candidateId))
                {
                    int blockEnd = yaml.IndexOf("\n--- !u!", lineEnd, StringComparison.Ordinal);
                    if (blockEnd < 0)
                        blockEnd = yaml.Length;
                    string candidateBlock = yaml.Substring(componentHeader, blockEnd - componentHeader);
                    if (candidateBlock.Contains(reference))
                    {
                        if (componentStart >= 0)
                            throw new InvalidOperationException("The former LV2 script GUID appears on multiple serialized components.");
                        if (!candidateBlock.Contains("  m_GameObject: {fileID: 597}\n"))
                            throw new InvalidOperationException("The former LV2 component is no longer attached to Managers.");
                        componentStart = componentHeader;
                        componentFileId = candidateId;
                    }
                }
                componentHeader = yaml.IndexOf("\n--- !u!114 &", lineEnd, StringComparison.Ordinal);
                if (componentHeader >= 0)
                    componentHeader++;
            }

            if (componentStart < 0)
                throw new InvalidOperationException("The former LV2 script reference was found but its MonoBehaviour document could not be resolved.");

            string componentReference = "  - component: {fileID: " + componentFileId + "}\n";
            if (managersBlock.Split(new[] { componentReference }, StringSplitOptions.None).Length != 2)
                throw new InvalidOperationException("Managers does not contain exactly one reference to the former LV2 component.");
            managersBlock = managersBlock.Replace(componentReference, string.Empty);

            int componentLineEnd = yaml.IndexOf('\n', componentStart);
            int componentEnd = yaml.IndexOf("\n--- !u!", componentLineEnd, StringComparison.Ordinal);
            if (componentEnd < 0)
                componentEnd = yaml.Length;
            else
                componentEnd++;

            string updated = yaml.Substring(0, managersStart) + managersBlock + yaml.Substring(managersEnd);
            componentStart = updated.IndexOf("--- !u!114 &" + componentFileId + "\n", StringComparison.Ordinal);
            if (componentStart < 0)
                throw new InvalidOperationException("Could not relocate the LV2 component document after updating Managers.");
            componentLineEnd = updated.IndexOf('\n', componentStart);
            componentEnd = updated.IndexOf("\n--- !u!", componentLineEnd, StringComparison.Ordinal);
            if (componentEnd < 0)
                componentEnd = updated.Length;
            else
                componentEnd++;
            updated = updated.Remove(componentStart, componentEnd - componentStart);
            if (updated.Contains(reference) || updated.Contains("{fileID: " + componentFileId + "}"))
                throw new InvalidOperationException("LV2 YAML removal left a serialized reference or orphaned component ID.");

            string temporaryPath = ScenePath + ".level-definition-migration.tmp";
            File.WriteAllText(temporaryPath, updated, new UTF8Encoding(false));
            if (File.ReadAllText(temporaryPath) != updated)
                throw new IOException("Could not verify the temporary GameplayWorld scene after LV2 extraction.");
            File.Replace(temporaryPath, ScenePath, null);
        }

        public static void ValidateCurrentProject()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            try
            {
                ValidateSceneAndCatalog(scene);
            }
            finally
            {
                if (opened && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void ValidateSceneAndCatalog(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayWorld must be loaded for the level-definition catalog audit.");

            GameObject managers = scene.GetRootGameObjects()
                .SingleOrDefault(root => root != null && root.name == "Managers");
            if (managers == null || managers.GetComponentsInChildren<Component>(true).Any(component => component == null))
                throw new InvalidOperationException("GameplayWorld/Managers must exist without missing script components.");

            string sceneYaml = File.ReadAllText(ScenePath);
            if (sceneYaml.Contains("guid: " + LegacyScriptGuid + ", type: 3}"))
                throw new InvalidOperationException("GameplayWorld still serializes the former LV2 component.");

            Type catalogType = typeof(LevelDefinitionCatalog);
            if (!catalogType.IsAbstract || !catalogType.IsSealed ||
                catalogType.GetMethod("GetLvSubs", BindingFlags.Public | BindingFlags.Static) == null ||
                catalogType.GetMethod("GetLvSubs2", BindingFlags.Public | BindingFlags.Static) == null)
                throw new InvalidOperationException("LevelDefinitionCatalog must expose both factories as static methods.");

            var first = LevelDefinitionCatalog.GetLvSubs();
            var second = LevelDefinitionCatalog.GetLvSubs2();
            if (first == null || first.Count != 2 || second == null || second.Count != 2 ||
                first[0] == null || first[1] == null || second[0] == null || second[1] == null ||
                first[0].CardNum != 10 || first[0].CurrBankType != BankType.ConveryorBelt ||
                first[0].GeneralCardPool == null || first[0].GeneralCardPool.Count != 8 ||
                first[0].BigWaveFixedZombie == null || first[0].BigWaveFixedZombie.Count != 5 ||
                first[0].BigWaveNum == null || first[0].BigWaveNum.Count != 1 || first[0].BigWaveNum[0] != 1 ||
                first[0].Weights == null || first[0].Weights.Count != 2 ||
                first[0].ZombieTypes == null || first[0].ZombieTypes.Count != 2 ||
                second[0].BigWaveNum == null || second[0].BigWaveNum.Count != 2 ||
                second[0].BigWaveNum[0] != 1 || second[0].BigWaveNum[1] != 3 ||
                second[1].BigWaveNum == null || second[1].BigWaveNum.Count != 2 ||
                second[1].BigWaveNum[0] != 3 || second[1].BigWaveNum[1] != 5)
                throw new InvalidOperationException("The extracted level-definition catalog changed the legacy conveyor sublevel data.");

            var fresh = LevelDefinitionCatalog.GetLvSubs();
            if (ReferenceEquals(first, fresh) || ReferenceEquals(first[0], fresh[0]) ||
                ReferenceEquals(first[0].GeneralCardPool, fresh[0].GeneralCardPool) ||
                ReferenceEquals(first[0].ZombieTypes[0], fresh[0].ZombieTypes[0]))
                throw new InvalidOperationException("LevelDefinitionCatalog must return a fresh mutable definition graph on every call.");
        }
    }
}
