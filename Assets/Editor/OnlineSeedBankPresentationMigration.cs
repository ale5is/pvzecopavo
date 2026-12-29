using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Validates that OnlineSeedBank keeps its owner/gameplay state while its card-slot
    /// parent Transform is owned by a same-object view adapter.
    /// </summary>
    public static class OnlineSeedBankPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";

        private struct Binding
        {
            public readonly string Path;
            public readonly long GameObjectId;
            public readonly long ControllerId;
            public readonly long AdapterId;
            public readonly long GroupGameObjectId;
            public readonly long GroupTransformId;
            public readonly long OwnerShowId;

            public Binding(string path, long gameObjectId, long controllerId, long adapterId,
                long groupGameObjectId, long groupTransformId, long ownerShowId)
            {
                Path = path;
                GameObjectId = gameObjectId;
                ControllerId = controllerId;
                AdapterId = adapterId;
                GroupGameObjectId = groupGameObjectId;
                GroupTransformId = groupTransformId;
                OwnerShowId = ownerShowId;
            }
        }

        private static readonly Binding[] Bindings =
        {
            new Binding("Canvas/Battle/PlayerList/PlayerShow/group/CardPanel", 995, 5841, 196579872, 1412, 4791, 6339),
            new Binding("Canvas/Battle/PlayerList/PlayerShow2/group/CardPanel", 71418993, 71418995, 196579873, 1437136680, 1437136681, 475705163),
            new Binding("Canvas/Battle/PlayerList/PlayerShow3/group/CardPanel", 953539084, 953539086, 196579874, 1607288482, 1607288483, 1549315575),
            new Binding("Canvas/Battle/PlayerList/PlayerShow4/group/CardPanel", 1341827510, 1341827512, 196579875, 345211204, 345211205, 968704167)
        };

        [MenuItem("Tools/PvZ/Validate OnlineSeedBank presentation view port")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
            Debug.Log("[OnlineSeedBankPresentationMigration] PASS: all four card-slot group Transforms are owned by same-object adapters; OwnerShow/card state and exact targets survive saved-scene reopen.");
        }

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();
            ValidateCompatibilityFixture();

            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene temporaryAnchor = default(Scene);

            try
            {
                if (!wasLoaded)
                    scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("OnlineSeedBank presentation validation must not modify GameplayUI.");

                if (SceneManager.sceneCount <= 1)
                    temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before the saved-YAML reopen validation.");

                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                ValidateLoadedScene(scene);
                ValidateSavedYaml();
            }
            finally
            {
                if (!wasLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);

                if (temporaryAnchor.IsValid() && temporaryAnchor.isLoaded)
                    EditorSceneManager.CloseScene(temporaryAnchor, true);

                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                    EditorSceneManager.SetActiveScene(previousActiveScene);
                else if (wasLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.SetActiveScene(scene);
            }
        }

        private static void ValidateCompatibilityFixture()
        {
            GameObject owner = new GameObject("OnlineSeedBank view fixture", typeof(RectTransform));
            GameObject firstGroup = new GameObject("FirstGroup", typeof(RectTransform));
            GameObject secondGroup = new GameObject("SecondGroup", typeof(RectTransform));
            try
            {
                OnlineSeedBankViewAdapter adapter = owner.AddComponent<OnlineSeedBankViewAdapter>();
                OnlineSeedBank controller = owner.AddComponent<OnlineSeedBank>();
                adapter.Group = firstGroup.transform;
                if (controller.group != firstGroup.transform)
                    throw new InvalidOperationException("OnlineSeedBank must lazily read its pre-Awake adapter Group binding.");

                controller.group = secondGroup.transform;
                if (adapter.Group != secondGroup.transform)
                    throw new InvalidOperationException("OnlineSeedBank compatibility setter must update the adapter-owned Group binding.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(owner);
                UnityEngine.Object.DestroyImmediate(firstGroup);
                UnityEngine.Object.DestroyImmediate(secondGroup);
            }
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo group = typeof(OnlineSeedBank).GetProperty("group", flags);
            if (group == null || group.PropertyType != typeof(Transform) || !group.CanRead || !group.CanWrite ||
                typeof(OnlineSeedBank).GetField("group", flags) != null ||
                typeof(OnlineSeedBank).GetField("OwnerShow", flags)?.FieldType != typeof(PlayerShow) ||
                !typeof(IOnlineSeedBankView).IsAssignableFrom(typeof(OnlineSeedBankViewAdapter)))
                throw new InvalidOperationException("OnlineSeedBank must retain OwnerShow while exposing group as a writable Transform compatibility property.");

            if (typeof(OnlineSeedBankViewAdapter).GetMethod("Awake", flags) != null ||
                typeof(OnlineSeedBankViewAdapter).GetMethod("OnEnable", flags) != null ||
                typeof(OnlineSeedBankViewAdapter).GetMethod("OnDisable", flags) != null)
                throw new InvalidOperationException("OnlineSeedBankViewAdapter must not add lifecycle callbacks to the inactive Battle hierarchy.");

            string controllerPath = "Assets/Scripts/03_Multiplayer/OnlineSeedBank.cs";
            string controllerSource = File.ReadAllText(controllerPath);
            string[] controllerPartials = Directory.GetFiles(
                Path.GetDirectoryName(controllerPath), "OnlineSeedBank.*.cs");
            Array.Sort(controllerPartials, StringComparer.Ordinal);
            foreach (string partialPath in controllerPartials)
                controllerSource += File.ReadAllText(partialPath);
            controllerSource = controllerSource.Replace("\r\n", "\n");
            string adapterSource = File.ReadAllText("Assets/Scripts/05_UI/OnlineSeedBankViewAdapter.cs");
            if (!controllerSource.Contains("GetComponents<MonoBehaviour>()") ||
                !controllerSource.Contains("View.Group") ||
                !controllerSource.Contains("component.transform.SetParent(\n                group,") ||
                !adapterSource.Contains("IOnlineSeedBankView") ||
                !adapterSource.Contains("[SerializeField] private Transform group"))
                throw new InvalidOperationException("OnlineSeedBank must dispatch its card-slot parent through the adapter-owned Group binding.");
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not opened for OnlineSeedBank presentation validation.");

            GameObject canvas = FindRoot(scene, "Canvas");
            if (LocalFileId(canvas) != 914 || !canvas.activeSelf)
                throw new InvalidOperationException("The original active Canvas root identity changed.");

            for (int i = 0; i < Bindings.Length; i++)
            {
                Binding binding = Bindings[i];
                Transform panel = FindPath(canvas.transform, binding.Path.Substring("Canvas/".Length));
                if (panel == null || LocalFileId(panel.gameObject) != binding.GameObjectId ||
                    !panel.gameObject.activeSelf || panel.gameObject.activeInHierarchy)
                    throw new InvalidOperationException("OnlineSeedBank CardPanel hierarchy/active state changed: " + binding.Path);

                OnlineSeedBank controller = panel.GetComponent<OnlineSeedBank>();
                OnlineSeedBankViewAdapter adapter = panel.GetComponent<OnlineSeedBankViewAdapter>();
                Transform group = panel.Find("group");
                if (controller == null || LocalFileId(controller) != binding.ControllerId ||
                    adapter == null || LocalFileId(adapter) != binding.AdapterId ||
                    !adapter.enabled || adapter.gameObject != controller.gameObject ||
                    group == null || LocalFileId(group.gameObject) != binding.GroupGameObjectId ||
                    LocalFileId(group) != binding.GroupTransformId || !(group is RectTransform) ||
                    adapter.Group != group || controller.group != group)
                    throw new InvalidOperationException("OnlineSeedBank adapter/group identity or binding changed: " + binding.Path);

                if (controller.OwnerShow == null || LocalFileId(controller.OwnerShow) != binding.OwnerShowId ||
                    controller.CardNum != 4 || controller.isFull || controller.isCanClick)
                    throw new InvalidOperationException("OnlineSeedBank owner/card startup state changed: " + binding.Path);

                int providerCount = 0;
                MonoBehaviour[] components = panel.GetComponents<MonoBehaviour>();
                for (int componentIndex = 0; componentIndex < components.Length; componentIndex++)
                {
                    if (components[componentIndex] is IOnlineSeedBankView)
                        providerCount++;
                }
                if (providerCount != 1)
                    throw new InvalidOperationException("Each OnlineSeedBank must have exactly one same-object view provider: " + binding.Path);
            }

            if (canvas.GetComponentsInChildren<OnlineSeedBank>(true).Length != 4 ||
                canvas.GetComponentsInChildren<OnlineSeedBankViewAdapter>(true).Length != 4)
                throw new InvalidOperationException("GameplayUI must contain exactly four OnlineSeedBank controllers and four view adapters.");
        }

        private static void ValidateSavedYaml()
        {
            string yaml = File.ReadAllText(ScenePath);
            for (int i = 0; i < Bindings.Length; i++)
            {
                Binding binding = Bindings[i];
                string controller = FindYamlBlock(yaml, 114, binding.ControllerId);
                string adapter = FindYamlBlock(yaml, 114, binding.AdapterId);
                if (Regex.IsMatch(controller, @"(?m)^  group:") ||
                    !Regex.IsMatch(controller, @"(?m)^  OwnerShow: \{fileID: " + binding.OwnerShowId + @"\}$") ||
                    !Regex.IsMatch(controller, @"(?m)^  CardNum: 4$") ||
                    !Regex.IsMatch(adapter, @"(?m)^  group: \{fileID: " + binding.GroupTransformId + @"\}$"))
                    throw new InvalidOperationException("Saved GameplayUI must move only OnlineSeedBank.group and preserve OwnerShow/card state for " + binding.Path + ".");
            }
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            GameObject[] matches = Array.FindAll(scene.GetRootGameObjects(), root => root.name == name);
            if (matches.Length != 1)
                throw new InvalidOperationException("Expected exactly one " + name + " root in " + ScenePath + ".");
            return matches[0];
        }

        private static Transform FindPath(Transform root, string relativePath)
        {
            return root.Find(relativePath);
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
