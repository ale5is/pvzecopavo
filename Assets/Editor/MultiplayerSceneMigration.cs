using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    public static class MultiplayerSceneMigration
    {
        private const string GameplayScenePath = "Assets/Scenes/level0.unity";
        private const string MultiplayerScenePath = "Assets/Scenes/Multiplayer.unity";
        private const string BootstrapPath = "Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs";

        [MenuItem("Tools/PvZ/Migrations/Extract Multiplayer Scene")]
        public static void RunBatch()
        {
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene multiplayerScene = GetOrCreateMultiplayerScene();
            Scene gameplayScene = GetOrOpenScene(GameplayScenePath);
            try
            {
                MoveRoot(gameplayScene, multiplayerScene, "MultiplayerScene");
                MoveRoot(gameplayScene, multiplayerScene, "GameObject");
                MoveRoot(gameplayScene, multiplayerScene, "ServerOnlineManager");
                MoveRoot(gameplayScene, multiplayerScene, "ServerOnlineHost");
                MoveRoot(gameplayScene, multiplayerScene, "ServerOnlineClient");

                GameObject multiplayerRoot = FindRoot(multiplayerScene, "MultiplayerScene");
                MultiplayerScenePresentationAdapter adapter = multiplayerRoot.GetComponent<MultiplayerScenePresentationAdapter>();
                if (adapter == null)
                    adapter = multiplayerRoot.AddComponent<MultiplayerScenePresentationAdapter>();

                EditorUtility.SetDirty(adapter);
                EditorSceneManager.MarkSceneDirty(gameplayScene);
                EditorSceneManager.MarkSceneDirty(multiplayerScene);
                if (!EditorSceneManager.SaveScene(gameplayScene))
                    throw new InvalidOperationException("Could not save level0 after extracting MultiplayerScene.");
                if (!EditorSceneManager.SaveScene(multiplayerScene))
                    throw new InvalidOperationException("Could not save Multiplayer.unity.");

                EnsureBuildSettingsEntry();
                ValidateCurrentProject();
                Debug.Log("[PvZ Audit] MultiplayerSceneMigration.RunBatch: PASS");
            }
            finally
            {
                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                    SceneManager.SetActiveScene(previousActiveScene);
            }
        }

        public static void ValidateCurrentProject()
        {
            Scene gameplayScene = GetOrOpenScene(GameplayScenePath);
            Scene multiplayerScene = GetOrOpenScene(MultiplayerScenePath);
            GameObject multiplayerRoot = FindRoot(multiplayerScene, "MultiplayerScene");
            GameObject guestManagerRoot = FindRoot(multiplayerScene, "GameObject");
            GameObject networkRuntimeRoot = FindRoot(multiplayerScene, "ServerOnlineManager");
            GameObject hostRoot = FindRoot(multiplayerScene, "ServerOnlineHost");
            GameObject clientRoot = FindRoot(multiplayerScene, "ServerOnlineClient");
            if (gameplayScene.GetRootGameObjects().Any(root =>
                root.name == "MultiplayerScene" || root.name == "GameObject" || root.name == "ServerOnlineManager" ||
                root.name == "ServerOnlineHost" || root.name == "ServerOnlineClient"))
                throw new InvalidOperationException("Multiplayer lobby, guest manager and network runtime roots must be absent from level0 after extraction.");

            Unity.Netcode.NetworkManager networkManager = networkRuntimeRoot.GetComponent<Unity.Netcode.NetworkManager>();
            Unity.Netcode.Transports.UTP.UnityTransport transport = networkRuntimeRoot.GetComponent<Unity.Netcode.Transports.UTP.UnityTransport>();
            UnityServicesInitializer servicesInitializer = networkRuntimeRoot.GetComponent<UnityServicesInitializer>();
            if (!networkRuntimeRoot.activeSelf || networkManager == null || !networkManager.enabled ||
                transport == null || !transport.enabled || servicesInitializer == null || !servicesInitializer.enabled)
            {
                throw new InvalidOperationException("Multiplayer must own one active NetworkManager, its UnityTransport and UnityServicesInitializer on the same root.");
            }

            SerializedObject serializedNetworkManager = new SerializedObject(networkManager);
            SerializedProperty networkTransport = serializedNetworkManager.FindProperty("NetworkConfig.NetworkTransport");
            if (networkTransport == null || networkTransport.objectReferenceValue != transport)
                throw new InvalidOperationException("Multiplayer NetworkManager must retain its serialized UnityTransport binding.");

            OnlineNetworkServer server = hostRoot.GetComponent<OnlineNetworkServer>();
            Unity.Netcode.NetworkObject networkObject = hostRoot.GetComponent<Unity.Netcode.NetworkObject>();
            OnlineNetworkClient client = clientRoot.GetComponent<OnlineNetworkClient>();
            if (!hostRoot.activeSelf || server == null || !server.enabled || networkObject == null || !networkObject.enabled ||
                !clientRoot.activeSelf || client == null || !client.enabled)
            {
                throw new InvalidOperationException("Multiplayer must own active OnlineNetworkServer/NetworkObject and OnlineNetworkClient roots.");
            }

            MultiplayerScenePresentationAdapter adapter = multiplayerRoot.GetComponent<MultiplayerScenePresentationAdapter>();
            if (adapter == null || adapter.ShovelAnims.Count != 4 || adapter.HammerAnims.Count != 4 ||
                adapter.GridSelector == null || adapter.GridSelectorName == null)
            {
                throw new InvalidOperationException("MultiplayerScene presentation adapter could not resolve its four shovel/hammer animators and selector/name.");
            }

            if (guestManagerRoot.GetComponent<GuestPlayerManager>() == null)
                throw new InvalidOperationException("The moved GameObject root must retain GuestPlayerManager.");
            if (GetComponentsInScene<SpectatorList>(multiplayerScene).Length != 1)
                throw new InvalidOperationException("Multiplayer scene must own exactly one SpectatorList.");

            ValidateNoSerializedConsumerFields();
            ValidateBootstrapAndBuildSettings();
            ValidateRegistryOwnership();
            Debug.Log("[PvZ Audit] MultiplayerSceneMigration: PASS");
        }

        private static void ValidateNoSerializedConsumerFields()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            RequirePropertiesWithoutFields(typeof(BattlePlayerList), flags, "ShovelAnims", "HammerAnims");
            RequirePropertiesWithoutFields(typeof(PlayerShow), flags, "GridSeletor", "GridSeletorName");
            RequirePropertiesWithoutFields(typeof(SeedChooser), flags, "spectatorList");
            RequirePropertiesWithoutFields(typeof(SkyManager), flags, "SpectatorState");
            RequirePropertiesWithoutFields(typeof(SeedChooser), flags, "socketClient");
            RequirePropertiesWithoutFields(typeof(Timetable), flags, "socketServer");
            if (typeof(SkyManager).GetField("spectatorStateComponent", flags) != null)
                throw new InvalidOperationException("SkyManager must resolve SpectatorList through its runtime singleton.");
            if (typeof(SkyManager).GetField("networkCommandsComponent", flags) != null ||
                typeof(SkyManager).GetProperty("NetworkCommands", flags) == null)
                throw new InvalidOperationException("SkyManager must resolve network commands through the live OnlineNetworkServer singleton.");
        }

        private static void RequirePropertiesWithoutFields(Type type, BindingFlags flags, params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                if (type.GetField(names[i], flags) != null || type.GetProperty(names[i], flags) == null)
                    throw new InvalidOperationException(type.Name + "." + names[i] + " must be a property, with no serialized field.");
            }
        }

        private static void ValidateBootstrapAndBuildSettings()
        {
            string bootstrap = System.IO.File.ReadAllText(BootstrapPath);
            if (!bootstrap.Contains("MultiplayerSceneName") ||
                !bootstrap.Contains("EnsureRequiredSceneLoaded(MultiplayerSceneName)") ||
                !bootstrap.Contains("multiplayer.IsValid() && multiplayer.isLoaded"))
            {
                throw new InvalidOperationException("FrontendCatalogSceneBootstrap must wait for Multiplayer as well as FrontendCatalog.");
            }

            EditorBuildSettingsScene multiplayerBuildScene = EditorBuildSettings.scenes
                .FirstOrDefault(scene => scene.path == MultiplayerScenePath);
            if (multiplayerBuildScene == null || !multiplayerBuildScene.enabled)
                throw new InvalidOperationException("Multiplayer.unity must be enabled in Build Settings.");
        }

        private static void ValidateRegistryOwnership()
        {
            IMultiplayerScenePresentation previous = MultiplayerScenePresentationRegistry.Current;
            FakePresentation first = new FakePresentation();
            FakePresentation second = new FakePresentation();
            try
            {
                MultiplayerScenePresentationRegistry.Unregister(previous);
                MultiplayerScenePresentationRegistry.Register(first);
                if (!ReferenceEquals(MultiplayerScenePresentationRegistry.Current, first))
                    throw new InvalidOperationException("Multiplayer presentation provider did not register.");

                MultiplayerScenePresentationRegistry.Register(second);
                MultiplayerScenePresentationRegistry.Unregister(first);
                if (!ReferenceEquals(MultiplayerScenePresentationRegistry.Current, second))
                    throw new InvalidOperationException("An older multiplayer provider cleared its replacement.");

                MultiplayerScenePresentationRegistry.Unregister(second);
                if (MultiplayerScenePresentationRegistry.Current != null)
                    throw new InvalidOperationException("Current multiplayer provider did not unregister.");
            }
            finally
            {
                MultiplayerScenePresentationRegistry.Unregister(MultiplayerScenePresentationRegistry.Current);
                if (previous != null)
                    MultiplayerScenePresentationRegistry.Register(previous);
            }
        }

        private static void MoveRoot(Scene source, Scene destination, string rootName)
        {
            GameObject sourceRoot = FindRootOptional(source, rootName);
            GameObject destinationRoot = FindRootOptional(destination, rootName);
            if (sourceRoot != null && destinationRoot != null)
                throw new InvalidOperationException("Duplicate " + rootName + " root exists in level0 and Multiplayer.");
            if (sourceRoot == null && destinationRoot == null)
                throw new InvalidOperationException("Could not find " + rootName + " root in either scene.");
            if (sourceRoot != null)
                SceneManager.MoveGameObjectToScene(sourceRoot, destination);
        }

        private static void EnsureBuildSettingsEntry()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            EditorBuildSettingsScene existing = scenes.FirstOrDefault(scene => scene.path == MultiplayerScenePath);
            if (existing != null)
            {
                existing.enabled = true;
                return;
            }

            EditorBuildSettings.scenes = scenes
                .Concat(new[] { new EditorBuildSettingsScene(MultiplayerScenePath, true) })
                .ToArray();
        }

        private static Scene GetOrCreateMultiplayerScene()
        {
            Scene existing = SceneManager.GetSceneByPath(MultiplayerScenePath);
            if (existing.IsValid() && existing.isLoaded)
                return existing;

            string fullPath = System.IO.Path.GetFullPath(MultiplayerScenePath);
            if (System.IO.File.Exists(fullPath))
                return EditorSceneManager.OpenScene(MultiplayerScenePath, OpenSceneMode.Additive);

            Scene activeScene = SceneManager.GetActiveScene();
            NewSceneMode mode = NewSceneMode.Additive;
            if (activeScene.IsValid() && string.IsNullOrEmpty(activeScene.path))
            {
                if (activeScene.GetRootGameObjects().Length != 0)
                    throw new InvalidOperationException("Refusing to replace an unsaved scene that contains objects.");
                mode = NewSceneMode.Single;
            }

            Scene created = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, mode);
            if (!EditorSceneManager.SaveScene(created, MultiplayerScenePath))
                throw new InvalidOperationException("Could not create Multiplayer.unity.");
            return created;
        }

        private static Scene GetOrOpenScene(string path)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            if (scene.IsValid() && scene.isLoaded)
                return scene;
            return EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }

        private static GameObject FindRoot(Scene scene, string rootName)
        {
            GameObject root = FindRootOptional(scene, rootName);
            if (root == null)
                throw new InvalidOperationException("Missing " + rootName + " root in " + scene.path + ".");
            return root;
        }

        private static GameObject FindRootOptional(Scene scene, string rootName)
        {
            return scene.GetRootGameObjects().FirstOrDefault(root => root.name == rootName);
        }

        private static T[] GetComponentsInScene<T>(Scene scene) where T : Component
        {
            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<T>(true))
                .ToArray();
        }

        private sealed class FakePresentation : IMultiplayerScenePresentation
        {
            public System.Collections.Generic.List<Animator> ShovelAnims { get; } = new System.Collections.Generic.List<Animator>();
            public System.Collections.Generic.List<Animator> HammerAnims { get; } = new System.Collections.Generic.List<Animator>();
            public Animator GridSelector => null;
            public TextMesh GridSelectorName => null;
        }
    }
}
