using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Gives each gameplay manager its own Inspector target while keeping the
    /// original component fileIDs and one shared runtime-object parent. The shared
    /// parent preserves the old Managers transform semantics used by level reset.
    /// </summary>
    public static class GameplayManagersInspectorMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayWorld.unity";
        private const long ManagersGameObjectId = 597;
        private const long ManagersTransformId = 1765;
        private const long RuntimeObjectsTransformId = 6000000016;

        private static readonly ManagerEntry[] Managers =
        {
            new ManagerEntry("PlantManager", 5452, 6000000001, 6000000011, "49f706a792faf1eea317c826c0929892", true),
            new ManagerEntry("ZombieManager", 5453, 6000000002, 6000000012, "7bd79d9776f4e37e60ff5047a0eb7c3f", true),
            new ManagerEntry("LV", 5455, 6000000003, 6000000013, "0ac91b72ccb8c7085a316dad2cdaca2b", false),
            new ManagerEntry("LVManager", 5454, 6000000004, 6000000014, "e026ec8a4b96d7c9bb2d5aeab03f99dd", true),
            new ManagerEntry("SkyManager", 5456, 6000000005, 6000000015, "9cc84f2eaa7700f6eabf17343878d242", true),
        };

        private sealed class ManagerEntry
        {
            public readonly string Name;
            public readonly long ComponentId;
            public readonly long GameObjectId;
            public readonly long TransformId;
            public readonly string ScriptGuid;
            public readonly bool UsesRuntimeObjects;

            public ManagerEntry(string name, long componentId, long gameObjectId, long transformId, string scriptGuid, bool usesRuntimeObjects)
            {
                Name = name;
                ComponentId = componentId;
                GameObjectId = gameObjectId;
                TransformId = transformId;
                ScriptGuid = scriptGuid;
                UsesRuntimeObjects = usesRuntimeObjects;
            }
        }

        [MenuItem("Tools/PvZ/Migrations/Separate Gameplay Managers For Inspector")]
        public static void RunFromMenu()
        {
            Run();
        }

        public static void RunBatch()
        {
            try
            {
                Run();
                Debug.Log("[PvZ Audit] GameplayManagersInspectorMigration.RunBatch: PASS");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        private static void Run()
        {
            if (Application.isPlaying)
                throw new InvalidOperationException("Stop Play Mode before restructuring GameplayWorld manager ownership.");

            Scene loaded = SceneManager.GetSceneByPath(ScenePath);
            if (loaded.IsValid() && loaded.isLoaded)
            {
                if (loaded.isDirty)
                    throw new InvalidOperationException("Save or revert GameplayWorld before applying the manager Inspector hierarchy migration.");
                if (SceneManager.sceneCount == 1)
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                else
                    EditorSceneManager.CloseScene(loaded, true);
            }

            string original = File.ReadAllText(ScenePath);
            string updated = BuildMigratedSceneYaml(original);
            if (!string.Equals(original, updated, StringComparison.Ordinal))
            {
                string temporaryPath = ScenePath + ".gameplay-managers-inspector.tmp";
                File.WriteAllText(temporaryPath, updated, new UTF8Encoding(false));
                if (!string.Equals(File.ReadAllText(temporaryPath), updated, StringComparison.Ordinal))
                    throw new IOException("Could not verify the temporary GameplayWorld manager hierarchy.");
                File.Replace(temporaryPath, ScenePath, null);
                AssetDatabase.Refresh();
            }

            ValidateCurrentProject();
            Debug.Log("[PvZ Audit] GameplayManagersInspectorMigration: hierarchy is ready for Inspector editing.");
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
                Debug.Log("[PvZ Audit] GameplayManagersInspectorMigration.ValidateCurrentProject: PASS; five manager components have separate Inspector targets and share RuntimeObjects.");
            }
            finally
            {
                if (opened && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void ValidateCurrentProject(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayWorld must be loaded for manager Inspector validation.");

            GameObject managersRoot = FindRoot(scene, "Managers");
            if (!managersRoot.activeSelf || managersRoot.GetComponents<Component>().Length != 1 ||
                managersRoot.transform.childCount != Managers.Length + 1 ||
                managersRoot.transform.localPosition != Vector3.zero ||
                managersRoot.transform.localRotation != Quaternion.identity ||
                managersRoot.transform.localScale != Vector3.one)
                throw new InvalidOperationException("Managers must be an identity-transform organizational root with only its Transform and six named children.");

            Transform runtimeObjects = managersRoot.transform.Find("RuntimeObjects");
            if (runtimeObjects == null || runtimeObjects.parent != managersRoot.transform ||
                runtimeObjects.childCount != 0 || runtimeObjects.GetComponents<Component>().Length != 1 ||
                runtimeObjects.localPosition != Vector3.zero || runtimeObjects.localRotation != Quaternion.identity ||
                runtimeObjects.localScale != Vector3.one)
                throw new InvalidOperationException("Managers/RuntimeObjects must be the empty identity-transform parent for transient level objects.");

            foreach (ManagerEntry entry in Managers)
            {
                Transform owner = managersRoot.transform.Find(entry.Name);
                if (owner == null || owner.parent != managersRoot.transform || !owner.gameObject.activeSelf ||
                    owner.childCount != 0 || owner.GetComponents<Component>().Length != 2 ||
                    owner.localPosition != Vector3.zero || owner.localRotation != Quaternion.identity || owner.localScale != Vector3.one)
                    throw new InvalidOperationException("Managers/" + entry.Name + " must be a separate active identity-transform Inspector target.");

                Component component = owner.GetComponent(entry.Name == "LV" ? typeof(LV) : TypeByName(entry.Name));
                if (component == null || !component || !component.GetType().Name.Equals(entry.Name, StringComparison.Ordinal))
                    throw new InvalidOperationException("Managers/" + entry.Name + " is missing its original manager component.");
                if (GetLocalFileId(component) != entry.ComponentId)
                    throw new InvalidOperationException(entry.Name + " component fileID changed during the Inspector hierarchy migration.");

                if (entry.UsesRuntimeObjects)
                {
                    SerializedProperty property = new SerializedObject(component).FindProperty("runtimeObjectsRoot");
                    if (property == null || property.objectReferenceValue != runtimeObjects)
                        throw new InvalidOperationException(entry.Name + ".runtimeObjectsRoot must reference Managers/RuntimeObjects.");
                }
            }

            GlobalEffectStateService effects = FindRoot(scene, "GlobalEffectStateService").GetComponent<GlobalEffectStateService>();
            PlantManager plants = managersRoot.transform.Find("PlantManager").GetComponent<PlantManager>();
            ZombieManager zombies = managersRoot.transform.Find("ZombieManager").GetComponent<ZombieManager>();
            if (effects == null)
                throw new InvalidOperationException("GameplayWorld is missing its GlobalEffectStateService owner.");
            SerializedObject effectsSerialized = new SerializedObject(effects);
            if (effects == null || effectsSerialized.FindProperty("plantManager")?.objectReferenceValue != plants ||
                effectsSerialized.FindProperty("zombieManager")?.objectReferenceValue != zombies)
                throw new InvalidOperationException("GlobalEffectStateService must retain its original PlantManager/ZombieManager component references.");

            RequireOccurrences("Assets/Scripts/00_Core/PlantManager.cs", "SetParent(RuntimeObjectsRoot)", 0);
            RequireOccurrences("Assets/Scripts/00_Core/PlantFactory.cs", "SetParent(runtimeObjectsRoot)", 1);
            RequireOccurrencesAcrossFiles(new[]
            {
                "Assets/Scripts/00_Core/ZombieManager.cs",
                "Assets/Scripts/00_Core/ZombieManager.Spawning.cs"
            }, "SetParent(RuntimeObjectsRoot)", 9);
            RequireOccurrences("Assets/Scripts/00_Core/ZombieFactory.cs", "SetParent(runtimeObjectsRoot)", 1);
            RequireOccurrences("Assets/Scripts/01_Gameplay/World/SkyManager.Suns.cs", "SetParent(RuntimeObjectsRoot)", 3);
            foreach (string path in new[]
            {
                "Assets/Scripts/00_Core/PlantManager.cs",
                "Assets/Scripts/00_Core/PlantFactory.cs",
                "Assets/Scripts/00_Core/ZombieManager.cs",
                "Assets/Scripts/00_Core/ZombieManager.Spawning.cs",
                "Assets/Scripts/00_Core/ZombieFactory.cs",
                "Assets/Scripts/01_Gameplay/World/SkyManager.cs",
                "Assets/Scripts/01_Gameplay/World/SkyManager.Suns.cs"
            })
            {
                if (File.ReadAllText(path).Contains("SetParent(base.transform)") || File.ReadAllText(path).Contains("SetParent(transform)"))
                    throw new InvalidOperationException(path + " still parents spawned objects to a manager component transform.");
            }
            RequireOccurrences("Assets/Scripts/01_Gameplay/World/LVManager.Lifecycle.cs", "runtimeRoot.childCount", 1);
            RequireOccurrences("Assets/Scripts/01_Gameplay/World/LVManager.Lifecycle.cs", "ClearRuntimeObjects();", 1);
            RequireOccurrences("Assets/Scripts/01_Gameplay/CombatEffects/Melt.cs", "PoolManager.AttachToRuntimeRoot(base.gameObject)", 1);
            RequireOccurrences("Assets/Scripts/01_Gameplay/World/PoolManager.cs", "public GameObject GetRuntimeObj(GameObject prefab)", 1);
            RequireOccurrences("Assets/Scripts/01_Gameplay/World/PoolRegistry.cs", "PoolSceneParenting.ParentToScene(instanceObject, activeParent)", 1);
            RequireOccurrences("Assets/Scripts/01_Gameplay/World/PoolManager.cs", "ParentToScene(runtimeObject, LVManager.Instance.RuntimeObjectsRoot)", 1);
            RequireOccurrences("Assets/Scripts/01_Gameplay/World/PoolManager.cs", "ParentToScene(runtimeObject, map.transform)", 1);
            RequireOccurrences("Assets/Scripts/01_Gameplay/World/PoolSceneParenting.cs", "SceneManager.MoveGameObjectToScene(instanceObject, destinationScene)", 1);
            RequireOccurrences("Assets/Scripts/01_Gameplay/World/PoolSceneParenting.cs", "instanceObject.transform.SetParent(activeParent, true)", 1);
            RequireOccurrences("Assets/Scripts/01_Gameplay/Zombies/ZombieBase.cs", "PoolManager.Instance.GetRuntimeObj(prefab)", 1);
            foreach (string path in new[]
            {
                "Assets/Scripts/01_Gameplay/CombatEffects/Splash.cs",
                "Assets/Scripts/05_UI/UIPlantCard.cs",
                "Assets/Scripts/03_Multiplayer/BattlePlayerList.cs",
                "Assets/Scripts/03_Multiplayer/local/GuestPlayer.cs"
            })
            {
                string source = File.ReadAllText(path);
                if (source.Contains("PlantManager.Instance.transform"))
                    throw new InvalidOperationException(path + " still parents runtime content to the PlantManager component transform instead of RuntimeObjectsRoot.");
            }
        }

        private static string BuildMigratedSceneYaml(string yaml)
        {
            if (IsAlreadyMigrated(yaml))
                return yaml;

            string managersBlock = GetDocument(yaml, "--- !u!1 &" + ManagersGameObjectId + "\n");
            string managersTransformBlock = GetDocument(yaml, "--- !u!4 &" + ManagersTransformId + "\n");
            if (!managersBlock.Contains("  m_Name: Managers\n") ||
                !managersTransformBlock.Contains("  m_GameObject: {fileID: " + ManagersGameObjectId + "}\n") ||
                !managersTransformBlock.Contains("  m_Father: {fileID: 0}\n"))
                throw new InvalidOperationException("The expected Managers GameObject/Transform identities have changed; refusing to rewrite the scene.");

            foreach (ManagerEntry entry in Managers)
            {
                if (!yaml.Contains("  - component: {fileID: " + entry.ComponentId + "}\n"))
                    throw new InvalidOperationException("Managers is missing expected component fileID " + entry.ComponentId + ".");
                if (yaml.Contains("&" + entry.GameObjectId) || yaml.Contains("&" + entry.TransformId))
                    throw new InvalidOperationException("A planned manager Inspector fileID is already in use: " + entry.Name + ".");
            }
            if (yaml.Contains("&6000000006") || yaml.Contains("&" + RuntimeObjectsTransformId))
                throw new InvalidOperationException("The planned RuntimeObjects fileID is already in use.");

            foreach (ManagerEntry entry in Managers)
            {
                managersBlock = managersBlock.Replace("  - component: {fileID: " + entry.ComponentId + "}\n", string.Empty);
                string componentHeader = "--- !u!114 &" + entry.ComponentId + "\n";
                string componentBlock = GetDocument(yaml, componentHeader);
                if (!componentBlock.Contains("  m_GameObject: {fileID: " + ManagersGameObjectId + "}\n") ||
                    !componentBlock.Contains("guid: " + entry.ScriptGuid + ", type: 3}") ||
                    componentBlock.Contains("runtimeObjectsRoot:"))
                    throw new InvalidOperationException(entry.Name + " no longer matches its expected serialized owner/script contract.");

                componentBlock = componentBlock.Replace(
                    "  m_GameObject: {fileID: " + ManagersGameObjectId + "}\n",
                    "  m_GameObject: {fileID: " + entry.GameObjectId + "}\n");
                if (entry.UsesRuntimeObjects)
                    componentBlock = componentBlock.TrimEnd('\r', '\n') + "\n  runtimeObjectsRoot: {fileID: " + RuntimeObjectsTransformId + "}\n";
                yaml = ReplaceDocument(yaml, componentHeader, componentBlock);
            }

            yaml = ReplaceDocument(yaml, "--- !u!1 &" + ManagersGameObjectId + "\n", managersBlock);
            string childList = "  m_Children:\n" + string.Concat(
                Managers.Select(entry => "  - {fileID: " + entry.TransformId + "}\n")) +
                "  - {fileID: " + RuntimeObjectsTransformId + "}\n";
            if (!managersTransformBlock.Contains("  m_Children: []\n"))
                throw new InvalidOperationException("Managers already has Transform children; refusing to reorder existing runtime objects.");
            managersTransformBlock = managersTransformBlock.Replace("  m_Children: []\n", childList);
            yaml = ReplaceDocument(yaml, "--- !u!4 &" + ManagersTransformId + "\n", managersTransformBlock);

            StringBuilder additions = new StringBuilder();
            foreach (ManagerEntry entry in Managers)
                AppendChildDocuments(additions, entry.Name, entry.GameObjectId, entry.TransformId, entry.ComponentId);
            AppendChildDocuments(additions, "RuntimeObjects", 6000000006, RuntimeObjectsTransformId, null);

            const string sceneRootsHeader = "--- !u!1660057539 &9223372036854775807\n";
            int sceneRootsIndex = yaml.IndexOf(sceneRootsHeader, StringComparison.Ordinal);
            if (sceneRootsIndex < 0)
                throw new InvalidOperationException("Could not locate the GameplayWorld SceneRoots document.");
            yaml = yaml.Insert(sceneRootsIndex, additions.ToString());
            return yaml.Replace("\r\n", "\n");
        }

        private static void AppendChildDocuments(StringBuilder builder, string name, long gameObjectId, long transformId, long? componentId)
        {
            builder.AppendLine("--- !u!1 &" + gameObjectId);
            builder.AppendLine("GameObject:");
            builder.AppendLine("  m_ObjectHideFlags: 0");
            builder.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}");
            builder.AppendLine("  m_PrefabInstance: {fileID: 0}");
            builder.AppendLine("  m_PrefabAsset: {fileID: 0}");
            builder.AppendLine("  serializedVersion: 6");
            builder.AppendLine("  m_Component:");
            builder.AppendLine("  - component: {fileID: " + transformId + "}");
            if (componentId.HasValue)
                builder.AppendLine("  - component: {fileID: " + componentId.Value + "}");
            builder.AppendLine("  m_Layer: 0");
            builder.AppendLine("  m_Name: " + name);
            builder.AppendLine("  m_TagString: Untagged");
            builder.AppendLine("  m_Icon: {fileID: 0}");
            builder.AppendLine("  m_NavMeshLayer: 0");
            builder.AppendLine("  m_StaticEditorFlags: 0");
            builder.AppendLine("  m_IsActive: 1");
            builder.AppendLine("--- !u!4 &" + transformId);
            builder.AppendLine("Transform:");
            builder.AppendLine("  m_ObjectHideFlags: 0");
            builder.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}");
            builder.AppendLine("  m_PrefabInstance: {fileID: 0}");
            builder.AppendLine("  m_PrefabAsset: {fileID: 0}");
            builder.AppendLine("  m_GameObject: {fileID: " + gameObjectId + "}");
            builder.AppendLine("  serializedVersion: 2");
            builder.AppendLine("  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}");
            builder.AppendLine("  m_LocalPosition: {x: 0, y: 0, z: 0}");
            builder.AppendLine("  m_LocalScale: {x: 1, y: 1, z: 1}");
            builder.AppendLine("  m_ConstrainProportionsScale: 0");
            builder.AppendLine("  m_Children: []");
            builder.AppendLine("  m_Father: {fileID: " + ManagersTransformId + "}");
            builder.AppendLine("  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}");
        }

        private static bool IsAlreadyMigrated(string yaml)
        {
            string managers = GetDocument(yaml, "--- !u!1 &" + ManagersGameObjectId + "\n");
            return managers.Contains("  m_Component:\n  - component: {fileID: " + ManagersTransformId + "}\n") &&
                Managers.All(entry => yaml.Contains("m_Name: " + entry.Name + "\n") &&
                    yaml.Contains("m_GameObject: {fileID: " + entry.GameObjectId + "}\n")) &&
                yaml.Contains("m_Name: RuntimeObjects\n") && yaml.Contains("runtimeObjectsRoot: {fileID: " + RuntimeObjectsTransformId + "}");
        }

        private static string GetDocument(string yaml, string header)
        {
            int start = yaml.IndexOf(header, StringComparison.Ordinal);
            if (start < 0)
                throw new InvalidOperationException("Could not find expected Unity YAML document: " + header.Trim());
            int end = yaml.IndexOf("\n--- !u!", start + header.Length, StringComparison.Ordinal);
            if (end < 0)
                end = yaml.Length;
            else
                end++;
            return yaml.Substring(start, end - start);
        }

        private static string ReplaceDocument(string yaml, string header, string replacement)
        {
            string current = GetDocument(yaml, header);
            int start = yaml.IndexOf(header, StringComparison.Ordinal);
            return yaml.Substring(0, start) + replacement + yaml.Substring(start + current.Length);
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            GameObject root = scene.GetRootGameObjects().SingleOrDefault(item => item != null && item.name == name);
            if (root == null)
                throw new InvalidOperationException("Could not find root " + name + " in " + scene.path + ".");
            return root;
        }

        private static Type TypeByName(string name)
        {
            return name switch
            {
                "PlantManager" => typeof(PlantManager),
                "ZombieManager" => typeof(ZombieManager),
                "LVManager" => typeof(LVManager),
                "SkyManager" => typeof(SkyManager),
                _ => throw new ArgumentOutOfRangeException(nameof(name), name, "Unknown gameplay manager.")
            };
        }

        private static long GetLocalFileId(UnityEngine.Object target)
        {
            string globalId = GlobalObjectId.GetGlobalObjectIdSlow(target).ToString();
            Match match = Regex.Match(globalId, @"-(\d+)-0$");
            return match.Success && long.TryParse(match.Groups[1].Value, out long parsed) ? parsed : -1;
        }

        private static void RequireOccurrences(string path, string expected, int count)
        {
            int actual = Regex.Matches(File.ReadAllText(path), Regex.Escape(expected)).Count;
            if (actual != count)
                throw new InvalidOperationException(path + " must contain exactly " + count + " occurrences of " + expected + "; found " + actual + ".");
        }

        private static void RequireOccurrencesAcrossFiles(string[] paths, string expected, int count)
        {
            int actual = 0;
            for (int i = 0; i < paths.Length; i++)
                actual += Regex.Matches(File.ReadAllText(paths[i]), Regex.Escape(expected)).Count;
            if (actual != count)
                throw new InvalidOperationException(string.Join(", ", paths) + " must contain exactly " + count + " total occurrences of " + expected + "; found " + actual + ".");
        }
    }
}
