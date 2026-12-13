// Copy this file to Assets/Editor only after shader drafts compile and are visually approved.
// It is deliberately kept under Tools/MigrationDrafts so Unity does not import or run it yet.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

internal static class ConfigureRenderer2DAndGLES2
{
    private const string GameplayScenePath = "Assets/Scenes/level0.unity";
    private const string Renderer2DAssetPath =
        "Assets/Settings/Gameplay_Renderer2DData.asset";

    private static readonly string[] PipelineAssetPaths =
    {
        "Assets/Settings/Very Low_PipelineAsset.asset",
        "Assets/Settings/Low_PipelineAsset.asset",
        "Assets/Settings/Medium_PipelineAsset.asset",
        "Assets/Settings/High_PipelineAsset.asset",
        "Assets/Settings/Very High_PipelineAsset.asset",
        "Assets/Settings/Ultra_PipelineAsset.asset"
    };

    [MenuItem("Tools/PvZ Migration/1 - Add secondary Renderer2D")]
    private static void AddSecondaryRenderer2D()
    {
        Scene activeScene = EditorSceneManager.GetActiveScene();
        if (activeScene.path != GameplayScenePath)
        {
            EditorUtility.DisplayDialog(
                "PvZ Renderer2D migration",
                "Open Assets/Scenes/level0.unity as the active scene first. No assets were changed.",
                "OK");
            return;
        }

        Camera mainCamera = FindMainCamera(activeScene);
        if (mainCamera == null)
        {
            EditorUtility.DisplayDialog(
                "PvZ Renderer2D migration",
                "Expected exactly one MainCamera in level0.unity. No assets were changed.",
                "OK");
            return;
        }

        UniversalAdditionalCameraData cameraData =
            mainCamera.GetComponent<UniversalAdditionalCameraData>();
        if (cameraData == null)
        {
            EditorUtility.DisplayDialog(
                "PvZ Renderer2D migration",
                "The MainCamera has no UniversalAdditionalCameraData. No assets were changed.",
                "OK");
            return;
        }

        SerializedObject serializedCamera = new SerializedObject(cameraData);
        SerializedProperty cameraRendererIndex =
            serializedCamera.FindProperty("m_RendererIndex");
        if (cameraRendererIndex == null ||
            (cameraRendererIndex.intValue != -1 &&
             cameraRendererIndex.intValue != 1))
        {
            EditorUtility.DisplayDialog(
                "PvZ Renderer2D migration",
                "MainCamera has an unexpected renderer index. Expected -1 (default) or 1. No assets were changed.",
                "OK");
            return;
        }

        Renderer2DData renderer2D =
            AssetDatabase.LoadAssetAtPath<Renderer2DData>(Renderer2DAssetPath);
        if (renderer2D == null &&
            AssetDatabase.LoadMainAssetAtPath(Renderer2DAssetPath) != null)
        {
            EditorUtility.DisplayDialog(
                "PvZ Renderer2D migration",
                "An asset already exists at " + Renderer2DAssetPath +
                " but is not Renderer2DData. No assets were changed.",
                "OK");
            return;
        }

        var pipelines = new List<UniversalRenderPipelineAsset>();
        foreach (string path in PipelineAssetPaths)
        {
            UniversalRenderPipelineAsset pipeline =
                AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (pipeline == null)
            {
                EditorUtility.DisplayDialog(
                    "PvZ Renderer2D migration",
                    "Missing pipeline asset: " + path + ". No assets were changed.",
                    "OK");
                return;
            }

            SerializedObject serializedPipeline = new SerializedObject(pipeline);
            SerializedProperty rendererList =
                serializedPipeline.FindProperty("m_RendererDataList");
            SerializedProperty defaultIndex =
                serializedPipeline.FindProperty("m_DefaultRendererIndex");

            if (rendererList == null || defaultIndex == null ||
                defaultIndex.intValue != 0 || rendererList.arraySize < 1 ||
                !(rendererList.GetArrayElementAtIndex(0).objectReferenceValue
                    is UniversalRendererData))
            {
                EditorUtility.DisplayDialog(
                    "PvZ Renderer2D migration",
                    "Unexpected renderer layout in " + path +
                    ". The existing UniversalRenderer/default index must remain at 0. No assets were changed.",
                    "OK");
                return;
            }

            if (rendererList.arraySize > 2)
            {
                EditorUtility.DisplayDialog(
                    "PvZ Renderer2D migration",
                    "More than two renderer entries exist in " + path +
                    ". Manual review is required. No assets were changed.",
                    "OK");
                return;
            }

            if (rendererList.arraySize == 2)
            {
                UnityEngine.Object existing =
                    rendererList.GetArrayElementAtIndex(1).objectReferenceValue;
                if (existing != null && existing != renderer2D)
                {
                    EditorUtility.DisplayDialog(
                        "PvZ Renderer2D migration",
                        "Renderer index 1 in " + path +
                        " already references a different renderer. No assets were changed.",
                        "OK");
                    return;
                }
            }

            pipelines.Add(pipeline);
        }

        if (!EditorUtility.DisplayDialog(
            "Confirm Renderer2D migration",
            "This will append one shared Renderer2DData as index 1 to all six quality pipeline assets, " +
            "preserve each UniversalRenderer at index 0, and set the level0 MainCamera to index 1. " +
            "Boot and the default renderer remain unchanged. Continue only after all active shaders " +
            "have been converted to Renderer2D-compatible passes.",
            "Apply",
            "Cancel"))
        {
            return;
        }

        bool createdRendererAsset = false;
        if (renderer2D == null)
        {
            renderer2D = ScriptableObject.CreateInstance<Renderer2DData>();
            renderer2D.name = "Gameplay_Renderer2DData";
            AssetDatabase.CreateAsset(renderer2D, Renderer2DAssetPath);
            createdRendererAsset = true;
        }

        SerializedObject rendererSerialized = new SerializedObject(renderer2D);
        SerializedProperty blendStyles =
            rendererSerialized.FindProperty("m_LightBlendStyles");
        if (blendStyles == null || blendStyles.arraySize < 1)
        {
            if (createdRendererAsset)
                AssetDatabase.DeleteAsset(Renderer2DAssetPath);

            EditorUtility.DisplayDialog(
                "PvZ Renderer2D migration",
                "Renderer2DData has no blend style 0. No pipeline or scene references were changed.",
                "OK");
            return;
        }

        foreach (UniversalRenderPipelineAsset pipeline in pipelines)
        {
            SerializedObject serializedPipeline = new SerializedObject(pipeline);
            SerializedProperty rendererList =
                serializedPipeline.FindProperty("m_RendererDataList");

            if (rendererList.arraySize == 1)
                rendererList.arraySize = 2;

            rendererList.GetArrayElementAtIndex(1).objectReferenceValue = renderer2D;
            serializedPipeline.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
        }

        cameraRendererIndex.intValue = 1;
        serializedCamera.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(cameraData);
        EditorSceneManager.MarkSceneDirty(activeScene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(activeScene);

        Debug.Log(
            "[PvZ Migration] Renderer2D appended at index 1. " +
            "UniversalRenderer/default index 0 preserved in all six pipeline assets.");
    }

    [MenuItem("Tools/PvZ Migration/2 - Append OpenGLES2 Android fallback")]
    private static void AppendOpenGLES2Fallback()
    {
        if (!EditorUtility.DisplayDialog(
            "Confirm Android GLES2 API",
            "This disables Auto Graphics API and appends OpenGLES2 after the currently configured " +
            "Vulkan/OpenGLES3 APIs. Modern APIs keep priority; GLES2 is the final fallback. Continue?",
            "Apply",
            "Cancel"))
        {
            return;
        }

        GraphicsDeviceType[] current =
            PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);

        if (current == null || current.Length == 0)
        {
            // Exact fallback to the currently audited serialized project order.
            current = new[]
            {
                GraphicsDeviceType.Vulkan,
                GraphicsDeviceType.OpenGLES3
            };
        }

        var updated = new List<GraphicsDeviceType>(current);
        if (!updated.Contains(GraphicsDeviceType.OpenGLES2))
            updated.Add(GraphicsDeviceType.OpenGLES2);

        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, updated.ToArray());

        Debug.Log(
            "[PvZ Migration] Android Graphics APIs: " +
            string.Join(", ", updated) +
            ". Vulkan/OpenGLES3 priority preserved; OpenGLES2 appended as fallback.");
    }

    private static Camera FindMainCamera(Scene scene)
    {
        Camera result = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Camera[] cameras = root.GetComponentsInChildren<Camera>(true);
            foreach (Camera camera in cameras)
            {
                if (!camera.CompareTag("MainCamera"))
                    continue;

                if (result != null)
                    return null;

                result = camera;
            }
        }

        return result;
    }
}
