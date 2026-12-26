using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Validates the extracted SkyManager gameplay ports and its Multiplayer providers.
    /// </summary>
    public static class SkyManagerGameplayPortsMigration
    {
        private const string GameplayScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string GameplayWorldScenePath = "Assets/Scenes/GameplayWorld.unity";
        private const string MultiplayerScenePath = "Assets/Scenes/Multiplayer.unity";

        [MenuItem("Tools/PvZ/Validate SkyManager Gameplay Ports")]
        public static void RunFromMenu()
        {
            ValidateCurrentProject();
            Debug.Log("SkyManager gameplay ports: PASS");
        }

        public static void RunBatch()
        {
            try
            {
                ValidateCurrentProject();
                Debug.Log("SkyManager gameplay ports: PASS");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        public static void ValidateCurrentProject()
        {
            Scene gameplay = GetOrOpenScene(GameplayScenePath, out bool openedGameplay);
            Scene gameplayWorld = GetOrOpenScene(GameplayWorldScenePath, out bool openedGameplayWorld);
            Scene multiplayer = GetOrOpenScene(MultiplayerScenePath, out bool openedMultiplayer);
            try
            {
                GameObject managers = FindRoot(gameplayWorld, "Managers");
                GameObject canvas = FindRoot(gameplay, "Canvas");
                GameObject multiplayerRoot = FindRoot(multiplayer, "MultiplayerScene");
                GameObject serverRoot = FindRoot(multiplayer, "ServerOnlineHost");
                SkyManager sky = managers.GetComponentInChildren<SkyManager>(true);
                SkyManagerGameplayPortsAdapter adapter = canvas.GetComponent<SkyManagerGameplayPortsAdapter>();
                OnlineNetworkServer server = serverRoot.GetComponent<OnlineNetworkServer>();
                SpectatorList[] spectatorLists = multiplayerRoot.GetComponentsInChildren<SpectatorList>(true);
                SpectatorList spectatorList = spectatorLists.Length == 1 ? spectatorLists[0] : null;
                if (sky == null || adapter == null || managers.GetComponentsInChildren<SkyManager>(true).Length != 1 ||
                    canvas.GetComponents<SkyManagerGameplayPortsAdapter>().Length != 1 || server == null || spectatorList == null)
                    throw new InvalidOperationException("Expected one GameplayWorld SkyManager, one GameplayUI Canvas PvP adapter, the scene OnlineNetworkServer and one SpectatorList.");

                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                PropertyInfo ports = typeof(SkyManager).GetProperty("PvpTeams", flags);
                PropertyInfo networkCommands = typeof(SkyManager).GetProperty("NetworkCommands", flags);
                PropertyInfo spectatorState = typeof(SkyManager).GetProperty("SpectatorState", flags);
                if (ports == null || ports.PropertyType != typeof(IPvpTeamResolver) ||
                    networkCommands == null || networkCommands.PropertyType != typeof(ISkyManagerNetworkCommands) ||
                    spectatorState == null || !typeof(ISkySpectatorState).IsAssignableFrom(spectatorState.PropertyType) ||
                    typeof(SkyManager).GetField("gameplayPortsComponent", flags) != null ||
                    typeof(SkyManager).GetField("networkCommandsComponent", flags) != null ||
                    typeof(SkyManager).GetField("spectatorStateComponent", flags) != null ||
                    !(server is ISkyManagerNetworkCommands) || !(spectatorList is ISkySpectatorState))
                    throw new InvalidOperationException("SkyManager must resolve PvP, network and spectator capabilities without serialized cross-scene references.");

                SerializedObject adapterSerialized = new SerializedObject(adapter);
                SerializedProperty pvp = adapterSerialized.FindProperty("pvpSelector");
                if (pvp == null || pvp.objectReferenceValue == null || adapterSerialized.FindProperty("globalEffectManager") != null)
                    throw new InvalidOperationException("Canvas PvP adapter must retain its PvPSelector and must not own global-effect presentation.");

                RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(sky).ToString(), 5456, "SkyManager");
                RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(adapter).ToString(), 196579830, "SkyManagerGameplayPortsAdapter");
                RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(pvp.objectReferenceValue).ToString(), 6292, "PvPSelector");
                RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(server).ToString(), 1604552144, "OnlineNetworkServer");
                RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(spectatorList).ToString(), 5671, "SpectatorList");
            }
            finally
            {
                if (openedMultiplayer && multiplayer.IsValid() && multiplayer.isLoaded)
                    EditorSceneManager.CloseScene(multiplayer, true);
                if (openedGameplayWorld && gameplayWorld.IsValid() && gameplayWorld.isLoaded)
                    EditorSceneManager.CloseScene(gameplayWorld, true);
                if (openedGameplay && gameplay.IsValid() && gameplay.isLoaded)
                    EditorSceneManager.CloseScene(gameplay, true);
            }
        }

        private static Scene GetOrOpenScene(string path, out bool opened)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            opened = !scene.IsValid() || !scene.isLoaded;
            return opened ? EditorSceneManager.OpenScene(path, OpenSceneMode.Additive) : scene;
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                    return root;
            }
            throw new InvalidOperationException("Scene root not found: " + name + " in " + scene.path + ".");
        }

        private static void RequireLocalFileId(string globalId, long expected, string label)
        {
            string[] parts = globalId.Split('-');
            if (parts.Length < 3 || parts[parts.Length - 2] != expected.ToString())
                throw new InvalidOperationException(label + " identity changed: " + globalId);
        }
    }
}
