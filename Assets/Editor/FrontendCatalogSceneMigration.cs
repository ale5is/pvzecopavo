using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Moves the isolated catalog/presentation roots into an additive frontend
/// scene. The migration is deliberately explicit and records GlobalObjectId
/// remaps plus every non-null serialized object-reference path (Unity's
/// intrinsic m_GameObject owner field is checked separately via owner IDs).
/// </summary>
public static class FrontendCatalogSceneMigration
{
    private const string SourceScenePath = "Assets/Scenes/level0.unity";
    private const string TargetScenePath = "Assets/Scenes/FrontendCatalog.unity";
    private const string MappingReportPath = "AuditReports/UnityEditor/FrontendCatalog-migration-map.csv";
    private static readonly string[] RootNames =
    {
        "AcvmentScence",
        "AlmanacScence",
        "AwardScene",
        "StoreScence",
        "MoregameScene",
        "Mailbox_table",
        "StartScenes",
        "CustomScence"
    };
    private static int transientNonPersistentMeshFiltersBefore;
    private static int transientNonPersistentMeshFiltersAfter;

    private sealed class ObjectSnapshot
    {
        public string OldGlobalId;
        public string RootName;
        public string HierarchyPath;
        public string ObjectType;
        public int ComponentOrder;
        public string ScriptGuid;
        public string OwnerGameObjectGlobalId;
        public string AssetGuid;
        public long LocalFileId;
    }

    private sealed class ReferenceSnapshot
    {
        public string SourceKey;
        public string PropertyPath;
        public string TargetAssetGuid;
        public long TargetLocalFileId;
        public Component SourceComponent;
        public UnityEngine.Object TargetObject;
    }

    [MenuItem("Tools/PvZ/Migrate Frontend Catalog Roots")]
    public static void MigrateFromMenu()
    {
        RunBatch();
    }

    public static void RunBatch()
    {
        try
        {
            Migrate();
            Debug.Log("[FrontendCatalogSceneMigration] Migration completed. See " + MappingReportPath);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            throw;
        }
    }

    private static void Migrate()
    {
        transientNonPersistentMeshFiltersBefore = 0;
        transientNonPersistentMeshFiltersAfter = 0;
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Cannot migrate scenes while entering or running Play Mode.");

        EnsureNoDirtyOpenScenes();
        if (!File.Exists(SourceScenePath))
            throw new FileNotFoundException("Source scene is missing.", SourceScenePath);

        Scene sourceScene = EditorSceneManager.OpenScene(SourceScenePath, OpenSceneMode.Single);
        Scene targetScene = File.Exists(TargetScenePath)
            ? EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Additive)
            : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

        if (!targetScene.IsValid() || !sourceScene.IsValid())
            throw new InvalidOperationException("Could not open the source/target scenes.");

        List<GameObject> rootsToMove = new List<GameObject>();
        foreach (string rootName in RootNames)
        {
            GameObject sourceRoot = FindRoot(sourceScene, rootName);
            GameObject targetRoot = FindRoot(targetScene, rootName);
            if (sourceRoot != null && targetRoot != null)
                throw new InvalidOperationException("Root exists in both scenes; refusing to create a duplicate: " + rootName);
            if (sourceRoot != null)
                rootsToMove.Add(sourceRoot);
            else if (targetRoot == null)
                throw new InvalidOperationException("Expected root is missing from both scenes: " + rootName);
        }

        if (rootsToMove.Count > 0)
            EnsureNoExternalSerializedReferences();

        List<ObjectSnapshot> objectSnapshots = new List<ObjectSnapshot>();
        List<ReferenceSnapshot> referenceSnapshots = new List<ReferenceSnapshot>();
        foreach (string rootName in RootNames)
        {
            GameObject root = FindRoot(sourceScene, rootName) ?? FindRoot(targetScene, rootName);
            if (root == null)
                throw new InvalidOperationException("Could not resolve root for snapshot: " + rootName);
            CaptureRoot(root, objectSnapshots, referenceSnapshots);
        }

        if (rootsToMove.Count > 0)
        {
            foreach (GameObject root in rootsToMove)
                SceneManager.MoveGameObjectToScene(root, targetScene);
        }

        VerifyInMemoryReferences(referenceSnapshots);
        if (!EditorSceneManager.SaveScene(sourceScene))
            throw new IOException("Could not save the source scene after moving catalog roots.");
        if (!EditorSceneManager.SaveScene(targetScene, TargetScenePath))
            throw new IOException("Could not save the FrontendCatalog scene.");

        AddSceneToBuildSettings(TargetScenePath);
        EditorSceneManager.SetActiveScene(sourceScene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // Reopen the saved scene from disk to verify serialized persistence,
        // not merely the in-memory hierarchy after MoveGameObjectToScene.
        if (!EditorSceneManager.CloseScene(targetScene, true))
            throw new IOException("Could not close the migrated scene for reload verification.");
        targetScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Additive);
        if (!targetScene.IsValid() || !targetScene.isLoaded)
            throw new InvalidOperationException("FrontendCatalog did not reload from disk.");

        Dictionary<string, UnityEngine.Object> reloadedObjectsByKey = new Dictionary<string, UnityEngine.Object>();
        List<ObjectSnapshot> finalSnapshots = new List<ObjectSnapshot>();
        foreach (string rootName in RootNames)
        {
            GameObject root = FindRoot(targetScene, rootName);
            if (root == null)
                throw new InvalidOperationException("Migrated root missing after reload: " + rootName);
            CaptureReloadedRoot(root, finalSnapshots, reloadedObjectsByKey);
        }

        Dictionary<string, string> idRemap = new Dictionary<string, string>();
        string sourceSceneGuid = AssetDatabase.AssetPathToGUID(SourceScenePath);
        string targetSceneGuid = AssetDatabase.AssetPathToGUID(TargetScenePath);
        Dictionary<string, ObjectSnapshot> finalByKey = finalSnapshots.ToDictionary(
            item => MakeKey(item.RootName, item.HierarchyPath, item.ObjectType, item.ComponentOrder),
            item => item);
        foreach (ObjectSnapshot oldSnapshot in objectSnapshots)
        {
            string key = MakeKey(
                oldSnapshot.RootName,
                oldSnapshot.HierarchyPath,
                oldSnapshot.ObjectType,
                oldSnapshot.ComponentOrder);
            if (!finalByKey.TryGetValue(key, out ObjectSnapshot finalSnapshot))
                throw new InvalidOperationException("Component/object missing after scene reload: " + key);
            if (oldSnapshot.ScriptGuid != finalSnapshot.ScriptGuid)
                throw new InvalidOperationException("Script GUID changed during scene migration: " + key);
            string expectedAssetGuid = oldSnapshot.AssetGuid == sourceSceneGuid
                ? targetSceneGuid
                : oldSnapshot.AssetGuid;
            if (finalSnapshot.AssetGuid != expectedAssetGuid ||
                finalSnapshot.LocalFileId != oldSnapshot.LocalFileId)
                throw new InvalidOperationException("Persistent asset GUID/fileID changed during scene migration: " + key);
            if (!string.IsNullOrEmpty(oldSnapshot.OwnerGameObjectGlobalId))
            {
                string expectedOwnerId = idRemap[oldSnapshot.OwnerGameObjectGlobalId];
                if (finalSnapshot.OwnerGameObjectGlobalId != expectedOwnerId)
                    throw new InvalidOperationException("Component changed owning GameObject during scene migration: " + key);
            }
            idRemap[oldSnapshot.OldGlobalId] = finalSnapshot.OldGlobalId;
        }

        VerifyReloadedReferences(referenceSnapshots, reloadedObjectsByKey);
        if (transientNonPersistentMeshFiltersBefore != transientNonPersistentMeshFiltersAfter)
            throw new InvalidOperationException("Transient non-persistent MeshFilter count changed across disk reload.");
        foreach (string rootName in RootNames)
        {
            if (FindRoot(sourceScene, rootName) != null)
                throw new InvalidOperationException("Source scene still contains migrated root: " + rootName);
        }

        WriteMigrationReport(objectSnapshots, finalSnapshots, referenceSnapshots.Count);
        EditorSceneManager.SetActiveScene(sourceScene);
        EditorSceneManager.SaveScene(sourceScene);
    }

    private static void EnsureNoDirtyOpenScenes()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene.IsValid() && scene.isLoaded && scene.isDirty)
                throw new InvalidOperationException(
                    "Refusing to replace an unsaved open scene: " + scene.path);
        }
    }

    private static void EnsureNoExternalSerializedReferences()
    {
        HashSet<string> rootNames = new HashSet<string>(RootNames, StringComparer.Ordinal);
        string reportDirectory = Path.Combine(Application.dataPath, "..", "AuditReports");
        string rootReport = Path.Combine(reportDirectory, "46-scene-root-dependency-summary.csv");
        string unityEventReport = Path.Combine(reportDirectory, "44-scene-unityevent-exact-index.csv");
        if (!File.Exists(rootReport) || !File.Exists(unityEventReport))
            throw new FileNotFoundException("Current root-dependency and UnityEvent audit CSVs are required before migration.");

        if (File.GetLastWriteTimeUtc(rootReport) < File.GetLastWriteTimeUtc(SourceScenePath) ||
            File.GetLastWriteTimeUtc(unityEventReport) < File.GetLastWriteTimeUtc(SourceScenePath))
            throw new InvalidOperationException("Scene dependency reports are older than level0.unity; rerun the static audit before migration.");

        string[] rootLines = File.ReadAllLines(rootReport);
        for (int i = 1; i < rootLines.Length; i++)
        {
            string[] columns = rootLines[i].Split(',');
            if (columns.Length < 3)
                continue;
            string source = columns[1].Trim('"');
            string target = columns[3].Trim('"');
            if (source != target && (rootNames.Contains(source) || rootNames.Contains(target)))
                throw new InvalidOperationException(
                    "A serialized cross-root edge blocks migration: " + source + " -> " + target);
        }

        string[] eventLines = File.ReadAllLines(unityEventReport);
        for (int i = 1; i < eventLines.Length; i++)
        {
            string[] columns = eventLines[i].Split(',');
            if (columns.Length < 4)
                continue;
            string sourcePath = columns[0].Trim('"');
            string targetPath = columns[3].Trim('"');
            string sourceRoot = sourcePath.Split('/')[0];
            string targetRoot = targetPath.Split('/')[0];
            if (rootNames.Contains(targetRoot) && !rootNames.Contains(sourceRoot))
                throw new InvalidOperationException(
                    "An external persistent UnityEvent targets a root being moved: " + sourcePath + " -> " + targetPath);
        }
    }

    private static GameObject FindRoot(Scene scene, string rootName)
    {
        if (!scene.IsValid() || !scene.isLoaded)
            return null;
        return scene.GetRootGameObjects().FirstOrDefault(root => root.name == rootName);
    }

    private static void CaptureRoot(
        GameObject root,
        List<ObjectSnapshot> objectSnapshots,
        List<ReferenceSnapshot> referenceSnapshots)
    {
        foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
        {
            GameObject gameObject = transform.gameObject;
            string hierarchyPath = GetHierarchyPath(transform, root.transform);
            objectSnapshots.Add(new ObjectSnapshot
            {
                OldGlobalId = GetOriginalGlobalId(gameObject),
                RootName = root.name,
                HierarchyPath = hierarchyPath,
                ObjectType = "GameObject",
                ComponentOrder = -1,
                ScriptGuid = string.Empty,
                OwnerGameObjectGlobalId = string.Empty,
                AssetGuid = GetOriginalPersistentGuid(gameObject, out long gameObjectLocalId),
                LocalFileId = gameObjectLocalId
            });

            Component[] components = gameObject.GetComponents<Component>();
            for (int componentIndex = 0; componentIndex < components.Length; componentIndex++)
            {
                Component component = components[componentIndex];
                if (component == null)
                    throw new InvalidOperationException(
                        "Missing script found before migration at " + root.name + "/" + hierarchyPath);

                if (!TryParsePersistentGlobalId(GetOriginalGlobalId(component), out string ignoredGuid, out long ignoredFileId))
                {
                    if (component is MeshFilter)
                    {
                        transientNonPersistentMeshFiltersBefore++;
                        continue;
                    }
                    throw new InvalidOperationException(
                        "A component has no persistent GlobalObjectId and is not an approved transient MeshFilter: " +
                        root.name + "/" + hierarchyPath + " (" + component.GetType().FullName + ").");
                }

                string scriptGuid = string.Empty;
                MonoBehaviour behaviour = component as MonoBehaviour;
                if (behaviour != null)
                {
                    MonoScript script = MonoScript.FromMonoBehaviour(behaviour);
                    if (script != null)
                        scriptGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(script));
                }

                objectSnapshots.Add(new ObjectSnapshot
                {
                    OldGlobalId = GetOriginalGlobalId(component),
                    RootName = root.name,
                    HierarchyPath = hierarchyPath,
                    ObjectType = component.GetType().FullName,
                    ComponentOrder = componentIndex,
                    ScriptGuid = scriptGuid,
                    OwnerGameObjectGlobalId = GetOriginalGlobalId(gameObject),
                    AssetGuid = GetOriginalPersistentGuid(component, out long componentLocalId),
                    LocalFileId = componentLocalId
                });

                CaptureSerializedReferences(component, root.name, hierarchyPath, componentIndex, referenceSnapshots);
            }
        }
    }

    private static void CaptureSerializedReferences(
        Component component,
        string rootName,
        string hierarchyPath,
        int componentOrder,
        List<ReferenceSnapshot> referenceSnapshots)
    {
        SerializedObject serializedObject = new SerializedObject(component);
        SerializedProperty property = serializedObject.GetIterator();
        bool enterChildren = true;
        string sourceKey = MakeKey(rootName, hierarchyPath, component.GetType().FullName, componentOrder);
        while (property.Next(enterChildren))
        {
            enterChildren = true;
            if (property.propertyType != SerializedPropertyType.ObjectReference ||
                property.objectReferenceValue == null ||
                property.propertyPath == "m_GameObject")
                continue;

            referenceSnapshots.Add(new ReferenceSnapshot
            {
                SourceKey = sourceKey,
                PropertyPath = property.propertyPath,
                TargetAssetGuid = GetOriginalPersistentGuid(property.objectReferenceValue, out long targetLocalFileId),
                TargetLocalFileId = targetLocalFileId,
                SourceComponent = component,
                TargetObject = property.objectReferenceValue
            });
        }
    }

    private static void VerifyInMemoryReferences(List<ReferenceSnapshot> references)
    {
        foreach (ReferenceSnapshot reference in references)
        {
            Component component = reference.SourceComponent;
            if (component == null)
                throw new InvalidOperationException("Serialized reference source disappeared during move: " + reference.SourceKey);
            SerializedObject serializedObject = new SerializedObject(component);
            SerializedProperty property = serializedObject.FindProperty(reference.PropertyPath);
            if (property == null || property.objectReferenceValue != reference.TargetObject)
                throw new InvalidOperationException(
                    "Serialized reference changed during move: " + component.name + "." + reference.PropertyPath);
        }
    }

    private static void CaptureReloadedRoot(
        GameObject root,
        List<ObjectSnapshot> snapshots,
        Dictionary<string, UnityEngine.Object> objectsByKey)
    {
        foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
        {
            string hierarchyPath = GetHierarchyPath(transform, root.transform);
            GameObject gameObject = transform.gameObject;
            AddReloadedObject(
                gameObject,
                root.name,
                hierarchyPath,
                "GameObject",
                -1,
                string.Empty,
                string.Empty,
                snapshots,
                objectsByKey);

            Component[] components = gameObject.GetComponents<Component>();
            for (int componentIndex = 0; componentIndex < components.Length; componentIndex++)
            {
                Component component = components[componentIndex];
                if (component == null)
                    throw new InvalidOperationException("Missing script after reload at " + root.name + "/" + hierarchyPath);
                if (!TryParsePersistentGlobalId(
                    GlobalObjectId.GetGlobalObjectIdSlow(component).ToString(),
                    out string ignoredGuid,
                    out long ignoredFileId))
                {
                    if (component is MeshFilter)
                    {
                        transientNonPersistentMeshFiltersAfter++;
                        continue;
                    }
                    throw new InvalidOperationException(
                        "A component has no persistent GlobalObjectId after reload and is not an approved transient MeshFilter: " +
                        root.name + "/" + hierarchyPath + " (" + component.GetType().FullName + ").");
                }
                string scriptGuid = string.Empty;
                MonoBehaviour behaviour = component as MonoBehaviour;
                if (behaviour != null)
                {
                    MonoScript script = MonoScript.FromMonoBehaviour(behaviour);
                    if (script != null)
                        scriptGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(script));
                }
                AddReloadedObject(
                    component,
                    root.name,
                    hierarchyPath,
                    component.GetType().FullName,
                    componentIndex,
                    scriptGuid,
                    GlobalObjectId.GetGlobalObjectIdSlow(gameObject).ToString(),
                    snapshots,
                    objectsByKey);
            }
        }
    }

    private static void AddReloadedObject(
        UnityEngine.Object value,
        string rootName,
        string hierarchyPath,
        string objectType,
        int componentOrder,
        string scriptGuid,
        string ownerGameObjectGlobalId,
        List<ObjectSnapshot> snapshots,
        Dictionary<string, UnityEngine.Object> objectsByKey)
    {
        string globalId = GlobalObjectId.GetGlobalObjectIdSlow(value).ToString();
        snapshots.Add(new ObjectSnapshot
        {
            OldGlobalId = globalId,
            RootName = rootName,
            HierarchyPath = hierarchyPath,
            ObjectType = objectType,
            ComponentOrder = componentOrder,
            ScriptGuid = scriptGuid,
            OwnerGameObjectGlobalId = ownerGameObjectGlobalId,
            AssetGuid = GetPersistentGuid(value, out long localFileId),
            LocalFileId = localFileId
        });
        objectsByKey[MakeKey(rootName, hierarchyPath, objectType, componentOrder)] = value;
    }

    private static void VerifyReloadedReferences(
        List<ReferenceSnapshot> references,
        Dictionary<string, UnityEngine.Object> reloadedObjectsByKey)
    {
        string sourceSceneGuid = AssetDatabase.AssetPathToGUID(SourceScenePath);
        string targetSceneGuid = AssetDatabase.AssetPathToGUID(TargetScenePath);
        foreach (ReferenceSnapshot reference in references)
        {
            if (!reloadedObjectsByKey.TryGetValue(reference.SourceKey, out UnityEngine.Object sourceObject))
                throw new InvalidOperationException("Could not resolve migrated reference source: " + reference.SourceKey);

            Component component = sourceObject as Component;
            if (component == null)
                throw new InvalidOperationException("Migrated reference source is not a Component: " + reference.SourceKey);

            SerializedObject serializedObject = new SerializedObject(component);
            SerializedProperty property = serializedObject.FindProperty(reference.PropertyPath);
            if (property == null || property.objectReferenceValue == null)
                throw new InvalidOperationException(
                    "Serialized reference missing after reload: " + component.name + "." + reference.PropertyPath);

            string actualTargetGuid = GetPersistentGuid(property.objectReferenceValue, out long actualTargetLocalFileId);
            string expectedTargetGuid = reference.TargetAssetGuid == sourceSceneGuid
                ? targetSceneGuid
                : reference.TargetAssetGuid;
            if (actualTargetGuid != expectedTargetGuid || actualTargetLocalFileId != reference.TargetLocalFileId)
                throw new InvalidOperationException(
                    "Serialized reference target changed after reload: " + component.name + "." + reference.PropertyPath);
        }
    }

    private static string GetHierarchyPath(Transform transform, Transform root)
    {
        if (transform == root)
            return string.Empty;

        List<string> parts = new List<string>();
        Transform current = transform;
        while (current != null && current != root)
        {
            parts.Add(current.name + "[" + current.GetSiblingIndex() + "]");
            current = current.parent;
        }
        parts.Reverse();
        return string.Join("/", parts);
    }

    private static string GetOriginalGlobalId(UnityEngine.Object value)
    {
        string globalId = GlobalObjectId.GetGlobalObjectIdSlow(value).ToString();
        GameObject gameObject = value as GameObject;
        if (gameObject == null)
        {
            Component component = value as Component;
            if (component != null)
                gameObject = component.gameObject;
        }

        if (gameObject == null ||
            gameObject.scene.path != TargetScenePath ||
            !RootNames.Contains(gameObject.transform.root.name))
            return globalId;

        string targetSceneGuid = AssetDatabase.AssetPathToGUID(TargetScenePath);
        string sourceSceneGuid = AssetDatabase.AssetPathToGUID(SourceScenePath);
        if (string.IsNullOrEmpty(targetSceneGuid) || string.IsNullOrEmpty(sourceSceneGuid) ||
            !globalId.Contains(targetSceneGuid))
            return globalId;

        return globalId.Replace(targetSceneGuid, sourceSceneGuid);
    }

    private static string GetPersistentGuid(UnityEngine.Object value, out long localFileId)
    {
        string globalId = GlobalObjectId.GetGlobalObjectIdSlow(value).ToString();
        if (!TryParsePersistentGlobalId(globalId, out string guid, out localFileId))
            throw new InvalidOperationException("Could not obtain persistent GUID/fileID for " + value.name + " (" + value.GetType().FullName + "): " + globalId);
        return guid;
    }

    private static string GetOriginalPersistentGuid(UnityEngine.Object value, out long localFileId)
    {
        string globalId = GetOriginalGlobalId(value);
        if (!TryParsePersistentGlobalId(globalId, out string guid, out localFileId))
            throw new InvalidOperationException("Could not reconstruct persistent GUID/fileID for " + value.name + " (" + value.GetType().FullName + "): " + globalId);
        return guid;
    }

    private static bool TryParsePersistentGlobalId(string globalId, out string guid, out long localFileId)
    {
        guid = string.Empty;
        localFileId = 0;
        string[] parts = globalId.Split('-');
        if (parts.Length != 5 || parts[0] != "GlobalObjectId_V1" || parts[1] == "0" ||
            !long.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out localFileId) ||
            localFileId == 0)
            return false;

        guid = parts[2];
        return guid.Length == 32;
    }

    private static string MakeKey(string root, string path, string type, int componentOrder)
    {
        return root + "|" + path + "|" + type + "|" + componentOrder;
    }

    private static void AddSceneToBuildSettings(string scenePath)
    {
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        if (scenes.Any(scene => scene.path == scenePath && scene.enabled))
            return;

        List<EditorBuildSettingsScene> updated = scenes.ToList();
        updated.RemoveAll(scene => scene.path == scenePath);
        updated.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = updated.ToArray();
    }

    private static void WriteMigrationReport(
        List<ObjectSnapshot> before,
        List<ObjectSnapshot> after,
        int serializedReferenceCount)
    {
        string fullMappingReportPath = Path.GetFullPath(
            Path.Combine(Application.dataPath, "..", MappingReportPath));
        string directory = Path.GetDirectoryName(fullMappingReportPath);
        if (!Directory.Exists(directory))
            Directory.CreateDirectory(directory);

        Dictionary<string, ObjectSnapshot> afterByKey = after.ToDictionary(
            item => MakeKey(item.RootName, item.HierarchyPath, item.ObjectType, item.ComponentOrder),
            item => item);
        StringBuilder csv = new StringBuilder();
        csv.AppendLine("root,hierarchy_path,object_type,component_order,script_guid,old_owner_gameobject_global_id,new_owner_gameobject_global_id,old_asset_guid,new_asset_guid,old_local_file_id,new_local_file_id,old_global_object_id,new_global_object_id");
        foreach (ObjectSnapshot oldSnapshot in before)
        {
            string key = MakeKey(
                oldSnapshot.RootName,
                oldSnapshot.HierarchyPath,
                oldSnapshot.ObjectType,
                oldSnapshot.ComponentOrder);
            ObjectSnapshot newSnapshot = afterByKey[key];
            csv.AppendLine(string.Join(",", new[]
            {
                Csv(oldSnapshot.RootName),
                Csv(oldSnapshot.HierarchyPath),
                Csv(oldSnapshot.ObjectType),
                oldSnapshot.ComponentOrder.ToString(),
                Csv(oldSnapshot.ScriptGuid),
                Csv(oldSnapshot.OwnerGameObjectGlobalId),
                Csv(afterByKey[key].OwnerGameObjectGlobalId),
                Csv(oldSnapshot.AssetGuid),
                Csv(afterByKey[key].AssetGuid),
                oldSnapshot.LocalFileId.ToString(),
                afterByKey[key].LocalFileId.ToString(),
                Csv(oldSnapshot.OldGlobalId),
                Csv(newSnapshot.OldGlobalId)
            }));
        }
        File.WriteAllText(fullMappingReportPath, csv.ToString(), new UTF8Encoding(false));

        string summaryPath = Path.Combine(directory, "FrontendCatalog-migration-summary.md");
        File.WriteAllText(
            summaryPath,
            "# FrontendCatalog scene migration\n\n" +
            "- Source scene: `" + SourceScenePath + "`\n" +
            "- Target scene: `" + TargetScenePath + "` (additive)\n" +
            "- Migrated roots: " + string.Join(", ", RootNames) + "\n" +
            "- GameObjects/components mapped: " + before.Count + "\n" +
            "- Persistent asset GUID/local fileIDs checked and preserved: " + before.Count + "\n" +
            "- Transient non-persistent MeshFilter components skipped (not serialized): " + transientNonPersistentMeshFiltersBefore + "\n" +
            "- Non-null serialized object references verified before and after disk reload: " + serializedReferenceCount + "\n" +
            "- Old/new GlobalObjectId mapping: `FrontendCatalog-migration-map.csv`\n" +
            "- No prefabs or script GUIDs were moved or rewritten.\n" +
            "- Play Mode behavior still requires runtime validation.\n",
            new UTF8Encoding(false));
        Debug.Log("[FrontendCatalogSceneMigration] Wrote mapping report: " + fullMappingReportPath);
        AssetDatabase.Refresh();
    }

    private static string Csv(string value)
    {
        value = value ?? string.Empty;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
