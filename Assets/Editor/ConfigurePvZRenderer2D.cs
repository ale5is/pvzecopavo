using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Adds URP's 2D renderer as an explicit secondary renderer while preserving
/// the existing Universal Renderer as the default for non-gameplay cameras.
/// </summary>
public static class ConfigurePvZRenderer2D
{
    private const string RendererAssetPath = "Assets/Settings/PvZ_Renderer2DData.asset";
    private const string GameplayScenePath = "Assets/Scenes/CameraPresentation.unity";

    [MenuItem("Tools/PvZ/Configure Gameplay 2D Renderer")]
    public static void Apply()
    {
        Renderer2DData renderer2D = AssetDatabase.LoadAssetAtPath<Renderer2DData>(RendererAssetPath);
        if (renderer2D == null)
        {
            renderer2D = ScriptableObject.CreateInstance<Renderer2DData>();
            renderer2D.name = "PvZ_Renderer2DData";
            AssetDatabase.CreateAsset(renderer2D, RendererAssetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(RendererAssetPath, ImportAssetOptions.ForceUpdate);
            renderer2D = AssetDatabase.LoadAssetAtPath<Renderer2DData>(RendererAssetPath);
        }

        ValidateDefaultLightBlendStyle(renderer2D);

        string[] pipelineGuids = AssetDatabase.FindAssets(
            "t:UniversalRenderPipelineAsset",
            new[] { "Assets/Settings" });
        if (pipelineGuids.Length != 6)
            throw new InvalidOperationException(
                "Expected six quality URP assets under Assets/Settings; found " + pipelineGuids.Length + ".");

        foreach (string guid in pipelineGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            UniversalRenderPipelineAsset pipeline =
                AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (pipeline == null)
                throw new InvalidOperationException("Could not load URP asset: " + path);

            var serializedPipeline = new SerializedObject(pipeline);
            SerializedProperty renderers = serializedPipeline.FindProperty("m_RendererDataList");
            SerializedProperty defaultIndex = serializedPipeline.FindProperty("m_DefaultRendererIndex");
            if (renderers == null || defaultIndex == null || renderers.arraySize == 0)
                throw new InvalidOperationException("URP renderer list is missing or empty: " + path);
            if (defaultIndex.intValue != 0)
                throw new InvalidOperationException("Unexpected default renderer index in " + path);

            if (renderers.arraySize == 1)
            {
                renderers.InsertArrayElementAtIndex(1);
                renderers.GetArrayElementAtIndex(1).objectReferenceValue = renderer2D;
            }
            else if (renderers.arraySize >= 2)
            {
                UnityEngine.Object existing = renderers.GetArrayElementAtIndex(1).objectReferenceValue;
                if (existing == null)
                    renderers.GetArrayElementAtIndex(1).objectReferenceValue = renderer2D;
                else if (existing != renderer2D)
                    throw new InvalidOperationException(
                        "Renderer index 1 is already assigned to another renderer in " + path);
            }

            serializedPipeline.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
        }

        Scene gameplayScene = EditorSceneManager.OpenScene(
            GameplayScenePath,
            OpenSceneMode.Single);
        Camera[] cameras = UnityEngine.Object.FindObjectsOfType<Camera>(true);
        if (cameras.Length != 1)
            throw new InvalidOperationException(
                "Expected one gameplay camera in CameraPresentation; found " + cameras.Length + ".");

        UniversalAdditionalCameraData cameraData =
            cameras[0].GetComponent<UniversalAdditionalCameraData>();
        if (cameraData == null)
            throw new InvalidOperationException(
                "Gameplay camera has no UniversalAdditionalCameraData component.");

        var serializedCamera = new SerializedObject(cameraData);
        SerializedProperty rendererIndex = serializedCamera.FindProperty("m_RendererIndex");
        if (rendererIndex == null)
            throw new InvalidOperationException("UniversalAdditionalCameraData.m_RendererIndex was not found.");
        rendererIndex.intValue = 1;
        serializedCamera.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(cameraData);
        EditorSceneManager.MarkSceneDirty(gameplayScene);

        if (!EditorSceneManager.SaveScene(gameplayScene))
            throw new InvalidOperationException("Could not save " + GameplayScenePath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log(
            "Configured Renderer2DData for all six quality pipelines; " +
            "CameraPresentation camera uses renderer index 1 and UniversalRenderer remains default.");
    }

    private static void ValidateDefaultLightBlendStyle(Renderer2DData renderer2D)
    {
        if (renderer2D == null ||
            renderer2D.lightBlendStyles == null ||
            renderer2D.lightBlendStyles.Length == 0)
        {
            throw new InvalidOperationException(
                "Renderer2DData did not initialize its Light2D blend styles.");
        }

        var serializedRenderer = new SerializedObject(renderer2D);
        SerializedProperty styles = serializedRenderer.FindProperty("m_LightBlendStyles");
        SerializedProperty defaultStyle =
            styles != null && styles.arraySize > 0
                ? styles.GetArrayElementAtIndex(0)
                : null;
        SerializedProperty blendMode =
            defaultStyle != null ? defaultStyle.FindPropertyRelative("blendMode") : null;
        if (renderer2D.lightBlendStyles[0].name != "Multiply" ||
            blendMode == null ||
            blendMode.enumValueIndex != 1)
        {
            throw new InvalidOperationException(
                "Renderer2DData blend style 0 must be the URP Multiply style used by existing Light2D components.");
        }
    }
}
