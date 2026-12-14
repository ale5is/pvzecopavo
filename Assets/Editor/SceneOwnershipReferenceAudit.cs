using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Read-only scene audit. Emits exact GlobalObjectId/fileID edges without modifying scenes.
    /// Run with -executeMethod Pavo.EditorAudit.SceneOwnershipReferenceAudit.Run.
    /// </summary>
    public static class SceneOwnershipReferenceAudit
    {
        private static readonly StringBuilder Components = new StringBuilder();
        private static readonly StringBuilder References = new StringBuilder();
        private static readonly StringBuilder Events = new StringBuilder();
        private static int sceneCount;
        private static int gameObjectCount;
        private static int componentCount;
        private static int referenceCount;
        private static int missingReferenceCount;
        private static int eventCount;

        [MenuItem("Tools/Pavo/Audit/Exact Scene Ownership References")]
        public static void Run()
        {
            try
            {
                RunCore();
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        public static void RunForCurrentProject()
        {
            RunCore();
        }

        private static void RunCore()
        {
            Components.Length = 0;
            References.Length = 0;
            Events.Length = 0;
            sceneCount = 0;
            gameObjectCount = 0;
            componentCount = 0;
            referenceCount = 0;
            missingReferenceCount = 0;
            eventCount = 0;

            Components.AppendLine("scene_path,root_name,gameobject_path,gameobject_file_id,parent_gameobject_file_id,active_self,active_in_hierarchy,component_order,component_type,component_file_id,script_path,prefab_instance");
            References.AppendLine("scene_path,source_root,source_gameobject_path,source_gameobject_file_id,source_component_order,source_component_type,source_component_file_id,source_script_path,property_path,target_kind,target_name,target_type,target_scene_path,target_gameobject_path,target_gameobject_file_id,target_component_file_id,target_global_object_id,target_asset_path,target_asset_guid,target_local_file_id,target_prefab_instance");
            Events.AppendLine("scene_path,source_gameobject_path,source_gameobject_file_id,source_component_type,source_component_file_id,event_property_path,method_name,target_name,target_type,target_scene_path,target_gameobject_path,target_gameobject_file_id,target_component_file_id,method_found,method_signatures");

            string outputDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "AuditReports"));
            Directory.CreateDirectory(outputDirectory);

                string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" });
                for (int i = 0; i < sceneGuids.Length; i++)
                {
                    string scenePath = AssetDatabase.GUIDToAssetPath(sceneGuids[i]);
                    if (string.IsNullOrEmpty(scenePath) || !scenePath.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                        continue;

                    Scene loaded = SceneManager.GetSceneByPath(scenePath);
                    if (!loaded.IsValid() || !loaded.isLoaded)
                        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
                }

                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    Scene scene = SceneManager.GetSceneAt(i);
                    if (!scene.IsValid() || !scene.isLoaded || string.IsNullOrEmpty(scene.path) || !scene.path.StartsWith("Assets/", StringComparison.Ordinal))
                        continue;

                    sceneCount++;
                    GameObject[] roots = scene.GetRootGameObjects();
                    for (int r = 0; r < roots.Length; r++)
                        InspectHierarchy(scene.path, roots[r]);
                }

                File.WriteAllText(Path.Combine(outputDirectory, "42-scene-reference-graph.csv"), References.ToString(), new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(outputDirectory, "43-scene-component-fileid-index.csv"), Components.ToString(), new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(outputDirectory, "44-scene-unityevent-exact-index.csv"), Events.ToString(), new UTF8Encoding(false));

            Debug.Log("[SceneOwnershipReferenceAudit] scenes=" + sceneCount +
                " gameObjects=" + gameObjectCount + " components=" + componentCount +
                " references=" + referenceCount + " missingReferences=" + missingReferenceCount +
                " persistentEvents=" + eventCount + " output=" + outputDirectory);
        }

        private static void InspectHierarchy(string scenePath, GameObject gameObject)
        {
            if (gameObject == null)
                return;

            gameObjectCount++;
            string objectPath = GetHierarchyPath(gameObject.transform);
            string rootName = objectPath.Split('/')[0];
            string gameObjectId = GetObjectId(gameObject, out _, out _, out _);
            string parentId = gameObject.transform.parent == null
                ? ""
                : GetObjectId(gameObject.transform.parent.gameObject, out _, out _, out _);

            Component[] attached = gameObject.GetComponents<Component>();
            for (int i = 0; i < attached.Length; i++)
            {
                Component component = attached[i];
                if (component == null)
                {
                    Components.AppendLine(string.Join(",", new[] {
                        Csv(scenePath), Csv(rootName), Csv(objectPath), Csv(gameObjectId), Csv(parentId),
                        gameObject.activeSelf.ToString(), gameObject.activeInHierarchy.ToString(), i.ToString(),
                        "MissingScript", "", "", PrefabUtility.IsPartOfPrefabInstance(gameObject).ToString()
                    }));
                    continue;
                }

                componentCount++;
                string componentId = GetObjectId(component, out _, out _, out _);
                MonoBehaviour behaviour = component as MonoBehaviour;
                MonoScript monoScript = behaviour == null ? null : MonoScript.FromMonoBehaviour(behaviour);
                string scriptPath = monoScript == null ? "" : AssetDatabase.GetAssetPath(monoScript);
                Components.AppendLine(string.Join(",", new[] {
                    Csv(scenePath), Csv(rootName), Csv(objectPath), Csv(gameObjectId), Csv(parentId),
                    gameObject.activeSelf.ToString(), gameObject.activeInHierarchy.ToString(), i.ToString(),
                    Csv(component.GetType().FullName), Csv(componentId), Csv(scriptPath),
                    PrefabUtility.IsPartOfPrefabInstance(component).ToString()
                }));

                InspectSerializedProperties(scenePath, rootName, objectPath, gameObjectId, component, i, scriptPath);
            }

            for (int i = 0; i < gameObject.transform.childCount; i++)
                InspectHierarchy(scenePath, gameObject.transform.GetChild(i).gameObject);
        }

        private static void InspectSerializedProperties(string scenePath, string rootName, string objectPath,
            string gameObjectId, Component component, int componentOrder, string scriptPath)
        {
            SerializedObject serialized;
            try { serialized = new SerializedObject(component); }
            catch { return; }

            string componentId = GetObjectId(component, out _, out _, out _);
            SerializedProperty property = serialized.GetIterator();
            bool enterChildren = true;
            while (property.Next(enterChildren))
            {
                enterChildren = true;
                if (property.propertyType == SerializedPropertyType.ObjectReference)
                {
                    UnityEngine.Object target = property.objectReferenceValue;
                    if (target != null)
                    {
                        string targetGuid;
                        string targetLocalId;
                        string targetGlobalId = GetObjectId(target, out targetGuid, out targetLocalId, out _);
                        GameObject targetGameObject = GetOwningGameObject(target);
                        string targetScenePath = targetGameObject != null && targetGameObject.scene.IsValid()
                            ? targetGameObject.scene.path
                            : "";
                        string targetPath = targetGameObject == null ? "" : GetHierarchyPath(targetGameObject.transform);
                        string targetGameObjectId = targetGameObject == null
                            ? ""
                            : GetObjectId(targetGameObject, out _, out _, out _);
                        string targetComponentId = target is Component
                            ? targetGlobalId
                            : "";
                        string assetPath = AssetDatabase.GetAssetPath(target);
                        string targetKind = !string.IsNullOrEmpty(targetScenePath)
                            ? "scene-object"
                            : !string.IsNullOrEmpty(assetPath) ? "asset" : "builtin-or-nonpersistent";

                        References.AppendLine(string.Join(",", new[] {
                            Csv(scenePath), Csv(rootName), Csv(objectPath), Csv(gameObjectId), componentOrder.ToString(),
                            Csv(component.GetType().FullName), Csv(componentId), Csv(scriptPath), Csv(property.propertyPath),
                            targetKind, Csv(target.name), Csv(target.GetType().FullName), Csv(targetScenePath), Csv(targetPath),
                            Csv(targetGameObjectId), Csv(targetComponentId), Csv(targetGlobalId), Csv(assetPath),
                            Csv(targetGuid), Csv(targetLocalId),
                            (targetGameObject != null && PrefabUtility.IsPartOfPrefabInstance(targetGameObject)).ToString()
                        }));
                        referenceCount++;
                    }
                    else if (property.objectReferenceInstanceIDValue != 0)
                    {
                        References.AppendLine(string.Join(",", new[] {
                            Csv(scenePath), Csv(rootName), Csv(objectPath), Csv(gameObjectId), componentOrder.ToString(),
                            Csv(component.GetType().FullName), Csv(componentId), Csv(scriptPath), Csv(property.propertyPath),
                            "missing-reference", "", "", "", "", "", "", "", "", "", "", ""
                        }));
                        missingReferenceCount++;
                    }
                }

                if (property.propertyType == SerializedPropertyType.String &&
                    property.propertyPath.EndsWith("m_MethodName", StringComparison.Ordinal) &&
                    !string.IsNullOrEmpty(property.stringValue))
                {
                    string targetPropertyPath = property.propertyPath.Substring(0,
                        property.propertyPath.Length - ".m_MethodName".Length) + ".m_Target";
                    SerializedProperty targetProperty = serialized.FindProperty(targetPropertyPath);
                    UnityEngine.Object eventTarget = targetProperty == null ? null : targetProperty.objectReferenceValue;
                    GameObject targetGameObject = eventTarget == null ? null : GetOwningGameObject(eventTarget);
                    string targetScenePath = targetGameObject != null && targetGameObject.scene.IsValid()
                        ? targetGameObject.scene.path
                        : "";
                    string targetPath = targetGameObject == null ? "" : GetHierarchyPath(targetGameObject.transform);
                    string targetGameObjectId = targetGameObject == null
                        ? ""
                        : GetObjectId(targetGameObject, out _, out _, out _);
                    string targetComponentId = eventTarget is Component
                        ? GetObjectId(eventTarget, out _, out _, out _)
                        : "";
                    List<string> signatures = new List<string>();
                    if (eventTarget != null)
                    {
                        MethodInfo[] methods = eventTarget.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public);
                        for (int i = 0; i < methods.Length; i++)
                        {
                            if (methods[i].Name != property.stringValue)
                                continue;
                            ParameterInfo[] parameters = methods[i].GetParameters();
                            List<string> parameterTypes = new List<string>();
                            for (int p = 0; p < parameters.Length; p++)
                                parameterTypes.Add(parameters[p].ParameterType.FullName);
                            signatures.Add(methods[i].Name + "(" + string.Join(";", parameterTypes.ToArray()) + ")");
                        }
                    }
                    Events.AppendLine(string.Join(",", new[] {
                        Csv(scenePath), Csv(objectPath), Csv(gameObjectId), Csv(component.GetType().FullName), Csv(componentId),
                        Csv(property.propertyPath), Csv(property.stringValue), Csv(eventTarget == null ? "" : eventTarget.name),
                        Csv(eventTarget == null ? "" : eventTarget.GetType().FullName), Csv(targetScenePath), Csv(targetPath),
                        Csv(targetGameObjectId), Csv(targetComponentId), (signatures.Count > 0).ToString(),
                        Csv(string.Join(" | ", signatures.ToArray()))
                    }));
                    eventCount++;
                }
            }
        }

        private static GameObject GetOwningGameObject(UnityEngine.Object target)
        {
            GameObject gameObject = target as GameObject;
            if (gameObject != null)
                return gameObject;
            Component component = target as Component;
            return component == null ? null : component.gameObject;
        }

        private static string GetObjectId(UnityEngine.Object target, out string guid, out string localId, out string prefabId)
        {
            guid = "";
            localId = "";
            prefabId = "";
            if (target == null)
                return "";

            try
            {
                GlobalObjectId globalId = GlobalObjectId.GetGlobalObjectIdSlow(target);
                guid = globalId.assetGUID.ToString();
                localId = globalId.targetObjectId.ToString();
                prefabId = globalId.targetPrefabId.ToString();
                if (globalId.targetObjectId != 0)
                    return globalId.ToString();
            }
            catch { }

            try
            {
                string assetGuid;
                long assetLocalId;
                if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(target, out assetGuid, out assetLocalId))
                {
                    guid = assetGuid;
                    localId = assetLocalId.ToString();
                }
            }
            catch { }
            return "";
        }

        private static string GetHierarchyPath(Transform transform)
        {
            Stack<string> names = new Stack<string>();
            Transform current = transform;
            while (current != null)
            {
                names.Push(current.name);
                current = current.parent;
            }
            return string.Join("/", names.ToArray());
        }

        private static string Csv(string value)
        {
            if (value == null)
                return "";
            return "\"" + value.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\"";
        }
    }
}
