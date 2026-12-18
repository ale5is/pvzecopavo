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
    /// Moves the three battle-entry view references from UIManager to an active Canvas adapter.
    /// The adapter deliberately retains the Shovel reference while its parent is inactive.
    /// </summary>
    public static class BattleEntryPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";

        [MenuItem("Tools/PvZ/Migrate battle-entry presentation ownership")]
        public static void RunBatch()
        {
            MigrateScene();
            ValidateCurrentProject();
            Debug.Log("[BattleEntryPresentationMigration] PASS: UIManager delegates battle-entry preparation to the active Canvas adapter; original Shovel, Glove and CreatePanel bindings are preserved.");
        }

        private static void MigrateScene()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            try
            {
                GameObject canvas = FindSingleRoot(scene, "Canvas");
                UIManager manager = canvas.GetComponent<UIManager>();
                Shovel shovel = FindSingle<Shovel>(scene);
                Glove glove = FindSingle<Glove>(scene);
                CreatePanel createPanel = FindSingle<CreatePanel>(scene);
                RequireIdentity(manager, 5764, "UIManager");
                RequireIdentity(shovel, 4912, "Shovel");
                RequireIdentity(glove, 5019, "Glove");
                RequireIdentity(createPanel, 5274, "CreatePanel");

                BattleEntryPresentationAdapter adapter = canvas.GetComponent<BattleEntryPresentationAdapter>();
                if (adapter == null)
                    adapter = canvas.AddComponent<BattleEntryPresentationAdapter>();

                SerializedObject serialized = new SerializedObject(adapter);
                SetExactReference(serialized, "shovel", shovel);
                SetExactReference(serialized, "glove", glove);
                SetExactReference(serialized, "createPanel", createPanel);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(adapter);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException("Could not save GameplayUI after adding the battle-entry adapter.");
            }
            finally
            {
                if (opened && scene.IsValid() && scene.isLoaded && !EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI after applying the battle-entry adapter.");
            }
        }

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();

            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            Scene previousActiveScene = SceneManager.GetActiveScene();
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            ValidateLoadedScene(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save GameplayUI while validating the battle-entry presentation migration.");

            Scene temporaryAnchor = default(Scene);
            if (SceneManager.sceneCount <= 1)
                temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            if (!EditorSceneManager.CloseScene(scene, true))
                throw new IOException("Could not close GameplayUI before the battle-entry disk-reopen validation.");
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            ValidateLoadedScene(scene);

            string yaml = File.ReadAllText(ScenePath);
            string managerBlock = FindYamlBlock(yaml, 114, 5764);
            BattleEntryPresentationAdapter adapter = FindSingle<BattleEntryPresentationAdapter>(scene);
            long adapterFileId = LocalFileId(adapter);
            string adapterBlock = FindYamlBlock(yaml, 114, adapterFileId);
            string canvasObjectBlock = FindYamlBlock(yaml, 1, 914);
            if (Regex.IsMatch(managerBlock, @"(?m)^  (shovel|glove|createPanel):") ||
                !Regex.IsMatch(adapterBlock, @"(?m)^  shovel: \{fileID: 4912\}$") ||
                !Regex.IsMatch(adapterBlock, @"(?m)^  glove: \{fileID: 5019\}$") ||
                !Regex.IsMatch(adapterBlock, @"(?m)^  createPanel: \{fileID: 5274\}$") ||
                !canvasObjectBlock.Contains("- component: {fileID: " + adapterFileId + "}") ||
                Regex.Matches(yaml, @"(?m)^  (shovel|glove|createPanel):").Count != 3)
                throw new InvalidOperationException("Saved/reopened GameplayUI must move only the three battle-entry bindings to the active Canvas adapter.");

            if (!wasLoaded && !EditorSceneManager.CloseScene(scene, true))
                throw new IOException("Could not restore GameplayUI's original unloaded state after battle-entry validation.");
            if (temporaryAnchor.IsValid() && temporaryAnchor.isLoaded && !EditorSceneManager.CloseScene(temporaryAnchor, true))
                throw new IOException("Could not close the temporary scene used to reopen GameplayUI.");
            if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                EditorSceneManager.SetActiveScene(previousActiveScene);
            else if (wasLoaded && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.SetActiveScene(scene);

            Debug.Log("[BattleEntryPresentationMigration] PASS: exact Canvas provider, Shovel/Glove/CreatePanel bindings and saved scene identities verified.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            if (!typeof(IBattleEntryPresentation).IsAssignableFrom(typeof(BattleEntryPresentationAdapter)) ||
                typeof(UIManager).GetField("shovel", flags) != null ||
                typeof(UIManager).GetField("glove", flags) != null ||
                typeof(UIManager).GetField("createPanel", flags) != null)
                throw new InvalidOperationException("Battle-entry contract/adapter assignment or UIManager serialized-field removal is incomplete.");

            string managerSource = File.ReadAllText("Assets/Scripts/00_Core/UIManager.cs");
            string adapterSource = File.ReadAllText("Assets/Scripts/05_UI/BattleEntryPresentationAdapter.cs");
            string interfaceSource = File.ReadAllText("Assets/Scripts/00_Core/IBattleEntryPresentation.cs");
            string lvManagerSource = File.ReadAllText("Assets/Scripts/01_Gameplay/World/LVManager.cs");
            if (!interfaceSource.Contains("void OpenBattleUI()") ||
                !managerSource.Contains("GetComponentsInChildren<MonoBehaviour>(true)") ||
                !managerSource.Contains("OfType<IBattleEntryPresentation>()") ||
                !managerSource.Contains("battleEntryPresentationOwner?.OpenBattleUI()"))
                throw new InvalidOperationException("UIManager must discover one inactive-inclusive battle-entry provider and retain its compatibility wrapper.");

            int shovelCall = adapterSource.IndexOf("shovel.LvStart()", StringComparison.Ordinal);
            int gloveCall = adapterSource.IndexOf("glove.LvStart()", StringComparison.Ordinal);
            int createCall = adapterSource.IndexOf("createPanel.BattleUIOpen()", StringComparison.Ordinal);
            if (shovelCall < 0 || gloveCall <= shovelCall || createCall <= gloveCall ||
                !adapterSource.Contains("if (shovel != null)") ||
                !adapterSource.Contains("if (glove != null)") ||
                !adapterSource.Contains("if (createPanel != null)"))
                throw new InvalidOperationException("Battle-entry adapter must preserve the original null guards and Shovel -> Glove -> CreatePanel call order.");

            int openBattleMethod = managerSource.IndexOf("public void OpenBattleUI()", StringComparison.Ordinal);
            int closeBattleMethod = managerSource.IndexOf("public void CloseBattleUI()", openBattleMethod, StringComparison.Ordinal);
            if (openBattleMethod < 0 || closeBattleMethod <= openBattleMethod)
                throw new InvalidOperationException("Could not isolate the UIManager.OpenBattleUI compatibility wrapper.");
            string openBattleBody = managerSource.Substring(openBattleMethod, closeBattleMethod - openBattleMethod);
            int delegation = openBattleBody.IndexOf("battleEntryPresentationOwner?.OpenBattleUI()", StringComparison.Ordinal);
            int quickChat = openBattleBody.IndexOf("QuickChatGroup.SetActive(SetPanel.OpenQuickChat)", StringComparison.Ordinal);
            int battleActivation = openBattleBody.IndexOf("BattleUI.SetActive(true)", StringComparison.Ordinal);
            if (delegation < 0 || quickChat <= delegation || battleActivation <= quickChat ||
                lvManagerSource.Split(new[] { "UIManager.Instance.OpenBattleUI();" }, StringSplitOptions.None).Length - 1 != 2)
                throw new InvalidOperationException("UIManager/OpenBattleUI compatibility order or the two LVManager callsites changed.");

            string[] scriptPaths = Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories);
            Regex removedFieldConsumer = new Regex(@"UIManager\s*\.\s*Instance\s*\.\s*(shovel|glove|createPanel)\b");
            foreach (string scriptPath in scriptPaths)
            {
                if (scriptPath.EndsWith("UIManager.cs", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (removedFieldConsumer.IsMatch(File.ReadAllText(scriptPath)))
                    throw new InvalidOperationException("A script still accesses a removed UIManager battle-entry field: " + scriptPath);
            }
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not opened for battle-entry migration validation.");

            GameObject canvas = FindSingleRoot(scene, "Canvas");
            UIManager manager = canvas.GetComponent<UIManager>();
            BattleEntryPresentationAdapter adapter = canvas.GetComponent<BattleEntryPresentationAdapter>();
            Shovel shovel = FindSingle<Shovel>(scene);
            Glove glove = FindSingle<Glove>(scene);
            CreatePanel createPanel = FindSingle<CreatePanel>(scene);
            if (!canvas.activeSelf || LocalFileId(canvas) != 914 ||
                manager == null || LocalFileId(manager) != 5764 ||
                adapter == null || adapter.transform != canvas.transform || !adapter.enabled || !adapter.gameObject.activeInHierarchy ||
                LocalFileId(adapter) <= 0 ||
                LocalFileId(shovel) != 4912 || LocalFileId(shovel.gameObject) != 44 ||
                LocalFileId(glove) != 5019 || LocalFileId(glove.gameObject) != 158 ||
                LocalFileId(createPanel) != 5274 || LocalFileId(createPanel.gameObject) != 430 ||
                !shovel.gameObject.activeSelf || shovel.gameObject.activeInHierarchy ||
                !glove.gameObject.activeInHierarchy || !createPanel.gameObject.activeInHierarchy ||
                adapter.BoundShovel != shovel || adapter.BoundGlove != glove || adapter.BoundCreatePanel != createPanel)
                throw new InvalidOperationException("Canvas/UIManager/adapter/target identities, Shovel inactive-parent state or adapter references changed.");

            MonoBehaviour[] providers = canvas.GetComponentsInChildren<MonoBehaviour>(true)
                .Where(component => component is IBattleEntryPresentation).ToArray();
            if (providers.Length != 1 || providers[0] != adapter)
                throw new InvalidOperationException("GameplayUI must contain exactly one battle-entry presentation provider under Canvas.");

            SerializedObject managerObject = new SerializedObject(manager);
            if (managerObject.FindProperty("shovel") != null ||
                managerObject.FindProperty("glove") != null ||
                managerObject.FindProperty("createPanel") != null)
                throw new InvalidOperationException("UIManager still exposes one of the removed battle-entry serialized properties.");
        }

        private static void SetExactReference(SerializedObject serialized, string propertyName, UnityEngine.Object expected)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || expected == null)
                throw new InvalidOperationException("Could not resolve battle-entry adapter property/reference: " + propertyName);
            if (property.objectReferenceValue != null && property.objectReferenceValue != expected)
                throw new InvalidOperationException("Battle-entry adapter already has a different " + propertyName + " reference.");
            property.objectReferenceValue = expected;
        }

        private static void RequireIdentity(UnityEngine.Object target, long expectedFileId, string label)
        {
            if (target == null || LocalFileId(target) != expectedFileId)
                throw new InvalidOperationException(label + " identity changed; expected fileID " + expectedFileId + ".");
        }

        private static T FindSingle<T>(Scene scene) where T : Component
        {
            T[] matches = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
            if (matches.Length != 1)
                throw new InvalidOperationException("Expected exactly one " + typeof(T).Name + " in GameplayUI; found " + matches.Length + ".");
            return matches[0];
        }

        private static GameObject FindSingleRoot(Scene scene, string name)
        {
            GameObject[] matches = scene.GetRootGameObjects().Where(root => root.name == name).ToArray();
            if (matches.Length != 1)
                throw new InvalidOperationException("Expected exactly one " + name + " root in " + ScenePath + ".");
            return matches[0];
        }

        private static long LocalFileId(UnityEngine.Object target)
        {
            string globalId = GlobalObjectId.GetGlobalObjectIdSlow(target).ToString();
            string[] parts = globalId.Split('-');
            if (parts.Length < 3 || !long.TryParse(parts[parts.Length - 2], out long fileId))
                throw new InvalidOperationException("Could not resolve a stable scene fileID for " + target.name + ": " + globalId);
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
