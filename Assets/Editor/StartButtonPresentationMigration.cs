using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Validates that StartButton retains click/input behavior while its label and optional
    /// hover-light image are owned by a same-object view adapter.
    /// </summary>
    public static class StartButtonPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";

        private struct Binding
        {
            public readonly string Path;
            public readonly long GameObjectId;
            public readonly long ControllerId;
            public readonly long AdapterId;
            public readonly long TextGameObjectId;
            public readonly long TextComponentId;
            public readonly long ChooserId;

            public Binding(string path, long gameObjectId, long controllerId, long adapterId,
                long textGameObjectId, long textComponentId, long chooserId)
            {
                Path = path;
                GameObjectId = gameObjectId;
                ControllerId = controllerId;
                AdapterId = adapterId;
                TextGameObjectId = textGameObjectId;
                TextComponentId = textComponentId;
                ChooserId = chooserId;
            }
        }

        private static readonly Binding[] Bindings =
        {
            new Binding("Canvas/Battle/SeedChooser/StartButton", 1092, 5939, 196579877, 1390, 1654311557, 5330),
            new Binding("Canvas/Battle/ZombieChooser/StartButton", 1415, 6243, 196579878, 1209, 2016211445, 4972)
        };

        [MenuItem("Tools/PvZ/Validate StartButton presentation view port")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
            Debug.Log("[StartButtonPresentationMigration] PASS: both StartText bindings and optional Light images are owned by same-object adapters; chooser links and pointer/click handlers survive saved-scene reopen.");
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
                    throw new InvalidOperationException("StartButton presentation validation must not modify GameplayUI.");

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

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo startText = typeof(StartButton).GetProperty("StartText", flags);
            if (startText == null || startText.PropertyType != typeof(Text) || !startText.CanRead || !startText.CanWrite ||
                typeof(StartButton).GetField("StartText", flags) != null ||
                !typeof(IStartButtonView).IsAssignableFrom(typeof(StartButtonViewAdapter)) ||
                !typeof(IPointerClickHandler).IsAssignableFrom(typeof(StartButton)) ||
                !typeof(IPointerEnterHandler).IsAssignableFrom(typeof(StartButton)) ||
                !typeof(IPointerExitHandler).IsAssignableFrom(typeof(StartButton)))
                throw new InvalidOperationException("StartButton must retain its writable Text compatibility property and pointer/click contract.");

            if (typeof(StartButtonViewAdapter).GetMethod("Awake", flags) != null ||
                typeof(StartButtonViewAdapter).GetMethod("OnEnable", flags) != null ||
                typeof(StartButtonViewAdapter).GetMethod("OnDisable", flags) != null)
                throw new InvalidOperationException("StartButtonViewAdapter must not add lifecycle callbacks to the inactive Battle hierarchy.");

            string controllerSource = File.ReadAllText("Assets/Scripts/05_UI/StartButton.cs");
            string adapterSource = File.ReadAllText("Assets/Scripts/05_UI/StartButtonViewAdapter.cs");
            if (!controllerSource.Contains("GetComponents<MonoBehaviour>()") ||
                controllerSource.Contains("private Image LightImage") ||
                !controllerSource.Contains("View.LightImage") ||
                !adapterSource.Contains("[SerializeField] private Text startText") ||
                !adapterSource.Contains("transform.Find(\"Light\")"))
                throw new InvalidOperationException("StartButton must resolve StartText and its optional hover image through the view adapter.");
        }

        private static void ValidateCompatibilityFixture()
        {
            GameObject owner = new GameObject("StartButton view fixture", typeof(RectTransform));
            owner.SetActive(false);
            GameObject firstTextObject = new GameObject("FirstText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            GameObject secondTextObject = new GameObject("SecondText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            GameObject lightObject = new GameObject("Light", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            firstTextObject.transform.SetParent(owner.transform, false);
            secondTextObject.transform.SetParent(owner.transform, false);
            lightObject.transform.SetParent(owner.transform, false);
            try
            {
                StartButtonViewAdapter adapter = owner.AddComponent<StartButtonViewAdapter>();
                StartButton controller = owner.AddComponent<StartButton>();
                if (lightObject.transform.localScale != Vector3.one)
                    throw new InvalidOperationException("Inactive StartButton fixture must not run Awake before lazy view access.");

                adapter.StartText = firstTextObject.GetComponent<Text>();
                if (controller.StartText != firstTextObject.GetComponent<Text>() || adapter.LightImage != lightObject.GetComponent<Image>())
                    throw new InvalidOperationException("StartButton must lazily read adapter text and Light image before Start.");

                controller.StartText = secondTextObject.GetComponent<Text>();
                if (adapter.StartText != secondTextObject.GetComponent<Text>())
                    throw new InvalidOperationException("StartButton compatibility setter must update adapter-owned StartText.");

                controller.OnPointerEnter(null);
                if (lightObject.transform.localScale != Vector3.one)
                    throw new InvalidOperationException("StartButton pointer-enter behavior changed while moving LightImage.");

                controller.OnPointerExit(null);
                if (lightObject.transform.localScale != Vector3.zero)
                    throw new InvalidOperationException("StartButton pointer-exit behavior changed while moving LightImage.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(owner);
                UnityEngine.Object.DestroyImmediate(firstTextObject);
                UnityEngine.Object.DestroyImmediate(secondTextObject);
                UnityEngine.Object.DestroyImmediate(lightObject);
            }
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not opened for StartButton presentation validation.");

            GameObject canvas = FindRoot(scene, "Canvas");
            if (LocalFileId(canvas) != 914 || !canvas.activeSelf)
                throw new InvalidOperationException("The original active Canvas root identity changed.");

            for (int i = 0; i < Bindings.Length; i++)
            {
                Binding binding = Bindings[i];
                Transform buttonTransform = canvas.transform.Find(binding.Path.Substring("Canvas/".Length));
                if (buttonTransform == null || LocalFileId(buttonTransform.gameObject) != binding.GameObjectId ||
                    !buttonTransform.gameObject.activeSelf || buttonTransform.gameObject.activeInHierarchy)
                    throw new InvalidOperationException("StartButton GameObject identity/active state changed: " + binding.Path);

                StartButton controller = buttonTransform.GetComponent<StartButton>();
                StartButtonViewAdapter adapter = buttonTransform.GetComponent<StartButtonViewAdapter>();
                Transform textTransform = buttonTransform.Find("StartText");
                Text text = textTransform != null ? textTransform.GetComponent<Text>() : null;
                Transform lightTransform = buttonTransform.Find("Light");
                Image expectedLight = lightTransform != null ? lightTransform.GetComponent<Image>() : null;

                if (controller == null || LocalFileId(controller) != binding.ControllerId ||
                    adapter == null || LocalFileId(adapter) != binding.AdapterId ||
                    !adapter.enabled || adapter.gameObject != controller.gameObject ||
                    textTransform == null || LocalFileId(textTransform.gameObject) != binding.TextGameObjectId ||
                    text == null || LocalFileId(text) != binding.TextComponentId ||
                    adapter.StartText != text || controller.StartText != text ||
                    adapter.LightImage != expectedLight)
                    throw new InvalidOperationException("StartButton view adapter lost its original label or optional Light binding: " + binding.Path);

                Component chooser = FindComponentByLocalId(canvas, binding.ChooserId);
                if (chooser == null)
                    throw new InvalidOperationException("The original chooser controller is missing: " + binding.Path);
                SerializedObject chooserSerialized = new SerializedObject(chooser);
                SerializedProperty startButton = chooserSerialized.FindProperty("startButton");
                if (startButton == null || startButton.objectReferenceValue != controller)
                    throw new InvalidOperationException("SeedChooser/ZombieChooser must retain the original StartButton controller reference: " + binding.Path);
            }

            if (canvas.GetComponentsInChildren<StartButton>(true).Length != 2 ||
                canvas.GetComponentsInChildren<StartButtonViewAdapter>(true).Length != 2)
                throw new InvalidOperationException("GameplayUI must contain exactly two StartButton controllers and two view adapters.");
        }

        private static void ValidateSavedYaml()
        {
            string yaml = File.ReadAllText(ScenePath);
            for (int i = 0; i < Bindings.Length; i++)
            {
                Binding binding = Bindings[i];
                string controller = FindYamlBlock(yaml, 114, binding.ControllerId);
                string adapter = FindYamlBlock(yaml, 114, binding.AdapterId);
                if (Regex.IsMatch(controller, @"(?m)^  StartText:") ||
                    !Regex.IsMatch(adapter, @"(?m)^  startText: \{fileID: " + binding.TextComponentId + @"\}$"))
                    throw new InvalidOperationException("Saved GameplayUI must move StartText to the adapter and preserve its exact Text component for " + binding.Path + ".");
            }
        }

        private static Component FindComponentByLocalId(GameObject root, long fileId)
        {
            MonoBehaviour[] components = root.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < components.Length; i++)
            {
                if (LocalFileId(components[i]) == fileId)
                    return components[i];
            }
            return null;
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            GameObject[] matches = Array.FindAll(scene.GetRootGameObjects(), root => root.name == name);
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
