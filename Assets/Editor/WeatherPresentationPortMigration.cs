using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    public static class WeatherPresentationPortMigration
    {
        private const string GameplayScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string GameplayWorldScenePath = "Assets/Scenes/GameplayWorld.unity";
        private const string CoreServicesScenePath = "Assets/Scenes/CoreServices.unity";

        [MenuItem("Tools/PvZ/Validation/Weather Presentation Port")]
        public static void Run()
        {
            ValidateCurrentProject();
            Debug.Log("[PvZ Audit] WeatherPresentationPortMigration: PASS");
        }

        public static void ValidateCurrentProject()
        {
            Scene gameplay = GetLoadedScene(GameplayScenePath);
            Scene gameplayWorld = GetLoadedScene(GameplayWorldScenePath);
            Scene coreServices = GetLoadedScene(CoreServicesScenePath);
            GameObject managersRoot = FindRoot(gameplayWorld, "Managers");
            GameObject canvasRoot = FindRoot(gameplay, "Canvas");
            GameObject audioRoot = FindRoot(coreServices, "AudioManager");

            SkyManager skyManager = managersRoot.GetComponentInChildren<SkyManager>(true);
            WeatherPresentationAdapter adapter = canvasRoot.GetComponent<WeatherPresentationAdapter>();
            Timetable[] timetables = canvasRoot.GetComponentsInChildren<Timetable>(true);
            AudioManager audioManager = audioRoot.GetComponent<AudioManager>();
            if (skyManager == null || adapter == null || timetables.Length != 1 || audioManager == null)
                throw new InvalidOperationException("Weather state, presentation, timetable or CoreServices audio owner is missing.");

            Timetable timetable = timetables[0];
            SerializedObject adapterSerialized = new SerializedObject(adapter);
            SerializedProperty adapterTimetable = adapterSerialized.FindProperty("timetable");
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo presentation = typeof(SkyManager).GetProperty("WeatherPresentation", flags);
            PropertyInfo weatherAudio = typeof(SkyManager).GetProperty("WeatherAudio", flags);
            if (adapterTimetable == null || adapterTimetable.objectReferenceValue != timetable ||
                adapter.BoundTimetable != timetable || presentation == null ||
                presentation.PropertyType != typeof(IWeatherPresentation) ||
                typeof(SkyManager).GetField("weatherPresentationComponent", flags) != null)
                throw new InvalidOperationException("SkyManager must resolve its registered presentation capability; the Canvas adapter must retain its Timetable binding.");

            if (typeof(SkyManager).GetField("timetable", flags) != null ||
                typeof(SkyManager).GetField("audioManager", flags) != null ||
                typeof(SkyManager).GetField("weatherAudioCommandsComponent", flags) != null ||
                typeof(Timetable).GetField("skyManager", flags) != null ||
                typeof(Timetable).GetField("lv", flags) != null ||
                typeof(Timetable).GetField("normalSprite", flags) != null)
                throw new InvalidOperationException("Legacy concrete SkyManager/Timetable or cross-scene manager fields remain.");

            if (!(skyManager is IWeatherStateProvider) || !(adapter is IWeatherPresentation) ||
                !(audioManager is ISkyWeatherAudioCommands) || weatherAudio == null ||
                weatherAudio.PropertyType != typeof(ISkyWeatherAudioCommands))
                throw new InvalidOperationException("Weather state, presentation and CoreServices audio command contracts are not implemented.");

            if (!audioRoot.activeSelf || !audioManager.enabled || GetComponentsInScene<AudioManager>(coreServices).Length != 1)
                throw new InvalidOperationException("CoreServices must contain exactly one active AudioManager provider.");

            ValidateRegistryLifecycle();
        }

        private static void ValidateRegistryLifecycle()
        {
            IWeatherPresentation previous = WeatherPresentationRegistry.Current;
            if (previous != null)
                WeatherPresentationRegistry.Unregister(previous);
            FakeWeatherPresentation first = new FakeWeatherPresentation();
            FakeWeatherPresentation second = new FakeWeatherPresentation();
            try
            {
                if (!WeatherPresentationRegistry.Register(first) || WeatherPresentationRegistry.Register(second))
                    throw new InvalidOperationException("WeatherPresentationRegistry must reject a second simultaneous provider.");
                WeatherPresentationRegistry.Unregister(second);
                if (!ReferenceEquals(WeatherPresentationRegistry.Current, first))
                    throw new InvalidOperationException("Unregistering a non-current weather provider must not clear the active provider.");
                WeatherPresentationRegistry.Unregister(first);
                if (WeatherPresentationRegistry.Current != null)
                    throw new InvalidOperationException("WeatherPresentationRegistry did not clear its active provider.");
            }
            finally
            {
                if (previous != null)
                    WeatherPresentationRegistry.Register(previous);
            }
        }

        private static Scene GetLoadedScene(string path)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException("Required scene is not loaded: " + path);
            return scene;
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            return scene.GetRootGameObjects().FirstOrDefault(root => root.name == name)
                ?? throw new InvalidOperationException("Could not find root " + name + " in " + scene.path + ".");
        }

        private static T[] GetComponentsInScene<T>(Scene scene) where T : Component
        {
            return Resources.FindObjectsOfTypeAll<T>()
                .Where(component => component != null && component.gameObject.scene == scene)
                .ToArray();
        }

        private sealed class FakeWeatherPresentation : IWeatherPresentation
        {
            public void UpdateTime(int time) { }
            public void UpdateWeather() { }
            public void UpdateWeatherReport() { }
        }
    }
}
