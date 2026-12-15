using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Validates the remaining SkyManager gameplay ports without changing scene ownership.
    /// </summary>
    public static class SkyManagerGameplayPortsMigration
    {
        private const string ScenePath = "Assets/Scenes/level0.unity";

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
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = false;
            if (!scene.IsValid() || !scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                opened = true;
            }

            try
            {
                GameObject managers = FindRoot(scene, "Managers");
                GameObject canvas = FindRoot(scene, "Canvas");
                GameObject serverRoot = FindRoot(scene, "ServerOnlineHost");
                GameObject multiplayerRoot = FindRoot(scene, "MultiplayerScene");
                SkyManager sky = managers.GetComponent<SkyManager>();
                SkyManagerGameplayPortsAdapter adapter = canvas.GetComponent<SkyManagerGameplayPortsAdapter>();
                OnlineNetworkServer server = serverRoot.GetComponent<OnlineNetworkServer>();
                SpectatorList[] spectatorLists = multiplayerRoot.GetComponentsInChildren<SpectatorList>(true);
                SpectatorList spectatorList = spectatorLists.Length == 1 ? spectatorLists[0] : null;
                if (sky == null || adapter == null || managers.GetComponents<SkyManager>().Length != 1 ||
                    canvas.GetComponents<SkyManagerGameplayPortsAdapter>().Length != 1 || server == null || spectatorList == null)
                    throw new InvalidOperationException("Expected one SkyManager, one Canvas PvP adapter, the scene OnlineNetworkServer and one SpectatorList.");

                SerializedObject skySerialized = new SerializedObject(sky);
                SerializedProperty ports = skySerialized.FindProperty("gameplayPortsComponent");
                SerializedProperty networkCommands = skySerialized.FindProperty("networkCommandsComponent");
                SerializedProperty spectatorState = skySerialized.FindProperty("spectatorStateComponent");
                SerializedObject adapterSerialized = new SerializedObject(adapter);
                SerializedProperty pvp = adapterSerialized.FindProperty("pvpSelector");
                if (ports == null || ports.objectReferenceValue != adapter || pvp == null || pvp.objectReferenceValue == null ||
                    networkCommands == null || networkCommands.objectReferenceValue != server ||
                    !(server is ISkyManagerNetworkCommands) || spectatorState == null ||
                    spectatorState.objectReferenceValue != spectatorList || !(spectatorList is ISkySpectatorState))
                    throw new InvalidOperationException("SkyManager PvP, network command or spectator-state binding is missing, redirected or incompatible.");
                if (adapterSerialized.FindProperty("globalEffectManager") != null ||
                    skySerialized.FindProperty("globalEffectPresentationComponent") != null)
                    throw new InvalidOperationException("Legacy Canvas-owned global-effect presentation bindings remain.");

                RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(sky).ToString(), 5456, "SkyManager");
                RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(adapter).ToString(), 196579830, "SkyManagerGameplayPortsAdapter");
                RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(pvp.objectReferenceValue).ToString(), 6292, "PvPSelector");
                RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(server).ToString(), 1604552144, "OnlineNetworkServer");
                RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(spectatorList).ToString(), 5671, "SpectatorList");
            }
            finally
            {
                if (opened && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == name)
                    return roots[i];
            }
            throw new InvalidOperationException("Scene root not found: " + name);
        }

        private static void RequireLocalFileId(string globalId, long expected, string label)
        {
            string[] parts = globalId.Split('-');
            if (parts.Length < 3 || parts[parts.Length - 2] != expected.ToString())
                throw new InvalidOperationException(label + " identity changed: " + globalId);
        }
    }
}
