using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Validates SetPanel's same-object view adapter and the original persistent UI events.
    /// </summary>
    public static class SetPanelPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const long CanvasId = 914;
        private const long UIManagerComponentId = 5764;
        private const long SetPanelGameObjectId = 1375;
        private const long SetPanelComponentId = 6204;
        private const long AdapterComponentId = 196579859;
        private const string AdapterGuid = "3f5a7b9d1e2c4486a0d3f5b7291c8e47";
        private const string UIManagerGuid = "8fee9c72e836bc0b2aee6c80f9b602fb";

        private static readonly string[] ExpectedEvents =
        {
            "4545:QuickChat1Btn", "1378516251:QuickChat2Btn", "1343088660:QuickChat3Btn",
            "1365277843:CloseSetPanel", "1522212017:BackMainScene", "464378720:DoClientQuit",
            "24077877:RestartScene", "1535995653:VolumeChange", "570697298:VolumeChange",
            "1904560101:FullScreenButton", "217569508:XSpeedButton", "1692962774:OpenMoreOption",
            "1794916331:MoreOptionBack", "1799661283:OpenGraphicsPage", "699656434:OpenHardPage",
            "3992:OpenQuickChatPage", "1963374854:OpenStatisticsPage", "604851317:FrameDisplayBtn",
            "527426271:CardSlectorBtn", "1195925873:LightningBtn", "1748352745:CDDownBtn",
            "4501:NormalSunBtn", "4292:SunUpBtn", "397420663:SlowSunBtn", "681113991:RainFogBtn",
            "1188742767:VsyncBtn", "833341252:FrameDownBtn", "1467634754:FrameUpBtn",
            "847663762:ResolutionDownBtn", "1489740187:ResolutionUpBtn", "805440583:OpenQuickChatBtn"
        };

        [MenuItem("Tools/PvZ/Validate SetPanel presentation adapter")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
            Debug.Log("[SetPanelPresentationMigration] PASS: 10 exact view bindings moved to the same-object adapter; FPS visibility is owned by UIManager; all 31 persistent SetPanel events preserved.");
        }

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();
            ValidateResolutionOptionsBehavior();
            ValidateFrameRateCatalogBehavior();
            ValidateControllerBindingFixture();
            ValidateSavedSceneYaml();

            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previousActiveScene == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved in-memory changes; refusing to close it for SetPanel save/reopen validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            Scene temporaryAnchor = default(Scene);
            try
            {
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("SetPanelPresentationMigration validation dirtied GameplayUI; refusing to serialize unrelated scene data during a read-only audit.");
                if (SceneManager.sceneCount <= 1)
                    temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before SetPanel disk-reopen validation.");
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                ValidateLoadedScene(scene);
            }
            finally
            {
                if (!wasLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
                if (temporaryAnchor.IsValid() && temporaryAnchor.isLoaded)
                    EditorSceneManager.CloseScene(temporaryAnchor, true);
                if (wasLoaded && wasActive && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.SetActiveScene(scene);
                else if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                    EditorSceneManager.SetActiveScene(previousActiveScene);
            }

            Debug.Log("[SetPanelPresentationMigration] PASS: exact 10 adapter targets, independent FPS visibility and 31 original persistent events verified after GameplayUI save/close/reopen.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type[] expectedTypes =
            {
                typeof(Slider), typeof(Slider), typeof(Text), typeof(Text), typeof(GameObject), typeof(GameObject),
                typeof(GameObject), typeof(GameObject), typeof(Image), typeof(Image)
            };
            string[] fieldNames =
            {
                "musicSlider", "soundSlider", "continueText", "continueText2", "backMenu", "restart",
                "clientQuit", "moreOption", "fullScreen", "x2Speed"
            };
            for (int i = 0; i < fieldNames.Length; i++)
            {
                FieldInfo field = typeof(SetPanelViewAdapter).GetField(fieldNames[i], flags);
                if (field == null || field.FieldType != expectedTypes[i] || !field.IsDefined(typeof(SerializeField), true))
                    throw new InvalidOperationException("SetPanel adapter field is missing or changed type: " + fieldNames[i]);
            }

            string[] controllerFields =
            {
                "MusicSlider", "SoundSlider", "ContinueText", "ContinueText2", "BackMenu", "Restart",
                "ClientQuit", "MoreOption", "FullScreen", "X2Speed"
            };
            foreach (string fieldName in controllerFields)
            {
                if (typeof(SetPanel).GetField(fieldName, flags) != null)
                    throw new InvalidOperationException("SetPanel controller still owns a serialized view field: " + fieldName);
                if (typeof(SetPanel).GetProperty(fieldName, flags) == null)
                    throw new InvalidOperationException("SetPanel controller lost its private view accessor: " + fieldName);
            }
            if (!typeof(ISetPanelView).IsAssignableFrom(typeof(SetPanelViewAdapter)) ||
                typeof(SetPanel).GetField("view", flags)?.FieldType != typeof(ISetPanelView))
                throw new InvalidOperationException("SetPanel view contract/provider composition is incomplete.");

            if (typeof(ISetPanelView).GetProperty("FrameDisObj") != null ||
                typeof(SetPanel).GetProperty("FrameDisObj", flags) != null ||
                !typeof(IFrameDisplayVisibility).IsAssignableFrom(typeof(FpsDisplayViewAdapter)) ||
                typeof(UIManager).GetMethod("ResolveFrameDisplayVisibility", flags) == null ||
                typeof(UIManager).GetMethod("SetFrameDisplayVisible", flags) == null)
                throw new InvalidOperationException("FPS visibility must be resolved independently from the inactive SetPanel view.");

            FieldInfo uiManagerOwner = typeof(UIManager).GetField("setPanelOwner", flags);
            PropertyInfo uiManagerProperty = typeof(UIManager).GetProperty("SetPanel", flags);
            if (uiManagerOwner?.FieldType != typeof(SetPanel) || uiManagerProperty?.PropertyType != typeof(SetPanel) ||
                typeof(UIManager).GetField("SetPanel", flags) != null ||
                typeof(UIManager).GetMethod("ResolveSetPanel", flags) == null)
                throw new InvalidOperationException("UIManager must resolve the inactive SetPanel controller at runtime instead of serializing a scene pointer.");

            string uiManagerSource = File.ReadAllText("Assets/Scripts/00_Core/UIManager.cs") + File.ReadAllText("Assets/Scripts/00_Core/UIManager.PresentationResolution.cs");
            string controller = File.ReadAllText("Assets/Scripts/05_UI/SetPanel.cs") +
                File.ReadAllText("Assets/Scripts/05_UI/SetPanel.DisplaySettings.cs") +
                File.ReadAllText("Assets/Scripts/05_UI/SetPanel.MoreOptions.cs") +
                File.ReadAllText("Assets/Scripts/05_UI/SetPanel.BattleFlow.cs") +
                File.ReadAllText("Assets/Scripts/05_UI/SetPanel.QuickChat.cs") +
                File.ReadAllText("Assets/Scripts/05_UI/SetPanel.SettingsActions.cs");
            string adapter = File.ReadAllText("Assets/Scripts/05_UI/SetPanelViewAdapter.cs");
            if (!uiManagerSource.Contains("ResolveSetPanel();") ||
                !uiManagerSource.Contains("ResolveFrameDisplayVisibility();") ||
                !uiManagerSource.Contains("GetComponentsInChildren<SetPanel>(true)") ||
                !uiManagerSource.Contains("GetComponentsInChildren<MonoBehaviour>(true)") ||
                !uiManagerSource.Contains("public SetPanel SetPanel => setPanelOwner;"))
                throw new InvalidOperationException("UIManager must discover the original inactive SetPanel component through its hierarchy.");
            if (!controller.Contains("OfType<ISetPanelView>()") ||
                !controller.Contains("Expected exactly one same-object SetPanel view provider") ||
                !controller.Contains("DisplayResolutionOptionsCatalog.Build(") ||
                !controller.Contains("DisplayResolutionOptionsCatalog.TryCycle(") ||
                !controller.Contains("DisplayResolutionOptionsCatalog.FindClosestIndex(") ||
                typeof(SetPanel).GetMethod("AddResolution", flags) != null ||
                typeof(SetPanel).GetMethod("FindResolutionIndex", flags) != null ||
                typeof(SetPanel).GetMethod("FindClosestResolutionIndex", flags) != null ||
                adapter.Contains("Awake(") || adapter.Contains("OnEnable("))
                throw new InvalidOperationException("SetPanel must resolve a unique same-object provider without adding adapter lifecycle behavior.");
        }

        private static void ValidateResolutionOptionsBehavior()
        {
            Resolution[] supported =
            {
                new Resolution { width = 1920, height = 1080 },
                new Resolution { width = 2560, height = 1440 },
                new Resolution { width = 1280, height = 720 },
                new Resolution { width = 640, height = 480 },
                new Resolution { width = 1920, height = 1080 }
            };
            var options = new System.Collections.Generic.List<Vector2Int>();
            DisplayResolutionOptionsCatalog.Build(
                options, false, false, supported, new Vector2Int(1366, 768), 1920, 1080);

            if (options.Count == 0 || options.Contains(new Vector2Int(2560, 1440)) ||
                options.Contains(new Vector2Int(640, 480)) ||
                options.FindAll(option => option == new Vector2Int(1920, 1080)).Count != 1 ||
                options[0] != new Vector2Int(800, 600) ||
                options[options.Count - 1] != new Vector2Int(1920, 1080))
                throw new InvalidOperationException("Windowed resolution options must be filtered, unique and sorted.");

            DisplayResolutionOptionsCatalog.Build(
                options, false, true, supported, new Vector2Int(1920, 1080), 1920, 1080);
            if (!options.Contains(new Vector2Int(2560, 1440)) || options.Contains(new Vector2Int(640, 480)))
                throw new InvalidOperationException("Fullscreen resolution options must retain supported oversized modes and reject invalid dimensions.");

            DisplayResolutionOptionsCatalog.Build(
                options, true, false, null, new Vector2Int(0, 0), 1920, 1080);
            if (options.Count != 5 || options[0] != new Vector2Int(960, 540) ||
                options[options.Count - 1] != new Vector2Int(1920, 1080))
                throw new InvalidOperationException("Mobile resolution choices must retain the five fixed render-scale presets.");

            DisplayResolutionOptionsCatalog.Build(
                options, false, true, null, new Vector2Int(0, 0), 1920, 1080);
            if (options.Count != 4 || options[0] != new Vector2Int(1280, 720) ||
                options[options.Count - 1] != new Vector2Int(1920, 1080))
                throw new InvalidOperationException("Empty desktop mode lists must retain the legacy fallback choices.");

            int exact = DisplayResolutionOptionsCatalog.FindIndex(options, 1300, 730);
            if (exact != -1 || DisplayResolutionOptionsCatalog.FindClosestIndex(options, 1300, 730) < 0)
                throw new InvalidOperationException("Resolution exact/nearest lookup must handle missing persisted choices.");

            options.Clear();
            options.Add(new Vector2Int(1280, 720));
            options.Add(new Vector2Int(1366, 768));
            options.Add(new Vector2Int(1920, 1080));
            if (!DisplayResolutionOptionsCatalog.TryCycle(options, 1366, 768, 1, out Vector2Int next) ||
                next != new Vector2Int(1920, 1080) ||
                !DisplayResolutionOptionsCatalog.TryCycle(options, 1366, 768, -1, out Vector2Int previous) ||
                previous != new Vector2Int(1280, 720) ||
                DisplayResolutionOptionsCatalog.TryCycle(null, 1920, 1080, 1, out _))
                throw new InvalidOperationException("Resolution navigation must wrap around and reject an empty list.");
        }

        private static void ValidateFrameRateCatalogBehavior()
        {
            var defaultSettings = new SaveClass.SettingSave();
            if (defaultSettings.FrameType != 0 || defaultSettings.isCardSelector)
                throw new InvalidOperationException("Fresh settings must default to 60 FPS and direct tap-to-place (hold selection disabled).");

            int[] expectedFps = { 60, 120, 160, 320, -1, 30 };
            for (int frameType = 0; frameType < expectedFps.Length; frameType++)
            {
                FrameRateOption option = FrameRateCatalog.Resolve(frameType);
                if (option.FrameType != frameType || option.TargetFrameRate != expectedFps[frameType] ||
                    string.IsNullOrEmpty(option.Label))
                    throw new InvalidOperationException("Frame-rate preset changed for persisted FrameType " + frameType + ".");
            }

            FrameRateOption invalid = FrameRateCatalog.Resolve(-1);
            if (invalid.FrameType != 0 || invalid.TargetFrameRate != 60 || invalid.Label != "60")
                throw new InvalidOperationException("Invalid frame-rate values must normalize to the default 60 FPS preset.");
        }

        private static void ValidateControllerBindingFixture()
        {
            GameObject root = new GameObject("SetPanelPresentationBindingFixture");
            try
            {
                SetPanelViewAdapter adapter = root.AddComponent<SetPanelViewAdapter>();
                const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
                object[] targets =
                {
                    CreateComponent<Slider>("MusicSlider", root.transform),
                    CreateComponent<Slider>("SoundSlider", root.transform),
                    CreateComponent<Text>("ContinueText", root.transform),
                    CreateComponent<Text>("ContinueText2", root.transform),
                    CreateObject("BackMenu", root.transform), CreateObject("Restart", root.transform),
                    CreateObject("ClientQuit", root.transform), CreateObject("MoreOption", root.transform),
                    CreateComponent<Image>("Fullscreen", root.transform),
                    CreateComponent<Image>("X2Speed", root.transform)
                };
                string[] fields =
                {
                    "musicSlider", "soundSlider", "continueText", "continueText2", "backMenu", "restart",
                    "clientQuit", "moreOption", "fullScreen", "x2Speed"
                };
                for (int i = 0; i < fields.Length; i++)
                    typeof(SetPanelViewAdapter).GetField(fields[i], privateInstance).SetValue(adapter, targets[i]);

                SetPanel panel = root.AddComponent<SetPanel>();
                MethodInfo awake = typeof(SetPanel).GetMethod("Awake", privateInstance);
                if (awake == null)
                    throw new InvalidOperationException("SetPanel Awake lifecycle entry point is missing.");
                awake.Invoke(panel, null);
                FieldInfo viewField = typeof(SetPanel).GetField("view", privateInstance);
                if (viewField == null || !ReferenceEquals(viewField.GetValue(panel), adapter))
                    throw new InvalidOperationException("SetPanel Awake did not resolve its same-object view provider.");

                string[] properties =
                {
                    "MusicSlider", "SoundSlider", "ContinueText", "ContinueText2", "BackMenu", "Restart",
                    "ClientQuit", "MoreOption", "FullScreen", "X2Speed"
                };
                for (int i = 0; i < properties.Length; i++)
                {
                    PropertyInfo property = typeof(SetPanel).GetProperty(properties[i], privateInstance);
                    if (property == null || !ReferenceEquals(property.GetValue(panel), targets[i]))
                        throw new InvalidOperationException("SetPanel controller resolved a different view target: " + properties[i]);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void ValidateSavedSceneYaml()
        {
            string yaml = File.ReadAllText(ScenePath).Replace("\r\n", "\n").Replace('\r', '\n');
            string panelObject = FindYamlBlock(yaml, 1, SetPanelGameObjectId);
            string uiManager = FindYamlBlock(yaml, 114, UIManagerComponentId);
            string controller = FindYamlBlock(yaml, 114, SetPanelComponentId);
            string adapter = FindYamlBlock(yaml, 114, AdapterComponentId);
            if (!panelObject.Contains("- component: {fileID: " + AdapterComponentId + "}") ||
                !panelObject.Contains("m_Name: SetPanel") || !panelObject.Contains("m_IsActive: 0") ||
                !controller.Contains("guid: 607870a8075b0994f70a2fda1e74dd46") ||
                !controller.Contains("m_GameObject: {fileID: " + SetPanelGameObjectId + "}") ||
                !uiManager.Contains("guid: " + UIManagerGuid + ", type: 3}") ||
                Regex.IsMatch(uiManager, @"(?m)^  SetPanel:") ||
                Regex.IsMatch(controller, @"(?m)^  (?:MusicSlider|SoundSlider|ContinueText|ContinueText2|BackMenu|Restart|ClientQuit|MoreOption|FullScreen|X2Speed):") ||
                !controller.Contains("isOpen: 0") || !controller.Contains("FrameType: 0") ||
                !adapter.Contains("guid: " + AdapterGuid) ||
                !adapter.Contains("m_GameObject: {fileID: " + SetPanelGameObjectId + "}") ||
                Regex.IsMatch(adapter, @"(?m)^  frameDisObj:"))
                throw new InvalidOperationException("GameplayUI SetPanel controller/adapter identity or retained runtime state changed.");

            string[] expectedBindings =
            {
                "musicSlider: {fileID: 1535995653}", "soundSlider: {fileID: 570697298}",
                "continueText: {fileID: 800631389}", "continueText2: {fileID: 73222524}",
                "backMenu: {fileID: 745}", "restart: {fileID: 1016}", "clientQuit: {fileID: 1425}",
                "moreOption: {fileID: 1242}",
                "fullScreen: {fileID: 1904560102}", "x2Speed: {fileID: 217569509}"
            };
            foreach (string binding in expectedBindings)
            {
                if (!adapter.Contains(binding))
                    throw new InvalidOperationException("SetPanel adapter lost an original scene binding: " + binding);
            }
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for SetPanel presentation validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "Canvas");
            if (canvas == null || LocalFileId(canvas) != CanvasId)
                throw new InvalidOperationException("GameplayUI Canvas root identity changed.");

            SetPanel[] panels = canvas.GetComponentsInChildren<SetPanel>(true);
            SetPanelViewAdapter[] adapters = canvas.GetComponentsInChildren<SetPanelViewAdapter>(true);
            if (panels.Length != 1 || LocalFileId(panels[0]) != SetPanelComponentId ||
                LocalFileId(panels[0].gameObject) != SetPanelGameObjectId || panels[0].gameObject.activeSelf ||
                adapters.Length != 1 || LocalFileId(adapters[0]) != AdapterComponentId ||
                LocalFileId(adapters[0].gameObject) != SetPanelGameObjectId)
                throw new InvalidOperationException("Reopened GameplayUI must retain one inactive SetPanel and one same-object view adapter.");

            UIManager[] managers = canvas.GetComponents<UIManager>();
            if (managers.Length != 1 || LocalFileId(managers[0]) != UIManagerComponentId)
                throw new InvalidOperationException("GameplayUI must retain the original UIManager component on Canvas.");
            MethodInfo resolver = typeof(UIManager).GetMethod("ResolveSetPanel", BindingFlags.Instance | BindingFlags.NonPublic);
            if (resolver == null)
                throw new InvalidOperationException("UIManager SetPanel resolver is missing.");
            resolver.Invoke(managers[0], null);
            FieldInfo owner = typeof(UIManager).GetField("setPanelOwner", BindingFlags.Instance | BindingFlags.NonPublic);
            PropertyInfo property = typeof(UIManager).GetProperty("SetPanel", BindingFlags.Instance | BindingFlags.Public);
            if (owner == null || !ReferenceEquals(owner.GetValue(managers[0]), panels[0]) ||
                property == null || !ReferenceEquals(property.GetValue(managers[0], null), panels[0]))
                throw new InvalidOperationException("UIManager did not resolve the original inactive SetPanel controller.");
            SerializedObject serializedManager = new SerializedObject(managers[0]);
            if (serializedManager.FindProperty("SetPanel") != null)
                throw new InvalidOperationException("UIManager must not retain a serialized SetPanel field.");

            SerializedObject serialized = new SerializedObject(adapters[0]);
            AssertReference(serialized, "musicSlider", 1535995653);
            AssertReference(serialized, "soundSlider", 570697298);
            AssertReference(serialized, "continueText", 800631389);
            AssertReference(serialized, "continueText2", 73222524);
            AssertReference(serialized, "backMenu", 745);
            AssertReference(serialized, "restart", 1016);
            AssertReference(serialized, "clientQuit", 1425);
            AssertReference(serialized, "moreOption", 1242);
            AssertReference(serialized, "fullScreen", 1904560102);
            AssertReference(serialized, "x2Speed", 217569509);

            List<string> actualEvents = CapturePersistentEvents(canvas, panels[0]);
            Array.Sort(ExpectedEvents, StringComparer.Ordinal);
            actualEvents.Sort(StringComparer.Ordinal);
            if (!actualEvents.SequenceEqual(ExpectedEvents.Select(item => item + ":RuntimeOnly"), StringComparer.Ordinal))
                throw new InvalidOperationException("SetPanel's 31 persistent Button/Slider events changed target, method, source component or RuntimeOnly state.");
        }

        private static List<string> CapturePersistentEvents(GameObject canvas, SetPanel panel)
        {
            List<string> result = new List<string>();
            foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
                CaptureEvent(button.onClick, button, panel, result);
            foreach (Slider slider in canvas.GetComponentsInChildren<Slider>(true))
                CaptureEvent(slider.onValueChanged, slider, panel, result);
            return result;
        }

        private static void CaptureEvent(UnityEventBase unityEvent, Component source, SetPanel panel, List<string> result)
        {
            for (int i = 0; i < unityEvent.GetPersistentEventCount(); i++)
            {
                if (!ReferenceEquals(unityEvent.GetPersistentTarget(i), panel))
                    continue;
                result.Add(LocalFileId(source) + ":" + unityEvent.GetPersistentMethodName(i) + ":" +
                    unityEvent.GetPersistentListenerState(i));
            }
        }

        private static void AssertReference(SerializedObject serialized, string propertyName, long expectedId)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || property.objectReferenceValue == null || LocalFileId(property.objectReferenceValue) != expectedId)
                throw new InvalidOperationException("SetPanel adapter reference changed: " + propertyName);
        }

        private static T CreateComponent<T>(string name, Transform parent) where T : Component
        {
            GameObject target = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(T));
            target.transform.SetParent(parent, false);
            return target.GetComponent<T>();
        }

        private static GameObject CreateObject(string name, Transform parent)
        {
            GameObject target = new GameObject(name);
            target.transform.SetParent(parent, false);
            return target;
        }

        private static long LocalFileId(UnityEngine.Object target)
        {
            string[] parts = GlobalObjectId.GetGlobalObjectIdSlow(target).ToString().Split('-');
            if (parts.Length < 3 || !long.TryParse(parts[parts.Length - 2], out long fileId))
                throw new InvalidOperationException("Could not resolve a stable scene fileID for " + target.name + ".");
            return fileId;
        }

        private static string FindYamlBlock(string yaml, int classId, long fileId)
        {
            Match match = Regex.Match(yaml, @"(?ms)^--- !u!" + classId + @" &" + fileId + @"\n.*?(?=^--- !u!|\z)");
            if (!match.Success)
                throw new InvalidOperationException("Could not find GameplayUI YAML block " + classId + "/" + fileId + ".");
            return match.Value;
        }
    }
}
