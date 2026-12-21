using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;

namespace Pavo.EditorAudit
{
    public static class NetworkManagerSingletonGuardMigration
    {
        private const string ScenePath = "Assets/Scenes/Multiplayer.unity";
        private const string ManagerRootName = "ServerOnlineManager";
        private const string ServerRootName = "ServerOnlineHost";

        [MenuItem("Tools/PvZ/Migrate Persistent NetworkManager Guard")]
        public static void RunFromMenu() => Run();

        public static void RunBatch()
        {
            try
            {
                Run();
                Debug.Log("NetworkManagerSingletonGuardMigration: PASS");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        public static void Run()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject root = FindUniqueRoot(scene, ManagerRootName);
            NetworkManager manager = root.GetComponent<NetworkManager>();
            if (manager == null)
                throw new InvalidOperationException(ManagerRootName + " has no NetworkManager component.");

            NetworkManagerSingletonGuard guard = root.GetComponent<NetworkManagerSingletonGuard>();
            if (guard == null)
                Undo.AddComponent<NetworkManagerSingletonGuard>(root);

            GameObject serverRoot = FindUniqueRoot(scene, ServerRootName);
            if (serverRoot.GetComponent<NetworkObject>() == null ||
                serverRoot.GetComponent<OnlineNetworkServer>() == null)
                throw new InvalidOperationException(ServerRootName + " must own both NetworkObject and OnlineNetworkServer.");

            OnlineNetworkServerSingletonGuard serverGuard = serverRoot.GetComponent<OnlineNetworkServerSingletonGuard>();
            if (serverGuard == null)
                Undo.AddComponent<OnlineNetworkServerSingletonGuard>(serverRoot);

            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save Multiplayer.unity after adding the persistent network-root guards.");

            ValidateCurrentProject();
        }

        public static void ValidateCurrentProject()
        {
            Scene existing = SceneManager.GetSceneByPath(ScenePath);
            bool openedHere = !existing.IsValid() || !existing.isLoaded;
            Scene scene = openedHere
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)
                : existing;

            try
            {
                GameObject root = FindUniqueRoot(scene, ManagerRootName);
                NetworkManager manager = root.GetComponent<NetworkManager>();
                NetworkManagerSingletonGuard guard = root.GetComponent<NetworkManagerSingletonGuard>();
                if (manager == null || guard == null || guard.gameObject != manager.gameObject)
                    throw new InvalidOperationException("ServerOnlineManager must own exactly one NetworkManagerSingletonGuard beside its NetworkManager.");
                if (UnityEditor.MonoImporter.GetExecutionOrder(MonoScript.FromMonoBehaviour(guard)) >= 0)
                    throw new InvalidOperationException("NetworkManagerSingletonGuard must execute before NetworkManager.Awake.");

                GameObject serverRoot = FindUniqueRoot(scene, ServerRootName);
                NetworkObject networkObject = serverRoot.GetComponent<NetworkObject>();
                OnlineNetworkServer server = serverRoot.GetComponent<OnlineNetworkServer>();
                OnlineNetworkServerSingletonGuard serverGuard = serverRoot.GetComponent<OnlineNetworkServerSingletonGuard>();
                if (networkObject == null || server == null || serverGuard == null || serverGuard.gameObject != server.gameObject)
                    throw new InvalidOperationException("ServerOnlineHost must own its NetworkObject, OnlineNetworkServer and early duplicate guard.");
                if (UnityEditor.MonoImporter.GetExecutionOrder(MonoScript.FromMonoBehaviour(serverGuard)) >= 0)
                    throw new InvalidOperationException("OnlineNetworkServerSingletonGuard must execute before NetworkObject/OnlineNetworkServer Awake.");
            }
            finally
            {
                if (openedHere && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static GameObject FindUniqueRoot(Scene scene, string rootName)
        {
            GameObject result = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (!string.Equals(root.name, rootName, StringComparison.Ordinal))
                    continue;
                if (result != null)
                    throw new InvalidOperationException("Multiplayer.unity contains more than one " + rootName + " root.");
                result = root;
            }

            return result != null
                ? result
                : throw new InvalidOperationException("Multiplayer.unity is missing the " + rootName + " root.");
        }
    }
}
