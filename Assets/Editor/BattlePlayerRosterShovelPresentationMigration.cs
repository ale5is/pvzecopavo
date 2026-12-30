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
    /// Validates the Canvas-owned battle roster adapter as the Shovel animation presentation boundary.
    /// </summary>
    public static class BattlePlayerRosterShovelPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";

        [MenuItem("Tools/PvZ/Validate BattlePlayerList Shovel presentation port")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
            Debug.Log("[BattlePlayerRosterShovelPresentationMigration] PASS: BattlePlayerList preview/shovel/hammer methods remain on the original component partial; UIManager and Canvas adapter bindings remain compatible.");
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
            if (scene.isDirty)
                    throw new InvalidOperationException("BattlePlayerRosterShovelPresentationMigration validation dirtied GameplayUI; refusing to serialize unrelated scene data during a read-only audit.");

            Scene temporaryAnchor = default(Scene);
            if (SceneManager.sceneCount <= 1)
                temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            if (!EditorSceneManager.CloseScene(scene, true))
                throw new IOException("Could not close GameplayUI before the disk-reopen validation.");
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            ValidateLoadedScene(scene);
            string yaml = File.ReadAllText(ScenePath);
            string managerBlock = FindYamlBlock(yaml, 114, 5764);
            string adapterBlock = FindYamlBlock(yaml, 114, 196579828);
            if (Regex.IsMatch(managerBlock, @"(?m)^  BattlePlayerList:") ||
                !Regex.IsMatch(adapterBlock, @"(?m)^  battlePlayerList: \{fileID: 5914\}$"))
                throw new InvalidOperationException("Saved/reopened GameplayUI must omit only the UIManager field and preserve the Canvas adapter's fileID 5914 binding.");

            if (!wasLoaded && !EditorSceneManager.CloseScene(scene, true))
                throw new IOException("Could not restore GameplayUI's original unloaded state after validation.");
            if (temporaryAnchor.IsValid() && temporaryAnchor.isLoaded && !EditorSceneManager.CloseScene(temporaryAnchor, true))
                throw new IOException("Could not close the temporary scene used to reopen GameplayUI.");
            if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                EditorSceneManager.SetActiveScene(previousActiveScene);
            else if (wasLoaded && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.SetActiveScene(scene);
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags instanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            MethodInfo playShovel = typeof(BattlePlayerList).GetMethod(
                "PlayShovelAnimation", instanceFlags, null,
                new[] { typeof(Vector2), typeof(int), typeof(string) }, null);
            string presentationSource = File.ReadAllText("Assets/Scripts/03_Multiplayer/BattlePlayerList.Presentation.cs");
            string[] presentationMethodNames =
            {
                "UpdateAllMapSprites", "UpdateMapSprite", "PreviewPlant", "PreviewZombie", "CanPreview",
                "ShowGridSelector", "ClearPlantPreview", "ClearZombiePreview", "HideGridSelector", "PreviewShovel",
                "PlayShovelAnimation", "GetNextAnimator", "PlayShovelSound", "PlayHammerAnimation", "ClearPreview"
            };
            int compiledPresentationMethodCount = 0;
            foreach (MethodInfo method in typeof(BattlePlayerList).GetMethods(
                instanceFlags | BindingFlags.DeclaredOnly))
            {
                if (Array.IndexOf(presentationMethodNames, method.Name) >= 0)
                    compiledPresentationMethodCount++;
            }
            MethodInfo adapterPlayShovel = typeof(BattlePlayerListPresentationAdapter).GetMethod(
                "PlayShovelAnimation", instanceFlags, null,
                new[] { typeof(Vector2), typeof(int), typeof(string) }, null);
            MethodInfo contractPlayShovel = typeof(IBattlePlayerRosterPresentation).GetMethod(
                "PlayShovelAnimation", instanceFlags, null,
                new[] { typeof(Vector2), typeof(int), typeof(string) }, null);
            if (!presentationSource.Contains("public partial class BattlePlayerList : MonoBehaviour") ||
                compiledPresentationMethodCount != 17 ||
                playShovel == null || adapterPlayShovel == null || contractPlayShovel == null ||
                !typeof(IBattlePlayerRosterPresentation).IsAssignableFrom(typeof(BattlePlayerListPresentationAdapter)) ||
                typeof(UIManager).GetField("BattlePlayerList", instanceFlags) != null)
                throw new InvalidOperationException("BattlePlayerList Shovel presentation contract or UIManager field removal is incomplete.");

            string adapterSource = File.ReadAllText("Assets/Scripts/05_UI/BattlePlayerListPresentationAdapter.cs");
            string shovelSource = File.ReadAllText("Assets/Scripts/05_UI/Shovel.cs").Replace("\r\n", "\n");
            string contractSource = File.ReadAllText("Assets/Scripts/00_Core/IBattlePlayerRosterPresentation.cs");
            string managerSource = File.ReadAllText("Assets/Scripts/00_Core/UIManager.cs") + File.ReadAllText("Assets/Scripts/00_Core/UIManager.PresentationResolution.cs");
            MethodInfo adapterOnEnable = typeof(BattlePlayerListPresentationAdapter).GetMethod("OnEnable", instanceFlags);
            MethodInfo adapterOnDisable = typeof(BattlePlayerListPresentationAdapter).GetMethod("OnDisable", instanceFlags);
            if (!contractSource.Contains("void PlayShovelAnimation(Vector2 gridPos, int sound, string playerName)") ||
                !adapterSource.Contains("battlePlayerList.PlayShovelAnimation(gridPos, sound, playerName)") ||
                adapterOnEnable != null || adapterOnDisable != null ||
                !managerSource.Contains("ResolveBattlePlayerRosterPresentation();") ||
                !managerSource.Contains("OfType<IBattlePlayerRosterPresentation>()") ||
                !managerSource.Contains("behaviour.enabled && behaviour.gameObject.activeInHierarchy") ||
                typeof(UIManager).GetProperty("BattlePlayerRosterPresentation", instanceFlags)?.PropertyType != typeof(IBattlePlayerRosterPresentation) ||
                RegexCount(shovelSource, "UIManager.Instance?.BattlePlayerRosterPresentation?.PlayShovelAnimation(") != 2 ||
                shovelSource.Contains("UIManager.Instance.BattlePlayerList") ||
                shovelSource.Contains("BattlePlayerList.Instance.PlayShovelAnimation"))
                throw new InvalidOperationException("Both Shovel paths must dispatch through UIManager's cached roster provider and preserve the original BattlePlayerList method.");
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not opened for BattlePlayerList migration validation.");

            GameObject canvas = FindRoot(scene, "Canvas");
            if (!canvas.activeSelf || LocalFileId(canvas) != 914)
                throw new InvalidOperationException("The always-active Canvas root identity changed.");

            UIManager manager = canvas.GetComponent<UIManager>();
            BattlePlayerListPresentationAdapter adapter = canvas.GetComponent<BattlePlayerListPresentationAdapter>();
            BattlePlayerList playerList = FindSinglePlayerList(scene);
            if (manager == null || LocalFileId(manager) != 5764)
                throw new InvalidOperationException("Canvas/UIManager component identity changed.");

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            MethodInfo resolver = typeof(UIManager).GetMethod("ResolveBattlePlayerRosterPresentation", flags);
            if (resolver == null)
                throw new InvalidOperationException("UIManager battle-player-roster provider resolver is missing.");
            resolver.Invoke(manager, null);

            if (adapter == null || LocalFileId(adapter) != 196579828 ||
                playerList == null || LocalFileId(playerList) != 5914 || LocalFileId(playerList.gameObject) != 1069 ||
                adapter.BoundPlayerList != playerList || !object.ReferenceEquals(manager.BattlePlayerRosterPresentation, adapter))
                throw new InvalidOperationException("Canvas/UIManager/adapter/BattlePlayerList component identity or adapter target changed.");
            if (!adapter.enabled || !adapter.gameObject.activeInHierarchy)
                throw new InvalidOperationException("BattlePlayerList adapter must remain enabled on the active Canvas root.");
            if (playerList.gameObject.activeSelf)
                throw new InvalidOperationException("BattlePlayerList GameObject 1069 must retain its inactive startup state; only its Canvas adapter is required to remain active.");

            SerializedObject managerObject = new SerializedObject(manager);
            if (managerObject.FindProperty("BattlePlayerList") != null)
                throw new InvalidOperationException("UIManager still exposes the removed BattlePlayerList serialized property.");

            if (typeof(UIManager).GetField("BattlePlayerList", flags) != null)
                throw new InvalidOperationException("UIManager.BattlePlayerList field remains in the compiled component.");
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            GameObject[] matches = scene.GetRootGameObjects().Where(root => root.name == name).ToArray();
            if (matches.Length != 1)
                throw new InvalidOperationException("Expected exactly one " + name + " root in " + ScenePath + ".");
            return matches[0];
        }

        private static BattlePlayerList FindSinglePlayerList(Scene scene)
        {
            BattlePlayerList[] matches = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<BattlePlayerList>(true)).ToArray();
            if (matches.Length != 1)
                throw new InvalidOperationException("Expected exactly one BattlePlayerList component in GameplayUI; found " + matches.Length + ".");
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

        private static int RegexCount(string source, string value)
        {
            return System.Text.RegularExpressions.Regex.Matches(source, System.Text.RegularExpressions.Regex.Escape(value)).Count;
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
