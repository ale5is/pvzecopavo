using System;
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
    /// Validates Timetable's same-object weather/time view adapter, including calls made before its inactive hierarchy is enabled.
    /// </summary>
    public static class TimetablePresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const long CanvasId = 914;
        private const long TimetableGameObjectId = 1367;
        private const long TimetableComponentId = 6193;
        private const long AdapterComponentId = 196579865;
        private const long WeatherPresentationAdapterId = 196579829;
        private const string ControllerGuid = "8d2be01024b744008df5d54305a69549";
        private const string AdapterGuid = "d36bfed5d0114028ae6dad2c649bd770";

        private static readonly string[] ControllerViewFields =
        {
            "TimeText", "WeatherText", "TemperatureText", "WindText", "WindPointer",
            "TemptMeter", "CurrWeather", "NextWeather", "NextWeatherText", "NextWeather2", "NextWeather2Text"
        };

        private static readonly string[] AdapterFields =
        {
            "timeText", "weatherText", "temperatureText", "windText", "windPointer",
            "temperatureMeter", "currentWeather", "nextWeather", "nextWeatherText", "nextWeather2", "nextWeather2Text"
        };

        private static readonly long[] TargetIds =
        {
            4790, 1370891949, 1251857427, 1886223270, 4807,
            1041341942, 889728513, 1656155659, 1153165809, 528173925, 1141013865
        };

        [MenuItem("Tools/PvZ/Validate Timetable view adapter")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
            Debug.Log("[TimetablePresentationMigration] PASS: eleven weather/time view bindings moved to the same-object adapter; lazy inactive-hierarchy dispatch and GameplayUI save/reopen preserved.");
        }

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();
            ValidateWeatherCatalogBehavior();
            ValidateBindingFixture();
            ValidateSavedSceneYaml();

            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previousActiveScene == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved in-memory changes; refusing to close it for Timetable view save/reopen validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            Scene temporaryAnchor = default(Scene);
            try
            {
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("TimetablePresentationMigration validation dirtied GameplayUI; refusing to serialize unrelated scene data during a read-only audit.");
                if (SceneManager.sceneCount <= 1)
                    temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before Timetable view disk-reopen validation.");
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

            Debug.Log("[TimetablePresentationMigration] PASS: eleven exact view targets, lazy inactive-hierarchy calls, controller settings, WeatherPresentationAdapter binding and GameplayUI save/close/reopen verified.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (string field in ControllerViewFields)
            {
                if (typeof(Timetable).GetField(field, flags) != null)
                    throw new InvalidOperationException("Timetable still serializes its old view field: " + field);
            }

            FieldInfo viewField = typeof(Timetable).GetField("view", flags);
            PropertyInfo viewProperty = typeof(Timetable).GetProperty("View", flags);
            if (viewField == null || viewField.FieldType != typeof(ITimetableView) ||
                viewProperty == null || viewProperty.PropertyType != typeof(ITimetableView) ||
                !typeof(ITimetableView).IsAssignableFrom(typeof(TimetableViewAdapter)) ||
                !typeof(IMapFocusPresentation).IsAssignableFrom(typeof(Timetable)))
                throw new InvalidOperationException("Timetable must consume the same-object ITimetableView contract and retain map-focus presentation ownership.");

            foreach (string field in AdapterFields)
            {
                FieldInfo adapterField = typeof(TimetableViewAdapter).GetField(field, flags);
                if (adapterField == null || !adapterField.IsDefined(typeof(SerializeField), true))
                    throw new InvalidOperationException("TimetableViewAdapter is missing its serialized view target: " + field);
            }

            if (typeof(TimetableViewAdapter).GetMethod("Awake", flags) != null ||
                typeof(TimetableViewAdapter).GetMethod("OnEnable", flags) != null)
                throw new InvalidOperationException("TimetableViewAdapter must remain lifecycle-neutral because the controller is called while hierarchy-inactive.");

            string controller = File.ReadAllText("Assets/Scripts/01_Gameplay/World/Timetable.cs");
            string adapter = File.ReadAllText("Assets/Scripts/05_UI/TimetableViewAdapter.cs");
            string weatherPort = File.ReadAllText("Assets/Scripts/05_UI/WeatherPresentationAdapter.cs");
            if (controller.Contains("UnityEngine.UI") ||
                !controller.Contains("if (!viewResolved)") ||
                !controller.Contains("ResolveView();") ||
                !controller.Contains("GetComponents<MonoBehaviour>()") ||
                !controller.Contains("OfType<ITimetableView>().ToArray()") ||
                !controller.Contains("viewResolved = true;") ||
                !controller.Contains("view.SetCurrentWeather(") ||
                !controller.Contains("view.SetWeatherReport(") ||
                !controller.Contains("view.SetTemperature(") ||
                !controller.Contains("TimetableWeatherCatalog.ResolveCurrent(") ||
                !controller.Contains("TimetableWeatherCatalog.ResolveReport(") ||
                !adapter.Contains("MonoBehaviour, ITimetableView") ||
                !weatherPort.Contains("public void UpdateTime(int time)") ||
                !weatherPort.Contains("timetable.UpdateTime(time)") ||
                !weatherPort.Contains("timetable.UpdateWeather()") ||
                !weatherPort.Contains("timetable.UpdateWeatherReport()"))
                throw new InvalidOperationException("Timetable must lazily discover its view and preserve the existing weather presentation port calls.");

            foreach (string method in new[] { "UpdateTime", "UpdateWeather", "UpdateWeatherReport", "UpdateFocusedMap", "UpdateTempt", "LvReset", "ClientSyn" })
            {
                if (typeof(Timetable).GetMethod(method, flags) == null)
                    throw new InvalidOperationException("Timetable compatibility method was removed: " + method);
            }
        }

        private static void ValidateWeatherCatalogBehavior()
        {
            NormalSpriteCatalog sprites = ScriptableObject.CreateInstance<NormalSpriteCatalog>();
            Texture2D texture = new Texture2D(1, 1);
            Sprite[] icons = new Sprite[13];
            try
            {
                for (int i = 0; i < icons.Length; i++)
                    icons[i] = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));

                sprites.NoWeather = icons[0];
                sprites.Clear = icons[1];
                sprites.SmallRain = icons[2];
                sprites.MidRain = icons[3];
                sprites.BigRain = icons[4];
                sprites.ThunderRain = icons[5];
                sprites.SmallSnow = icons[6];
                sprites.MidSnow = icons[7];
                sprites.BigSnow = icons[8];
                sprites.SmallHail = icons[9];
                sprites.MidHail = icons[10];
                sprites.BigHail = icons[11];
                sprites.Wind = icons[12];

                var state = new TimetableWeatherStateFixture();
                AssertCurrentWeather(state, sprites, "雷雨", icons[5], true, 8, 8, 3);
                AssertCurrentWeather(state, sprites, "小雨", icons[2], false, 1, 0, 0);
                AssertCurrentWeather(state, sprites, "中雨", icons[3], false, 5, 0, 0);
                AssertCurrentWeather(state, sprites, "大雨", icons[3], false, 8, 0, 0);
                AssertCurrentWeather(state, sprites, "小雪", icons[6], false, 0, 1, 0);
                AssertCurrentWeather(state, sprites, "中雪", icons[7], false, 0, 5, 0);
                AssertCurrentWeather(state, sprites, "大雪", icons[8], false, 0, 8, 0);
                AssertCurrentWeather(state, sprites, "轻雹", icons[9], false, 0, 0, 1);
                AssertCurrentWeather(state, sprites, "中雹", icons[10], false, 0, 0, 5);
                AssertCurrentWeather(state, sprites, "重雹", icons[11], false, 0, 0, 8);
                AssertCurrentWeather(state, sprites, "晴朗", icons[1], false, 0, 0, 0);

                AssertWeatherReport(WeatherType.Nope, 0, sprites, icons[0], "", true);
                AssertWeatherReport(WeatherType.Clear, 0, sprites, icons[1], "", true);
                AssertWeatherReport(WeatherType.Rain, 4, sprites, icons[2], "", true);
                AssertWeatherReport(WeatherType.Rain, 5, sprites, icons[3], "", true);
                AssertWeatherReport(WeatherType.Thunder, 0, sprites, icons[5], "", true);
                AssertWeatherReport(WeatherType.Snow, 4, sprites, icons[6], "", true);
                AssertWeatherReport(WeatherType.Snow, 5, sprites, icons[7], "", true);
                AssertWeatherReport(WeatherType.Snow, 8, sprites, icons[8], "", true);
                AssertWeatherReport(WeatherType.Wind, 9, sprites, icons[12], "9", true);
                AssertWeatherReport(WeatherType.Hail, 4, sprites, icons[9], "", true);
                AssertWeatherReport(WeatherType.Hail, 5, sprites, icons[10], "", true);
                AssertWeatherReport(WeatherType.Hail, 8, sprites, icons[11], "", true);
                AssertWeatherReport((WeatherType)99, 1, sprites, null, "", false);

                CurrentWeatherPresentation empty = TimetableWeatherCatalog.ResolveCurrent(null, sprites);
                if (empty.Label != null || empty.Icon != null || empty.WindText != null)
                    throw new InvalidOperationException("Null weather state must produce an empty current-weather presentation.");
            }
            finally
            {
                foreach (Sprite icon in icons)
                {
                    if (icon != null)
                        UnityEngine.Object.DestroyImmediate(icon);
                }
                UnityEngine.Object.DestroyImmediate(texture);
                UnityEngine.Object.DestroyImmediate(sprites);
            }
        }

        private static void AssertCurrentWeather(
            TimetableWeatherStateFixture state,
            NormalSpriteCatalog sprites,
            string expectedLabel,
            Sprite expectedIcon,
            bool thunder,
            int rain,
            int snow,
            int hail)
        {
            state.IsThunder = thunder;
            state.RainScale = rain;
            state.SnowScale = snow;
            state.HailScale = hail;
            state.WindScale = 3;
            CurrentWeatherPresentation result = TimetableWeatherCatalog.ResolveCurrent(state, sprites);
            if (result.Label != expectedLabel || result.Icon != expectedIcon || result.WindText != "3")
                throw new InvalidOperationException("Current weather mapping changed for " + expectedLabel + ".");
        }

        private static void AssertWeatherReport(
            WeatherType type,
            int scale,
            NormalSpriteCatalog sprites,
            Sprite expectedIcon,
            string expectedText,
            bool expectedUpdateIcon)
        {
            WeatherReportPresentation result = TimetableWeatherCatalog.ResolveReport(type, scale, sprites);
            if (result.Icon != expectedIcon || result.Text != expectedText || result.UpdateIcon != expectedUpdateIcon)
                throw new InvalidOperationException("Weather forecast mapping changed for " + type + " at scale " + scale + ".");
        }

        private sealed class TimetableWeatherStateFixture : IWeatherStateProvider
        {
            public int RainScale { get; set; }
            public int SnowScale { get; set; }
            public int HailScale { get; set; }
            public int WindScale { get; set; }
            public bool IsThunder { get; set; }
            public int Time { get; set; }
            public bool WindTowardRight { get; set; }

            public bool TryGetCurrentTemperature(out float temperature)
            {
                temperature = 0f;
                return false;
            }
        }

        private static void ValidateBindingFixture()
        {
            Timetable previousInstance = Timetable.Instance;
            GameObject root = new GameObject("TimetableViewBindingFixture");
            root.SetActive(false);
            Texture2D texture = null;
            Sprite sprite = null;
            try
            {
                Text time = CreateText(root, "TimeText");
                Text weather = CreateText(root, "WeatherText");
                Text temperature = CreateText(root, "TemperatureText");
                Text wind = CreateText(root, "WindText");
                Text nextText = CreateText(root, "NextWeatherText");
                Text nextText2 = CreateText(root, "NextWeather2Text");
                Image temperatureMeter = CreateImage(root, "TemperatureMeter");
                Image currentWeather = CreateImage(root, "CurrentWeather");
                Image nextWeather = CreateImage(root, "NextWeather");
                Image nextWeather2 = CreateImage(root, "NextWeather2");
                RectTransform windPointer = CreateRectTransform(root, "WindPointer");

                TimetableViewAdapter adapter = root.AddComponent<TimetableViewAdapter>();
                SerializedObject serialized = new SerializedObject(adapter);
                SetReference(serialized, "timeText", time);
                SetReference(serialized, "weatherText", weather);
                SetReference(serialized, "temperatureText", temperature);
                SetReference(serialized, "windText", wind);
                SetReference(serialized, "windPointer", windPointer);
                SetReference(serialized, "temperatureMeter", temperatureMeter);
                SetReference(serialized, "currentWeather", currentWeather);
                SetReference(serialized, "nextWeather", nextWeather);
                SetReference(serialized, "nextWeatherText", nextText);
                SetReference(serialized, "nextWeather2", nextWeather2);
                SetReference(serialized, "nextWeather2Text", nextText2);
                serialized.ApplyModifiedPropertiesWithoutUndo();

                Timetable controller = root.AddComponent<Timetable>();
                controller.UpdateTime(125);
                FieldInfo viewField = typeof(Timetable).GetField("view", BindingFlags.Instance | BindingFlags.NonPublic);
                if (time.text != "02:05" || viewField == null || !ReferenceEquals(viewField.GetValue(controller), adapter))
                    throw new InvalidOperationException("Timetable did not lazily resolve and dispatch UpdateTime before its inactive hierarchy was enabled.");

                ITimetableView view = adapter;
                if (!view.HasWindPointer || !view.HasCurrentWeatherTargets || !view.HasTemperatureTargets)
                    throw new InvalidOperationException("TimetableViewAdapter did not expose the complete original view targets.");

                texture = new Texture2D(1, 1);
                sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
                view.SetWindAngle(45f);
                view.SetCurrentWeather("晴朗", sprite, "3");
                if (Mathf.Abs(Mathf.DeltaAngle(windPointer.eulerAngles.z, 45f)) > 0.01f ||
                    weather.text != "晴朗" || currentWeather.sprite != sprite || wind.text != "3")
                    throw new InvalidOperationException("TimetableViewAdapter current weather or wind presentation did not update the original targets.");

                nextText.text = "old";
                nextText2.text = "old2";
                view.ClearWeatherReportText();
                view.SetWeatherReport(0, sprite, "4", true);
                view.SetWeatherReport(0, null, "", false);
                if (nextText.text != "" || nextText2.text != "" || nextWeather.sprite != sprite)
                    throw new InvalidOperationException("TimetableViewAdapter weather-report clear/update behavior changed.");

                Color meterColor = new Color(1f, 0.5f, 0f);
                view.SetTemperature(meterColor, 0.4f, "20");
                if (temperature.text != "20" || Mathf.Abs(temperatureMeter.fillAmount - 0.4f) > 0.001f || temperatureMeter.color != meterColor)
                    throw new InvalidOperationException("TimetableViewAdapter temperature presentation did not update the original targets.");

                MethodInfo awake = typeof(Timetable).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
                if (awake == null)
                    throw new InvalidOperationException("Timetable Awake lifecycle entry point is missing.");
                awake.Invoke(controller, null);
                if (!ReferenceEquals(Timetable.Instance, controller))
                    throw new InvalidOperationException("Timetable Awake no longer preserves its singleton while the lazily resolved view is already cached.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                if (sprite != null)
                    UnityEngine.Object.DestroyImmediate(sprite);
                if (texture != null)
                    UnityEngine.Object.DestroyImmediate(texture);
                Timetable.Instance = previousInstance;
            }
        }

        private static Text CreateText(GameObject root, string name)
        {
            GameObject target = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            target.transform.SetParent(root.transform, false);
            return target.GetComponent<Text>();
        }

        private static Image CreateImage(GameObject root, string name)
        {
            GameObject target = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            target.transform.SetParent(root.transform, false);
            return target.GetComponent<Image>();
        }

        private static RectTransform CreateRectTransform(GameObject root, string name)
        {
            GameObject target = new GameObject(name, typeof(RectTransform));
            target.transform.SetParent(root.transform, false);
            return target.GetComponent<RectTransform>();
        }

        private static void SetReference(SerializedObject serialized, string propertyName, UnityEngine.Object value)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
                throw new InvalidOperationException("TimetableViewAdapter serialized property is missing: " + propertyName);
            property.objectReferenceValue = value;
        }

        private static void ValidateSavedSceneYaml()
        {
            string yaml = File.ReadAllText(ScenePath).Replace("\r\n", "\n").Replace('\r', '\n');
            string gameObject = FindYamlBlock(yaml, 1, TimetableGameObjectId);
            string controller = FindYamlBlock(yaml, 114, TimetableComponentId);
            string adapter = FindYamlBlock(yaml, 114, AdapterComponentId);
            string weatherPort = FindYamlBlock(yaml, 114, WeatherPresentationAdapterId);
            if (!gameObject.Contains("- component: {fileID: " + AdapterComponentId + "}") ||
                !gameObject.Contains("m_Name: Timetable") || !gameObject.Contains("m_IsActive: 1") ||
                !controller.Contains("guid: " + ControllerGuid) ||
                !controller.Contains("m_GameObject: {fileID: " + TimetableGameObjectId + "}") ||
                !controller.Contains("maxShakeAngle: 30") || !controller.Contains("shakeFrequency: 5") ||
                !adapter.Contains("guid: " + AdapterGuid) ||
                !adapter.Contains("m_GameObject: {fileID: " + TimetableGameObjectId + "}") ||
                !weatherPort.Contains("timetable: {fileID: " + TimetableComponentId + "}"))
                throw new InvalidOperationException("GameplayUI Timetable controller/adapter identity, wind settings or WeatherPresentationAdapter binding changed.");

            foreach (string field in ControllerViewFields)
            {
                if (Regex.IsMatch(controller, @"(?m)^  " + Regex.Escape(field) + @":"))
                    throw new InvalidOperationException("Timetable still serializes moved view field " + field + ".");
            }

            for (int i = 0; i < AdapterFields.Length; i++)
            {
                if (!Regex.IsMatch(adapter, @"(?m)^  " + Regex.Escape(AdapterFields[i]) + @": \{fileID: " + TargetIds[i] + @"\}$"))
                    throw new InvalidOperationException("TimetableViewAdapter lost original target " + AdapterFields[i] + " / " + TargetIds[i] + ".");
            }
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for Timetable view validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "Canvas");
            if (canvas == null || LocalFileId(canvas) != CanvasId)
                throw new InvalidOperationException("GameplayUI Canvas root identity changed.");

            Timetable[] controllers = canvas.GetComponentsInChildren<Timetable>(true);
            TimetableViewAdapter[] adapters = canvas.GetComponentsInChildren<TimetableViewAdapter>(true);
            if (controllers.Length != 1 || LocalFileId(controllers[0]) != TimetableComponentId ||
                LocalFileId(controllers[0].gameObject) != TimetableGameObjectId ||
                !controllers[0].gameObject.activeSelf || controllers[0].gameObject.activeInHierarchy ||
                adapters.Length != 1 || LocalFileId(adapters[0]) != AdapterComponentId ||
                LocalFileId(adapters[0].gameObject) != TimetableGameObjectId)
                throw new InvalidOperationException("Reopened GameplayUI must retain one hierarchy-inactive Timetable and one same-object view adapter.");

            SerializedObject adapterSerialized = new SerializedObject(adapters[0]);
            for (int i = 0; i < AdapterFields.Length; i++)
            {
                SerializedProperty property = adapterSerialized.FindProperty(AdapterFields[i]);
                if (property == null || property.objectReferenceValue == null || LocalFileId(property.objectReferenceValue) != TargetIds[i])
                    throw new InvalidOperationException("Reopened TimetableViewAdapter target changed: " + AdapterFields[i] + ".");
            }

            SerializedObject controllerSerialized = new SerializedObject(controllers[0]);
            foreach (string field in ControllerViewFields)
            {
                if (controllerSerialized.FindProperty(field) != null)
                    throw new InvalidOperationException("Reopened Timetable controller still owns view field " + field + ".");
            }
            if (controllerSerialized.FindProperty("maxShakeAngle") == null || controllerSerialized.FindProperty("shakeFrequency") == null)
                throw new InvalidOperationException("Timetable wind behavior settings were not retained on the controller.");

            WeatherPresentationAdapter weatherPort = canvas.GetComponent<WeatherPresentationAdapter>();
            if (weatherPort == null || LocalFileId(weatherPort) != WeatherPresentationAdapterId || !ReferenceEquals(weatherPort.BoundTimetable, controllers[0]))
                throw new InvalidOperationException("Existing Canvas WeatherPresentationAdapter no longer targets the original Timetable controller.");

            if (CapturePersistentEvents(canvas, controllers[0]) != 0 || CapturePersistentEvents(canvas, adapters[0]) != 0)
                throw new InvalidOperationException("Timetable view extraction unexpectedly changed persistent Button/Slider event ownership.");
        }

        private static int CapturePersistentEvents(GameObject canvas, UnityEngine.Object target)
        {
            int count = 0;
            foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
                count += CountTarget(button.onClick, target);
            foreach (Slider slider in canvas.GetComponentsInChildren<Slider>(true))
                count += CountTarget(slider.onValueChanged, target);
            return count;
        }

        private static int CountTarget(UnityEventBase unityEvent, UnityEngine.Object target)
        {
            int count = 0;
            for (int i = 0; i < unityEvent.GetPersistentEventCount(); i++)
            {
                if (ReferenceEquals(unityEvent.GetPersistentTarget(i), target))
                    count++;
            }
            return count;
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
