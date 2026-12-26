using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Moves Shovel cursor and visibility mutations behind a same-object view adapter.
    /// The original Shovel component, inactive Battle parent and child hierarchy remain intact.
    /// </summary>
    public static class ShovelViewPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";

        [MenuItem("Tools/PvZ/Migrate Shovel view ownership")]
        public static void RunBatch()
        {
            MigrateScene();
            ValidateCurrentProject();
            Debug.Log("[ShovelViewPresentationMigration] PASS: Shovel delegates cursor and visibility presentation to its same-object adapter.");
        }

        private static void MigrateScene()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            try
            {
                Shovel shovel = FindSingle<Shovel>(scene);
                RequireIdentity(shovel, 4912, "Shovel");
                RequireIdentity(shovel.gameObject, 44, "Shovel GameObject");
                Transform cursor = shovel.transform.Find("shovel");
                if (cursor == null || cursor.name != "shovel")
                    throw new InvalidOperationException("Shovel's original direct child named 'shovel' is missing.");
                RequireIdentity(cursor, 4111, "Shovel cursor Transform");
                RequireIdentity(cursor.gameObject, 407, "Shovel cursor GameObject");

                ShovelViewAdapter adapter = shovel.GetComponent<ShovelViewAdapter>();
                if (adapter == null)
                    adapter = shovel.gameObject.AddComponent<ShovelViewAdapter>();
                if (adapter.transform != shovel.transform)
                    throw new InvalidOperationException("Shovel view adapter must be attached to the original Shovel GameObject.");

                EditorUtility.SetDirty(adapter);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException("Could not save GameplayUI after adding ShovelViewAdapter.");
            }
            finally
            {
                if (opened && scene.IsValid() && scene.isLoaded && !EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI after adding ShovelViewAdapter.");
            }
        }

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();

            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            Scene previousActiveScene = SceneManager.GetActiveScene();
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved in-memory changes; refusing to close it for Shovel view disk-reopen validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            ValidateLoadedScene(scene);
            if (scene.isDirty)
                throw new InvalidOperationException("Shovel view validation dirtied GameplayUI; refusing to serialize unrelated scene data during a read-only audit.");

            Scene temporaryAnchor = default(Scene);
            if (SceneManager.sceneCount <= 1)
                temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            if (!EditorSceneManager.CloseScene(scene, true))
                throw new IOException("Could not close GameplayUI before Shovel view disk-reopen validation.");
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            ValidateLoadedScene(scene);

            string yaml = File.ReadAllText(ScenePath);
            string shovelObjectBlock = FindYamlBlock(yaml, 1, 44);
            string adapterMeta = File.ReadAllText("Assets/Scripts/05_UI/ShovelViewAdapter.cs.meta");
            Match guidMatch = Regex.Match(adapterMeta, @"(?m)^guid: ([0-9a-f]{32})\r?$");
            if (!guidMatch.Success)
                throw new InvalidOperationException("ShovelViewAdapter script GUID is missing or malformed.");
            string guid = guidMatch.Groups[1].Value;
            Match[] adapterBlocks = Regex.Matches(yaml, @"(?ms)^--- !u!114 &(\d+)\r?\n.*?(?=^--- !u!|\z)")
                .Cast<Match>()
                .Where(match => match.Value.Contains("guid: " + guid + ", type: 3}"))
                .ToArray();
            if (adapterBlocks.Length != 1)
                throw new InvalidOperationException("Disk GameplayUI must contain exactly one ShovelViewAdapter component.");
            long adapterFileId = long.Parse(adapterBlocks[0].Groups[1].Value);
            string cursorTransformBlock = FindYamlBlock(yaml, 224, 4111);
            if (!shovelObjectBlock.Contains("- component: {fileID: " + adapterFileId + "}") ||
                !adapterBlocks[0].Value.Contains("m_GameObject: {fileID: 44}") ||
                Regex.IsMatch(adapterBlocks[0].Value, @"(?m)^  (cursor|shovel):") ||
                !cursorTransformBlock.Contains("m_GameObject: {fileID: 407}") ||
                !cursorTransformBlock.Contains("m_Father: {fileID: 3874}") ||
                !cursorTransformBlock.Contains("m_AnchoredPosition: {x: 4.8, y: 8.3}"))
                throw new InvalidOperationException("Disk Shovel adapter ownership or original cursor hierarchy changed.");

            if (!wasLoaded && !EditorSceneManager.CloseScene(scene, true))
                throw new IOException("Could not restore GameplayUI's original unloaded state after Shovel view validation.");
            if (temporaryAnchor.IsValid() && temporaryAnchor.isLoaded && !EditorSceneManager.CloseScene(temporaryAnchor, true))
                throw new IOException("Could not close the temporary scene used to reopen GameplayUI.");
            if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                EditorSceneManager.SetActiveScene(previousActiveScene);
            else if (wasLoaded && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.SetActiveScene(scene);

            Debug.Log("[ShovelViewPresentationMigration] PASS: original Shovel/cursor identities, inactive startup hierarchy, adapter provider and disk YAML verified.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            if (!typeof(IShovelView).IsAssignableFrom(typeof(ShovelViewAdapter)) ||
                typeof(Shovel).GetField("shovelImg", flags) != null ||
                typeof(Shovel).GetMethod("Start", flags) != null ||
                typeof(ShovelViewAdapter).GetMethod("Awake", flags) != null ||
                typeof(ShovelViewAdapter).GetMethod("OnEnable", flags) != null ||
                typeof(ShovelViewAdapter).GetMethod("OnDisable", flags) != null)
                throw new InvalidOperationException("Shovel controller/view ownership or lifecycle-neutral adapter contract is incomplete.");

            string shovelSource = File.ReadAllText("Assets/Scripts/05_UI/Shovel.cs");
            string adapterSource = File.ReadAllText("Assets/Scripts/05_UI/ShovelViewAdapter.cs");
            string[] requiredDelegations =
            {
                "View?.SetCursorRotation(",
                "View?.ResetCursorPose()",
                "View?.SetCursorScale(",
                "View?.SetCursorPosition(",
                "View?.SetToolVisible(true)",
                "View?.SetToolVisible(false)"
            };
            foreach (string delegation in requiredDelegations)
            {
                if (!shovelSource.Contains(delegation))
                    throw new InvalidOperationException("Shovel no longer delegates required view behavior: " + delegation);
            }
            if (shovelSource.Contains("shovelImg") || shovelSource.Contains("transform.Find(\"shovel\")") ||
                adapterSource.IndexOf("transform.Find(\"shovel\")", StringComparison.Ordinal) < 0 ||
                !adapterSource.Contains("Cursor.localRotation = Quaternion.identity") ||
                !adapterSource.Contains("Cursor.localPosition = Vector3.zero") ||
                !adapterSource.Contains("transform.localScale = visible ? Vector3.one : Vector3.zero") ||
                !shovelSource.Contains("IPointerClickHandler") ||
                !shovelSource.Contains("IPointerEnterHandler") ||
                !shovelSource.Contains("IPointerExitHandler") ||
                !shovelSource.Contains("UIManager.Instance?.BattlePlayerRosterPresentation?.PlayShovelAnimation("))
                throw new InvalidOperationException("Shovel view extraction changed controller input/gameplay ownership or failed to preserve original visual operations.");

            string[] scriptPaths = Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories);
            foreach (string scriptPath in scriptPaths)
            {
                if (scriptPath.EndsWith("Shovel.cs", StringComparison.OrdinalIgnoreCase))
                    continue;
                string source = File.ReadAllText(scriptPath);
                if (Regex.IsMatch(source, @"\bShovel\s*\.\s*Instance\s*\.\s*shovelImg\b"))
                    throw new InvalidOperationException("An external script still accesses the removed Shovel visual field: " + scriptPath);
            }
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not opened for Shovel view validation.");

            Shovel[] shovels = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Shovel>(true)).ToArray();
            if (shovels.Length != 1)
                throw new InvalidOperationException("Expected exactly one Shovel component in GameplayUI; found " + shovels.Length + ".");
            Shovel shovel = shovels[0];
            ShovelViewAdapter adapter = shovel.GetComponent<ShovelViewAdapter>();
            Transform cursor = shovel.transform.Find("shovel");
            if (LocalFileId(shovel) != 4912 || LocalFileId(shovel.gameObject) != 44 ||
                adapter == null || adapter.transform != shovel.transform || !adapter.enabled ||
                cursor == null || LocalFileId(cursor) != 4111 || LocalFileId(cursor.gameObject) != 407 ||
                shovel.gameObject.name != "Shovel" || !shovel.gameObject.activeSelf || shovel.gameObject.activeInHierarchy ||
                shovel.transform.localScale != new Vector3(0f, 1f, 1f) ||
                cursor.localScale != Vector3.one)
                throw new InvalidOperationException("Original Shovel component, cursor identities, transforms or inactive startup hierarchy changed.");

            MonoBehaviour[] providers = shovel.GetComponents<MonoBehaviour>()
                .Where(component => component is IShovelView).ToArray();
            if (providers.Length != 1 || providers[0] != adapter)
                throw new InvalidOperationException("Original Shovel GameObject must have exactly one IShovelView provider.");
        }

        private static T FindSingle<T>(Scene scene) where T : Component
        {
            T[] matches = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
            if (matches.Length != 1)
                throw new InvalidOperationException("Expected exactly one " + typeof(T).Name + " in GameplayUI; found " + matches.Length + ".");
            return matches[0];
        }

        private static void RequireIdentity(UnityEngine.Object target, long expectedFileId, string label)
        {
            if (target == null || LocalFileId(target) != expectedFileId)
                throw new InvalidOperationException(label + " identity changed; expected fileID " + expectedFileId + ".");
        }

        private static long LocalFileId(UnityEngine.Object target)
        {
            string[] parts = GlobalObjectId.GetGlobalObjectIdSlow(target).ToString().Split('-');
            if (parts.Length < 3 || !long.TryParse(parts[parts.Length - 2], out long fileId))
                throw new InvalidOperationException("Could not resolve stable scene fileID for " + target.name + ".");
            return fileId;
        }

        private static string FindYamlBlock(string yaml, int classId, long fileId)
        {
            Match match = Regex.Match(yaml, @"(?ms)^--- !u!" + classId + @" &" + fileId + @"\r?\n.*?(?=^--- !u!|\z)");
            if (!match.Success)
                throw new InvalidOperationException("Could not find GameplayUI YAML block " + classId + "/" + fileId + ".");
            return match.Value;
        }
    }
}
