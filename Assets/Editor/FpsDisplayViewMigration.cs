using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pavo.EditorAudit
{
    public static class FpsDisplayViewMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string ControllerGuid = "fa9da8a3430b7746b0801902efaaf87a";
        private const string TextGuid = "5f7201a12d95ffc409449d95f23cf332";
        private const string AdapterGuid = "d382d91c2a9d4b89906f80dea027d56f";
        private const long GameObjectId = 954;
        private const long ControllerId = 5801;
        private const long TextId = 5802;
        private const long AdapterId = 196580120;
        private const long UIManagerId = 5764;

        [MenuItem("Tools/PvZ/Validate FpsDisplay presentation view port")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
        }

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();
            ValidateCompatibilityFixture();
            ValidateVisibilityResolutionFixture();
            ValidateSceneRoundTrip();
            ValidateSavedYaml();
            Debug.Log("[FpsDisplayViewMigration] PASS: FPS calculation/Text remain on their original components; UIManager resolves independent FrameDisplay visibility before GameManager loads settings.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo viewField = typeof(FpsDisplay).GetField("view", flags);
            if (typeof(FpsDisplay).GetField("fpsText", flags) != null ||
                viewField == null || viewField.FieldType != typeof(IFpsDisplayView) || !viewField.IsNotSerialized ||
                !typeof(IFpsDisplayView).IsAssignableFrom(typeof(FpsDisplayViewAdapter)) ||
                !typeof(IFrameDisplayVisibility).IsAssignableFrom(typeof(FpsDisplayViewAdapter)) ||
                typeof(FpsDisplay).GetMethod("Start", flags) == null || typeof(FpsDisplay).GetMethod("Update", flags) == null)
                throw new InvalidOperationException("FpsDisplay must retain its lifecycle callbacks and resolve a non-serialized view provider.");

            string source = File.ReadAllText("Assets/Scripts/05_UI/FpsDisplay.cs");
            if (!source.Contains("Time.deltaTime") || !source.Contains("Time.timeScale") ||
                !source.Contains("_accum") || !source.Contains("_frames") || !source.Contains("fpsFormat") ||
                !source.Contains("Debug.LogWarning"))
                throw new InvalidOperationException("FpsDisplay timing, FPS calculation or missing-Text warning behavior changed.");

            if (typeof(FpsDisplayViewAdapter).GetMethod("Awake", flags) != null ||
                typeof(FpsDisplayViewAdapter).GetMethod("Start", flags) != null ||
                typeof(FpsDisplayViewAdapter).GetMethod("OnEnable", flags) != null ||
                typeof(FpsDisplayViewAdapter).GetMethod("OnDisable", flags) != null)
                throw new InvalidOperationException("FpsDisplayViewAdapter must remain lifecycle-free.");

            if (typeof(FpsDisplayViewAdapter).GetMethod("SetVisible", flags) == null ||
                typeof(UIManager).GetMethod("ResolveFrameDisplayVisibility", flags) == null ||
                typeof(UIManager).GetMethod("SetFrameDisplayVisible", flags) == null)
                throw new InvalidOperationException("FPS visibility must be independently controlled through the UIManager-resolved adapter contract.");

            string uiManagerSource = File.ReadAllText("Assets/Scripts/00_Core/UIManager.cs") + File.ReadAllText("Assets/Scripts/00_Core/UIManager.PresentationResolution.cs");
            string gameManagerSource = File.ReadAllText("Assets/Scripts/00_Core/GameManager.cs") +
                File.ReadAllText("Assets/Scripts/00_Core/GameManager.Startup.cs");
            string setPanelSource = File.ReadAllText("Assets/Scripts/05_UI/SetPanel.cs") +
                File.ReadAllText("Assets/Scripts/05_UI/SetPanel.DisplaySettings.cs");
            if (!uiManagerSource.Contains("ResolveFrameDisplayVisibility();") ||
                !gameManagerSource.Contains("LoadSetting();") ||
                !gameManagerSource.Contains("UIManager.Instance.SetPanel.SaveInit(setting)") ||
                !setPanelSource.Contains("UIManager.Instance.SetFrameDisplayVisible(isDisFrame)"))
                throw new InvalidOperationException("Startup settings must reach the FPS visibility adapter through UIManager, independently of SetPanel.Awake.");
        }

        private static void ValidateCompatibilityFixture()
        {
            GameObject owner = new GameObject("FpsDisplay view fixture", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            GameObject missingTextOwner = new GameObject("FpsDisplay missing Text fixture", typeof(RectTransform));
            owner.SetActive(false);
            missingTextOwner.SetActive(false);
            try
            {
                Text text = owner.GetComponent<Text>();
                FpsDisplayViewAdapter adapter = owner.AddComponent<FpsDisplayViewAdapter>();
                FpsDisplay controller = owner.AddComponent<FpsDisplay>();
                MethodInfo start = typeof(FpsDisplay).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic);
                if (start == null)
                    throw new InvalidOperationException("FpsDisplay Start callback is missing.");
                start.Invoke(controller, null);
                if (!adapter.HasText || adapter.TextComponent != text)
                    throw new InvalidOperationException("FpsDisplay did not resolve its original same-object Text.");

                adapter.SetText("60 FPS");
                if (text.text != "60 FPS")
                    throw new InvalidOperationException("FpsDisplay view adapter did not update the Text component.");

                adapter.SetVisible(true);
                if (!owner.activeSelf)
                    throw new InvalidOperationException("FPS visibility adapter did not activate its own display GameObject.");
                adapter.SetVisible(false);
                if (owner.activeSelf)
                    throw new InvalidOperationException("FPS visibility adapter did not deactivate its own display GameObject.");

                FpsDisplayViewAdapter missingTextAdapter = missingTextOwner.AddComponent<FpsDisplayViewAdapter>();
                missingTextOwner.AddComponent<FpsDisplay>();
                missingTextAdapter.ResolveText();
                missingTextAdapter.SetText("ignored");
                if (missingTextAdapter.HasText || missingTextAdapter.TextComponent != null)
                    throw new InvalidOperationException("FpsDisplay missing-Text no-op behavior changed.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(owner);
                UnityEngine.Object.DestroyImmediate(missingTextOwner);
            }
        }

        private static void ValidateVisibilityResolutionFixture()
        {
            GameObject canvas = new GameObject("FrameDisplay visibility Canvas fixture");
            canvas.SetActive(false);
            try
            {
                UIManager manager = canvas.AddComponent<UIManager>();
                GameObject display = new GameObject("FrameDisplay fixture", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                display.transform.SetParent(canvas.transform, false);
                display.SetActive(false);
                display.AddComponent<FpsDisplayViewAdapter>();

                MethodInfo resolver = typeof(UIManager).GetMethod(
                    "ResolveFrameDisplayVisibility",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                if (resolver == null)
                    throw new InvalidOperationException("UIManager FPS visibility resolver is missing.");
                resolver.Invoke(manager, null);

                manager.SetFrameDisplayVisible(true);
                if (!display.activeSelf)
                    throw new InvalidOperationException("UIManager did not activate the inactive FPS display provider.");
                manager.SetFrameDisplayVisible(false);
                if (display.activeSelf)
                    throw new InvalidOperationException("UIManager did not deactivate the FPS display provider.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvas);
            }
        }

        private static void ValidateSceneRoundTrip()
        {
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved changes; refusing to close it for FpsDisplay validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            Scene anchor = default(Scene);
            try
            {
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("FpsDisplay validation must not modify GameplayUI.");
                if (SceneManager.sceneCount <= 1)
                    anchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before FpsDisplay saved-YAML reopen validation.");
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("FpsDisplay saved-scene validation dirtied GameplayUI.");
            }
            finally
            {
                if (!wasLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
                if (anchor.IsValid() && anchor.isLoaded)
                    EditorSceneManager.CloseScene(anchor, true);
                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                    EditorSceneManager.SetActiveScene(previousActiveScene);
                else if (wasLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.SetActiveScene(scene);
            }
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not opened for FpsDisplay validation.");

            FpsDisplay[] controllers = FindAllControllers(scene);
            if (controllers.Length != 1 || LocalSceneId(controllers[0]) != ControllerId || LocalSceneId(controllers[0].gameObject) != GameObjectId)
                throw new InvalidOperationException("GameplayUI must retain the original single FpsDisplay component.");

            FpsDisplay controller = controllers[0];
            FpsDisplayViewAdapter[] adapters = controller.GetComponents<FpsDisplayViewAdapter>();
            Text expectedText = controller.GetComponent<Text>();
            if (adapters.Length != 1 || LocalSceneId(adapters[0]) != AdapterId || expectedText == null ||
                LocalSceneId(expectedText) != TextId || adapters[0].gameObject != controller.gameObject)
                throw new InvalidOperationException("FpsDisplay adapter or Text component identity changed.");

            adapters[0].ResolveText();
            if (!adapters[0].HasText || adapters[0].TextComponent != expectedText)
                throw new InvalidOperationException("FpsDisplay adapter did not resolve the original same-object Text.");

            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "Canvas");
            UIManager[] managers = canvas != null ? canvas.GetComponents<UIManager>() : Array.Empty<UIManager>();
            IFrameDisplayVisibility[] visibilityProviders = canvas != null
                ? canvas.GetComponentsInChildren<MonoBehaviour>(true).OfType<IFrameDisplayVisibility>().ToArray()
                : Array.Empty<IFrameDisplayVisibility>();
            if (managers.Length != 1 || LocalSceneId(managers[0]) != UIManagerId ||
                visibilityProviders.Length != 1 || !ReferenceEquals(visibilityProviders[0], adapters[0]))
                throw new InvalidOperationException("GameplayUI must expose its original FrameDisplay adapter as the single UIManager visibility provider.");

            MethodInfo visibilityResolver = typeof(UIManager).GetMethod(
                "ResolveFrameDisplayVisibility",
                BindingFlags.Instance | BindingFlags.NonPublic);
            visibilityResolver?.Invoke(managers[0], null);
            FieldInfo visibilityOwner = typeof(UIManager).GetField(
                "frameDisplayVisibilityOwner",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (visibilityResolver == null || visibilityOwner == null ||
                !ReferenceEquals(visibilityOwner.GetValue(managers[0]), adapters[0]))
                throw new InvalidOperationException("UIManager did not resolve the original inactive/active FrameDisplay visibility adapter.");

            SerializedObject serialized = new SerializedObject(controller);
            if (serialized.FindProperty("fpsText") != null || serialized.FindProperty("view") != null)
                throw new InvalidOperationException("FpsDisplay must not serialize runtime view bindings.");
        }

        private static void ValidateSavedYaml()
        {
            string yaml = File.ReadAllText(ScenePath);
            string controller = FindYamlBlock(yaml, 114, ControllerId);
            string text = FindYamlBlock(yaml, 114, TextId);
            string adapter = FindYamlBlock(yaml, 114, AdapterId);
            string owner = FindYamlBlock(yaml, 1, GameObjectId);
            string uiManager = FindYamlBlock(yaml, 114, UIManagerId);
            if (!controller.Contains("guid: " + ControllerGuid) ||
                !text.Contains("guid: " + TextGuid) ||
                !adapter.Contains("guid: " + AdapterGuid) ||
                !adapter.Contains("m_GameObject: {fileID: " + GameObjectId + "}") ||
                !uiManager.Contains("guid: 8fee9c72e836bc0b2aee6c80f9b602fb") ||
                owner.Split(new[] { "  - component: {fileID: " + AdapterId + "}" }, StringSplitOptions.None).Length != 2)
                throw new InvalidOperationException("Saved FpsDisplay controller, Text, adapter or owner component identity changed.");

            if (Regex.Matches(yaml, @"(?m)^  m_Script: \{fileID: 11500000, guid: " + AdapterGuid + @",").Count != 1)
                throw new InvalidOperationException("GameplayUI must contain exactly one FpsDisplay view adapter.");
        }

        private static FpsDisplay[] FindAllControllers(Scene scene)
        {
            System.Collections.Generic.List<FpsDisplay> result = new System.Collections.Generic.List<FpsDisplay>();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                result.AddRange(roots[i].GetComponentsInChildren<FpsDisplay>(true));
            return result.ToArray();
        }

        private static long LocalSceneId(UnityEngine.Object target)
        {
            string[] parts = GlobalObjectId.GetGlobalObjectIdSlow(target).ToString().Split('-');
            if (parts.Length < 3 || !long.TryParse(parts[parts.Length - 2], out long id))
                throw new InvalidOperationException("Could not resolve stable scene fileID for " + target.name + ".");
            return id;
        }

        private static string FindYamlBlock(string yaml, int classId, long fileId)
        {
            Match match = Regex.Match(yaml, @"(?ms)^--- !u!" + classId + @" &" + fileId + @"\r?\n.*?(?=^--- !u!|\z)");
            if (!match.Success)
                throw new InvalidOperationException("Could not find YAML block " + classId + "/" + fileId + ".");
            return match.Value;
        }
    }
}
