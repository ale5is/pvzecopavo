using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Replaces SkyManager's one-use PlantManager scene reference with a narrow
    /// scene-lifetime weather-effects capability supplied by PlantManager itself.
    /// </summary>
    public static class SkyManagerPlantWeatherEffectsPortMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayWorld.unity";
        private const string SkyManagerGuid = "9cc84f2eaa7700f6eabf17343878d242";
        private const string GlobalEffectStateServiceGuid = "08b56b4999cf41fab7d9a445cb7c8209";
        private const string PlantManagerBinding = "  plantManager: {fileID: 5452}\n";

        private sealed class TestProvider : IPlantWeatherEffects
        {
            public int Calls { get; private set; }
            public void AllCheckWeather() => Calls++;
        }

        [MenuItem("Tools/PvZ/Migrations/Extract SkyManager plant weather-effects port")]
        public static void RunBatch()
        {
            Scene loaded = SceneManager.GetSceneByPath(ScenePath);
            if (loaded.IsValid() && loaded.isLoaded)
                throw new InvalidOperationException("Close GameplayWorld before applying the SkyManager plant-weather port migration.");

            RemoveSkyManagerPlantBindingFromSceneYaml();
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                ValidateCurrentProject(scene);
                Debug.Log("[SkyManagerPlantWeatherEffectsPortMigration] PASS: SkyManager uses the PlantManager weather-effects capability; GlobalEffectStateService retains its explicit state dependencies.");
            }
            finally
            {
                if (scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        public static void ValidateCurrentProject()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                ValidateCurrentProject(scene);
            }
            finally
            {
                if (opened && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void ValidateCurrentProject(Scene scene)
        {
            GameObject managers = scene.GetRootGameObjects()
                .SingleOrDefault(root => root != null && root.name == "Managers");
            PlantManager plants = managers != null ? managers.GetComponentInChildren<PlantManager>(true) : null;
            SkyManager sky = managers != null ? managers.GetComponentInChildren<SkyManager>(true) : null;
            if (plants == null || sky == null || !typeof(IPlantWeatherEffects).IsAssignableFrom(typeof(PlantManager)))
                throw new InvalidOperationException("GameplayWorld Managers must retain one PlantManager provider and one SkyManager consumer.");

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo providerProperty = typeof(SkyManager).GetProperty("PlantWeatherEffects", flags);
            if (providerProperty == null || providerProperty.PropertyType != typeof(IPlantWeatherEffects) ||
                typeof(SkyManager).GetField("plantManager", flags) != null ||
                typeof(PlantManager).GetMethod("OnEnable", flags) == null ||
                typeof(PlantManager).GetMethod("OnDisable", flags) == null)
                throw new InvalidOperationException("SkyManager/PlantManager weather-effects port is incomplete or still serialized.");

            string yaml = File.ReadAllText(ScenePath);
            string skyBlock = FindYamlBlock(yaml, 114, 5456);
            string stateBlock = FindComponentByGuid(yaml, GlobalEffectStateServiceGuid);
            if (!skyBlock.Contains("guid: " + SkyManagerGuid + ", type: 3}") ||
                !skyBlock.Contains("m_GameObject: {fileID: 6000000005}") ||
                skyBlock.Contains(PlantManagerBinding) ||
                !stateBlock.Contains("plantManager: {fileID: 5452}") ||
                !stateBlock.Contains("zombieManager: {fileID: 5453}"))
                throw new InvalidOperationException("Scene serialization must remove only SkyManager's PlantManager field and preserve GlobalEffectStateService's two explicit dependencies.");

            ValidateRegistryLifecycle();
        }

        private static void ValidateRegistryLifecycle()
        {
            IPlantWeatherEffects previous = PlantWeatherEffectsRegistry.Current;
            TestProvider first = new TestProvider();
            TestProvider second = new TestProvider();
            try
            {
                PlantWeatherEffectsRegistry.Unregister(previous);
                if (!PlantWeatherEffectsRegistry.Register(first) ||
                    PlantWeatherEffectsRegistry.Register(second) ||
                    !ReferenceEquals(PlantWeatherEffectsRegistry.Current, first))
                    throw new InvalidOperationException("Plant weather-effects registry did not enforce one active provider.");

                PlantWeatherEffectsRegistry.Unregister(second);
                if (!ReferenceEquals(PlantWeatherEffectsRegistry.Current, first))
                    throw new InvalidOperationException("Unregistering a non-owner cleared the active plant weather-effects provider.");

                PlantWeatherEffectsRegistry.Current.AllCheckWeather();
                if (first.Calls != 1 || second.Calls != 0)
                    throw new InvalidOperationException("Plant weather-effects capability did not forward exactly once to the active provider.");

                PlantWeatherEffectsRegistry.Unregister(first);
                if (PlantWeatherEffectsRegistry.Current != null || !PlantWeatherEffectsRegistry.Register(second))
                    throw new InvalidOperationException("Plant weather-effects provider could not be replaced after owner teardown.");

                MethodInfo reset = typeof(PlantWeatherEffectsRegistry).GetMethod(
                    "ResetForSubsystemRegistration", BindingFlags.Static | BindingFlags.NonPublic);
                if (reset == null)
                    throw new InvalidOperationException("Plant weather-effects registry has no subsystem reset.");
                reset.Invoke(null, null);
                if (PlantWeatherEffectsRegistry.Current != null)
                    throw new InvalidOperationException("Plant weather-effects registry retained a provider across subsystem registration.");
            }
            finally
            {
                PlantWeatherEffectsRegistry.Unregister(PlantWeatherEffectsRegistry.Current);
                if (previous is UnityEngine.Object previousObject && previousObject == null)
                    previous = null;
                if (previous != null)
                    PlantWeatherEffectsRegistry.Register(previous);
            }
        }

        private static void RemoveSkyManagerPlantBindingFromSceneYaml()
        {
            string yaml = File.ReadAllText(ScenePath);
            string block = FindYamlBlock(yaml, 114, 5456);
            if (!block.Contains("guid: " + SkyManagerGuid + ", type: 3}") ||
                !block.Contains("m_GameObject: {fileID: 6000000005}"))
                throw new InvalidOperationException("SkyManager component fileID 5456 no longer belongs to Managers/SkyManager.");
            if (!block.Contains(PlantManagerBinding))
                return;
            if (block.Split(new[] { PlantManagerBinding }, StringSplitOptions.None).Length != 2)
                throw new InvalidOperationException("SkyManager must contain exactly one PlantManager serialized binding before extraction.");

            string updatedBlock = block.Replace(PlantManagerBinding, string.Empty);
            string updated = yaml.Replace(block, updatedBlock);
            if (updated == yaml || FindYamlBlock(updated, 114, 5456).Contains(PlantManagerBinding))
                throw new InvalidOperationException("Could not remove the exact SkyManager PlantManager field from GameplayWorld.");

            string temporaryPath = ScenePath + ".plant-weather-port.tmp";
            File.WriteAllText(temporaryPath, updated, new UTF8Encoding(false));
            if (File.ReadAllText(temporaryPath) != updated)
                throw new IOException("Could not verify the temporary GameplayWorld scene after removing the SkyManager binding.");
            File.Replace(temporaryPath, ScenePath, null);
        }

        private static string FindComponentByGuid(string yaml, string guid)
        {
            int position = 0;
            string match = null;
            while ((position = yaml.IndexOf("--- !u!114 &", position, StringComparison.Ordinal)) >= 0)
            {
                int end = yaml.IndexOf("\n--- !u!", position + 1, StringComparison.Ordinal);
                if (end < 0)
                    end = yaml.Length;
                string block = yaml.Substring(position, end - position);
                if (block.Contains("guid: " + guid + ", type: 3}"))
                {
                    if (match != null)
                        throw new InvalidOperationException("Scene contains multiple components with script GUID " + guid + ".");
                    match = block;
                }
                position = end;
            }
            if (match == null)
                throw new InvalidOperationException("Could not find scene component with script GUID " + guid + ".");
            return match;
        }

        private static string FindYamlBlock(string yaml, int classId, long fileId)
        {
            string header = "--- !u!" + classId + " &" + fileId + "\n";
            int start = yaml.IndexOf(header, StringComparison.Ordinal);
            if (start < 0)
                throw new InvalidOperationException("Could not find YAML block " + header.Trim() + ".");
            int end = yaml.IndexOf("\n--- !u!", start + header.Length, StringComparison.Ordinal);
            if (end < 0)
                end = yaml.Length;
            return yaml.Substring(start, end - start);
        }
    }
}
