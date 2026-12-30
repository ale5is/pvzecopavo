using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;
using System.Security.Cryptography;

/// <summary>
/// Compiles the GLES2 migration drafts in a minimal Android player build.
/// All temporary assets and Android graphics API overrides are restored.
/// </summary>
public static class GLES2ShaderBuildProbe
{
    private const string ProbeRoot = "Assets/__GLES2ShaderProbe";
    private const string ScenePath = ProbeRoot + "/GLES2Probe.unity";
    private const string LitShaderPath = ProbeRoot + "/LitPlantShader2_GLES2.shader";
    private const string CausticShaderPath = ProbeRoot + "/CausticEffect_GLES2.shader";
    private const string MyBaseShaderPath = ProbeRoot + "/MyBaseShader_GLES2.shader";
    private const string LitBaseShaderPath = ProbeRoot + "/LitBaseShader_GLES2.shader";
    private const string GameUnitShaderPath = ProbeRoot + "/GameUnitShader_GLES2.shader";
    private const string TmpSdfShaderPath = ProbeRoot + "/TMP_SDF_Mobile_GLES2.shader";
    private const string TmpSpriteShaderPath = ProbeRoot + "/TMP_Sprite_GLES2.shader";
    private const string LitMaterialPath = ProbeRoot + "/LitPlantShader2_GLES2.mat";
    private const string CausticMaterialPath = ProbeRoot + "/CausticEffect_GLES2.mat";
    private const string MyBaseMaterialPath = ProbeRoot + "/MyBaseShader_GLES2.mat";
    private const string LitBaseMaterialPath = ProbeRoot + "/LitBaseShader_GLES2.mat";
    private const string GameUnitMaterialPath = ProbeRoot + "/GameUnitShader_GLES2.mat";
    private const string TmpSdfMaterialPath = ProbeRoot + "/TMP_SDF_Mobile_GLES2.mat";
    private const string TmpSdfOutlineMaterialPath = ProbeRoot + "/TMP_SDF_Mobile_Outline_GLES2.mat";
    private const string TmpSdfUnderlayMaterialPath = ProbeRoot + "/TMP_SDF_Mobile_Underlay_GLES2.mat";
    private const string TmpSdfUnderlayInnerMaterialPath = ProbeRoot + "/TMP_SDF_Mobile_UnderlayInner_GLES2.mat";
    private const string TmpSpriteMaterialPath = ProbeRoot + "/TMP_Sprite_GLES2.mat";
    private const string TmpSpriteAssetPath = ProbeRoot + "/EmojiOne_GLES2.asset";
    private const string SpriteTexturePath = ProbeRoot + "/ProbeTexture.png";
    private static readonly string BuildPath = Path.Combine(
        Path.GetTempPath(),
        "PvZ-GLES2ShaderProbe.apk");

    [MenuItem("Tools/PvZ/Run GLES2 Shader Build Probe")]
    public static void Run()
    {
        bool useDefaultApis = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android);
        GraphicsDeviceType[] originalApis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
        ColorSpace originalColorSpace = PlayerSettings.colorSpace;
        bool originalExportAsGoogleAndroidProject = EditorUserBuildSettings.exportAsGoogleAndroidProject;
        Scene originalActiveScene = SceneManager.GetActiveScene();
        Scene probeScene = default;
        bool probeRootCreated = false;
        bool buildSucceeded = false;
        bool outputPathOwned = false;
        string buildMessage = "";

        try
        {
            string absoluteProbeRoot = Path.Combine(Application.dataPath, "__GLES2ShaderProbe");
            if (Directory.Exists(absoluteProbeRoot))
                throw new InvalidOperationException(
                    "Refusing to overwrite an existing probe folder: " + absoluteProbeRoot);

            Directory.CreateDirectory(Path.Combine(Application.dataPath, "__GLES2ShaderProbe"));
            probeRootCreated = true;
            CopyAndRenameShader(
                "Assets/Shader/LitPlantShader2.shader",
                LitShaderPath,
                "Shader \"LitPlantShader2\"",
                "Shader \"PvZ/Probe/LitPlantShader2_GLES2\"");
            CopyAndRenameShader(
                "Assets/Shader/Shader Graphs_CausticEffect.shader",
                CausticShaderPath,
                "Shader \"Shader Graphs/CausticEffect\"",
                "Shader \"PvZ/Probe/CausticEffect_GLES2\"");
            CopyAndRenameShader(
                "Assets/Shader/MyBaseShader.shader",
                MyBaseShaderPath,
                "Shader \"MyBaseShader\"",
                "Shader \"PvZ/Probe/MyBaseShader_GLES2\"");
            CopyAndRenameShader(
                "Assets/Shader/LitBaseShader.shader",
                LitBaseShaderPath,
                "Shader \"LitBaseShader\"",
                "Shader \"PvZ/Probe/LitBaseShader_GLES2\"");
            CopyAndRenameShader(
                "Assets/Shader/Unlit_GameUnitShader.shader",
                GameUnitShaderPath,
                "Shader \"Unlit/GameUnitShader\"",
                "Shader \"PvZ/Probe/GameUnitShader_GLES2\"");
            CopyAndRenameShader(
                "Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile.shader",
                TmpSdfShaderPath,
                "Shader \"TextMeshPro/Mobile/Distance Field\"",
                "Shader \"PvZ/Probe/TMP_SDF_Mobile_GLES2\"");
            CopyAndRenameShader(
                "Assets/TextMesh Pro/Shaders/TMP_Sprite.shader",
                TmpSpriteShaderPath,
                "Shader \"TextMeshPro/Sprite\"",
                "Shader \"PvZ/Probe/TMP_Sprite_GLES2\"");
            CopyProbeInclude(
                "Assets/TextMesh Pro/Shaders/TMPro_Properties.cginc",
                ProbeRoot + "/TMPro_Properties.cginc");
            CopyProbeTexture();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Shader litShader = Shader.Find("PvZ/Probe/LitPlantShader2_GLES2");
            Shader causticShader = Shader.Find("PvZ/Probe/CausticEffect_GLES2");
            Shader myBaseShader = Shader.Find("PvZ/Probe/MyBaseShader_GLES2");
            Shader litBaseShader = Shader.Find("PvZ/Probe/LitBaseShader_GLES2");
            Shader gameUnitShader = Shader.Find("PvZ/Probe/GameUnitShader_GLES2");
            Shader tmpSdfShader = Shader.Find("PvZ/Probe/TMP_SDF_Mobile_GLES2");
            Shader tmpSpriteShader = Shader.Find("PvZ/Probe/TMP_Sprite_GLES2");
            if (litShader == null || causticShader == null || myBaseShader == null ||
                litBaseShader == null || gameUnitShader == null ||
                tmpSdfShader == null || tmpSpriteShader == null)
                throw new InvalidOperationException("One or more GLES2 probe shaders failed to import.");

            Material litMaterial = CreateProbeMaterial(
                litShader,
                "Assets/Material/AMaterial_P2Lit2.mat",
                LitMaterialPath);
            Material causticMaterial = CreateProbeMaterial(
                causticShader,
                "Assets/Material/CausticEffectMat.mat",
                CausticMaterialPath);
            Material myBaseMaterial = CreateProbeMaterial(
                myBaseShader,
                "Assets/Material/AMaterial_Base.mat",
                MyBaseMaterialPath);
            Material litBaseMaterial = CreateProbeMaterial(
                litBaseShader,
                "Assets/Material/AMaterial_P2Lit.mat",
                LitBaseMaterialPath);
            Material gameUnitMaterial = CreateProbeMaterial(
                gameUnitShader,
                "Assets/Material/BaseUnitShader_Mat.mat",
                GameUnitMaterialPath);
            Material tmpSdfMaterial = CreateProbeMaterial(
                tmpSdfShader,
                "Assets/Resources/fonts & materials/LiberationSans SDF Material_0.mat",
                TmpSdfMaterialPath);
            tmpSdfMaterial.DisableKeyword("OUTLINE_ON");
            tmpSdfMaterial.DisableKeyword("UNDERLAY_ON");
            tmpSdfMaterial.DisableKeyword("UNDERLAY_INNER");
            Material tmpSdfOutlineMaterial = CreateProbeMaterial(
                tmpSdfShader,
                "Assets/Resources/fonts & materials/LiberationSans SDF Material_0.mat",
                TmpSdfOutlineMaterialPath);
            tmpSdfOutlineMaterial.DisableKeyword("UNDERLAY_ON");
            tmpSdfOutlineMaterial.DisableKeyword("UNDERLAY_INNER");
            tmpSdfOutlineMaterial.EnableKeyword("OUTLINE_ON");
            tmpSdfOutlineMaterial.SetFloat("_OutlineWidth", 0.2f);
            Material tmpSdfUnderlayMaterial = CreateProbeMaterial(
                tmpSdfShader,
                "Assets/Resources/fonts & materials/LiberationSans SDF Material_0.mat",
                TmpSdfUnderlayMaterialPath);
            tmpSdfUnderlayMaterial.DisableKeyword("OUTLINE_ON");
            tmpSdfUnderlayMaterial.EnableKeyword("UNDERLAY_ON");
            tmpSdfUnderlayMaterial.SetFloat("_UnderlayDilate", 0.1f);
            tmpSdfUnderlayMaterial.SetFloat("_UnderlaySoftness", 0.2f);
            Material tmpSdfUnderlayInnerMaterial = CreateProbeMaterial(
                tmpSdfShader,
                "Assets/Resources/fonts & materials/LiberationSans SDF Material_0.mat",
                TmpSdfUnderlayInnerMaterialPath);
            tmpSdfUnderlayInnerMaterial.DisableKeyword("OUTLINE_ON");
            tmpSdfUnderlayInnerMaterial.EnableKeyword("UNDERLAY_INNER");
            tmpSdfUnderlayInnerMaterial.SetFloat("_UnderlayDilate", 0.1f);
            tmpSdfUnderlayInnerMaterial.SetFloat("_UnderlaySoftness", 0.2f);
            Material tmpSpriteMaterial = CreateProbeMaterial(
                tmpSpriteShader,
                "Assets/Material/TextMeshPro_Sprite.mat",
                TmpSpriteMaterialPath);
            TMP_SpriteAsset sourceSpriteAsset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(
                "Assets/Resources/sprite assets/EmojiOne.asset");
            if (sourceSpriteAsset == null)
                throw new InvalidOperationException("TMP EmojiOne sprite asset was not found.");
            TMP_SpriteAsset probeSpriteAsset = UnityEngine.Object.Instantiate(sourceSpriteAsset);
            probeSpriteAsset.name = "EmojiOne_GLES2";
            SerializedObject serializedSpriteAsset = new SerializedObject(probeSpriteAsset);
            SerializedProperty spriteMaterialProperty = serializedSpriteAsset.FindProperty("material");
            if (spriteMaterialProperty == null)
                throw new InvalidOperationException("TMP sprite asset material property was not found.");
            spriteMaterialProperty.objectReferenceValue = tmpSpriteMaterial;
            serializedSpriteAsset.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(probeSpriteAsset, TmpSpriteAssetPath);
            AssetDatabase.SaveAssets();
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteTexturePath);
            if (sprite == null)
                throw new InvalidOperationException("Probe sprite texture did not import as a Sprite.");

            probeScene = CreateProbeScene(
                sprite,
                litMaterial,
                causticMaterial,
                myBaseMaterial,
                litBaseMaterial,
                gameUnitMaterial,
                tmpSdfMaterial,
                tmpSdfOutlineMaterial,
                tmpSdfUnderlayMaterial,
                tmpSdfUnderlayInnerMaterial,
                probeSpriteAsset);

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(
                BuildTarget.Android,
                new[] { GraphicsDeviceType.OpenGLES2 });
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            // Unity 2022.3 rejects Linear color space with OpenGLES2 before
            // shader compilation. Gamma is used only for this probe and is
            // restored in finally to the exact prior project setting.
            PlayerSettings.colorSpace = ColorSpace.Gamma;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                target = BuildTarget.Android,
                locationPathName = Path.GetFullPath(BuildPath),
                options = BuildOptions.Development | BuildOptions.StrictMode
            };
            string outputPath = Path.GetFullPath(BuildPath);
            if (File.Exists(outputPath))
                throw new InvalidOperationException(
                    "Refusing to overwrite an existing GLES2 probe output: " + outputPath);
            outputPathOwned = true;

            BuildReport report = BuildPipeline.BuildPlayer(options);
            bool buildReportedSuccess = report.summary.result == BuildResult.Succeeded;
            buildMessage = report.summary.result + "; errors=" + report.summary.totalErrors +
                           "; warnings=" + report.summary.totalWarnings +
                           "; reportedOutput=" + report.summary.outputPath;
            if (!buildReportedSuccess)
                throw new InvalidOperationException("GLES2 shader probe build failed: " + buildMessage);

            if (!File.Exists(outputPath) || new FileInfo(outputPath).Length == 0)
                throw new InvalidOperationException(
                    "Unity reported build success but no non-empty APK exists at '" + outputPath + "'. " +
                    "Build report: " + buildMessage);

            long outputBytes = new FileInfo(outputPath).Length;
            using (FileStream apkStream = File.OpenRead(outputPath))
            {
                byte[] signature = new byte[4];
                if (apkStream.Read(signature, 0, signature.Length) != signature.Length ||
                    signature[0] != 0x50 || signature[1] != 0x4B)
                {
                    throw new InvalidOperationException("Build output is not a valid ZIP/APK container.");
                }
            }
            string outputSha256;
            using (SHA256 sha256 = SHA256.Create())
            using (FileStream outputStream = File.OpenRead(outputPath))
                outputSha256 = BitConverter.ToString(sha256.ComputeHash(outputStream)).Replace("-", "");
            buildMessage += "; bytes=" + outputBytes + "; sha256=" + outputSha256;
            buildSucceeded = true;

            Debug.Log("GLES2 shader probe build passed: " + buildMessage);
        }
        finally
        {
            // Restore the serialized API list even when Auto Graphics API was
            // enabled. SetUseDefaultGraphicsAPIs(true) alone leaves the probe's
            // GLES2 list persisted in ProjectSettings.asset.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, originalApis);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, useDefaultApis);
            PlayerSettings.colorSpace = originalColorSpace;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = originalExportAsGoogleAndroidProject;
            if (probeScene.IsValid() && probeScene.isLoaded)
            {
                if (originalActiveScene.IsValid() && originalActiveScene.isLoaded)
                {
                    EditorSceneManager.CloseScene(probeScene, true);
                    SceneManager.SetActiveScene(originalActiveScene);
                }
                else
                {
                    // A clean untitled batchmode scene was replaced with the
                    // probe scene. Open the project's bootstrap scene rather
                    // than trying to close Unity's last loaded scene.
                    EditorSceneManager.OpenScene(
                        "Assets/Scenes/Boot.unity",
                        OpenSceneMode.Single);
                }
            }
            if (probeRootCreated)
                AssetDatabase.DeleteAsset(ProbeRoot);
            AssetDatabase.Refresh();
            if (outputPathOwned && File.Exists(BuildPath))
            {
                try
                {
                    File.Delete(BuildPath);
                }
                catch (Exception cleanupException)
                {
                    Debug.LogWarning(
                        "Could not remove temporary GLES2 probe output '" +
                        BuildPath + "': " + cleanupException.Message);
                }
            }
            Debug.Log("GLES2 shader probe cleanup complete. Build result: " +
                      (buildSucceeded ? buildMessage : "failed; " + buildMessage));
        }
    }

    /// <summary>
    /// Restores the audited project baseline after an older probe invocation
    /// persisted its temporary GLES2/Gamma settings. GLES2 remains a probe-only
    /// build target until visual device validation is approved.
    /// </summary>
    [MenuItem("Tools/PvZ/Restore Android Graphics Project Baseline")]
    public static void RestoreAndroidGraphicsProjectBaseline()
    {
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(
            BuildTarget.Android,
            new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, true);
        PlayerSettings.colorSpace = ColorSpace.Linear;
        AssetDatabase.SaveAssets();
        Debug.Log(
            "Restored Android Auto Graphics API with Vulkan/OpenGLES3 baseline and Linear color space. " +
            "OpenGLES2 remains isolated to the temporary shader probe.");
    }

    private static void CopyAndRenameShader(
        string sourcePath,
        string destinationPath,
        string oldDeclaration,
        string newDeclaration)
    {
        string source = File.ReadAllText(Path.Combine(Directory.GetCurrentDirectory(), sourcePath));
        if (source.IndexOf(oldDeclaration, StringComparison.Ordinal) < 0)
            throw new InvalidOperationException("Shader declaration was not found in " + sourcePath);

        source = source.Replace(oldDeclaration, newDeclaration);
        File.WriteAllText(
            Path.Combine(Directory.GetCurrentDirectory(), destinationPath),
            source,
            new System.Text.UTF8Encoding(false));
    }

    private static void CopyProbeTexture()
    {
        string[] textureGuids = AssetDatabase.FindAssets(
            "t:Texture2D",
            new[] { "Assets/Texture2D" });
        if (textureGuids.Length == 0)
            throw new InvalidOperationException("No Texture2D assets were found for the GLES2 probe sprite.");

        string sourcePath = AssetDatabase.GUIDToAssetPath(textureGuids[0]);
        File.Copy(
            Path.Combine(Directory.GetCurrentDirectory(), sourcePath),
            Path.Combine(Directory.GetCurrentDirectory(), SpriteTexturePath),
            true);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        TextureImporter importer = AssetImporter.GetAtPath(SpriteTexturePath) as TextureImporter;
        if (importer == null)
            throw new InvalidOperationException("Probe texture importer was not available.");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.SaveAndReimport();
    }

    private static void CopyProbeInclude(string sourcePath, string destinationPath)
    {
        string source = Path.Combine(Directory.GetCurrentDirectory(), sourcePath);
        string destination = Path.Combine(Directory.GetCurrentDirectory(), destinationPath);
        if (!File.Exists(source))
            throw new FileNotFoundException("Required shader include was not found.", source);
        if (File.Exists(destination))
            throw new InvalidOperationException("Refusing to overwrite probe include: " + destination);
        File.Copy(source, destination, false);
    }

    private static Material CreateProbeMaterial(
        Shader shader,
        string sourceMaterialPath,
        string destinationPath)
    {
        Material source = AssetDatabase.LoadAssetAtPath<Material>(sourceMaterialPath);
        if (source == null)
            throw new InvalidOperationException("Source material was not found: " + sourceMaterialPath);

        var material = new Material(shader);
        material.CopyPropertiesFromMaterial(source);
        material.shader = shader;
        AssetDatabase.CreateAsset(material, destinationPath);
        return material;
    }

    private static Scene CreateProbeScene(
        Sprite sprite,
        Material litMaterial,
        Material causticMaterial,
        Material myBaseMaterial,
        Material litBaseMaterial,
        Material gameUnitMaterial,
        Material tmpSdfMaterial,
        Material tmpSdfOutlineMaterial,
        Material tmpSdfUnderlayMaterial,
        Material tmpSdfUnderlayInnerMaterial,
        TMP_SpriteAsset tmpSpriteAsset)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        bool hasSavedActiveScene = activeScene.IsValid() &&
                                   activeScene.isLoaded &&
                                   !string.IsNullOrEmpty(activeScene.path);
        if (!hasSavedActiveScene && activeScene.IsValid() && activeScene.isDirty)
        {
            throw new InvalidOperationException(
                "Save the current untitled scene before running the GLES2 probe; the probe will not discard unsaved scene changes.");
        }

        // Unity cannot create an additive scene while the only open scene is
        // the unsaved default scene used by batchmode. In that case it is safe
        // to replace the empty scene; otherwise preserve the user's saved
        // scene additively and restore it in Run's finally block.
        NewSceneMode mode = hasSavedActiveScene
            ? NewSceneMode.Additive
            : NewSceneMode.Single;
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, mode);
        try
        {
            SceneManager.SetActiveScene(scene);
            var cameraObject = new GameObject("GLES2 Probe Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 4f;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            UniversalAdditionalCameraData cameraData =
                cameraObject.AddComponent<UniversalAdditionalCameraData>();
            var serializedCamera = new SerializedObject(cameraData);
            serializedCamera.FindProperty("m_RendererIndex").intValue = 1;
            serializedCamera.ApplyModifiedPropertiesWithoutUndo();

            var lightObject = new GameObject("GLES2 Probe Global Light");
            Light2D globalLight = lightObject.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.blendStyleIndex = 0;
            globalLight.intensity = 1f;

            CreateSpriteObject("LitPlantShader2", new Vector3(-4f, 0f, 0f), sprite, litMaterial);
            CreateSpriteObject("CausticEffect", new Vector3(-2f, 0f, 0f), sprite, causticMaterial);
            CreateSpriteObject("MyBaseShader", new Vector3(0f, 0f, 0f), sprite, myBaseMaterial);
            CreateSpriteObject("LitBaseShader", new Vector3(2f, 0f, 0f), sprite, litBaseMaterial);
            CreateSpriteObject("GameUnitShader", new Vector3(4f, 0f, 0f), sprite, gameUnitMaterial);

            var canvasObject = new GameObject(
                "TMP GLES2 Probe Canvas",
                typeof(RectTransform),
                typeof(Canvas));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/Resources/fonts & materials/LiberationSans SDF.asset");
            if (font == null)
                throw new InvalidOperationException("TMP LiberationSans SDF font asset was not found.");

            var clipPanel = new GameObject(
                "TMP GLES2 Probe RectMask Panel",
                typeof(RectTransform),
                typeof(RectMask2D));
            clipPanel.transform.SetParent(canvas.transform, false);
            RectTransform clipRect = clipPanel.GetComponent<RectTransform>();
            clipRect.sizeDelta = new Vector2(900f, 140f);
            clipRect.anchoredPosition = new Vector2(0f, 220f);
            CreateProbeText(
                clipPanel.transform, "TMP SDF + Sprite + RectMask", font,
                tmpSdfMaterial, tmpSpriteAsset, "TMP GLES2 SDF <sprite=0>");

            var alphaMaskPanel = new GameObject(
                "TMP GLES2 Probe AlphaMask Panel",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Mask));
            alphaMaskPanel.transform.SetParent(canvas.transform, false);
            RectTransform alphaMaskRect = alphaMaskPanel.GetComponent<RectTransform>();
            alphaMaskRect.sizeDelta = new Vector2(900f, 140f);
            alphaMaskRect.anchoredPosition = new Vector2(0f, 40f);
            alphaMaskPanel.GetComponent<Image>().color = Color.white;
            alphaMaskPanel.GetComponent<Mask>().showMaskGraphic = false;
            CreateProbeText(
                alphaMaskPanel.transform, "TMP SDF Outline + AlphaMask", font,
                tmpSdfOutlineMaterial, null, "TMP GLES2 OUTLINE_ON");

            CreateProbeText(
                canvas.transform, "TMP SDF Underlay", font,
                tmpSdfUnderlayMaterial, null, "TMP GLES2 UNDERLAY_ON");
            CreateProbeText(
                canvas.transform, "TMP SDF Underlay Inner", font,
                tmpSdfUnderlayInnerMaterial, null, "TMP GLES2 UNDERLAY_INNER");

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Could not save the temporary GLES2 probe scene.");
            return scene;
        }
        catch
        {
            if (scene.IsValid() && scene.isLoaded)
            {
                if (SceneManager.sceneCount > 1)
                    EditorSceneManager.CloseScene(scene, true);
                else
                    EditorSceneManager.OpenScene(
                        "Assets/Scenes/Boot.unity",
                        OpenSceneMode.Single);
            }
            throw;
        }
    }

    private static TextMeshProUGUI CreateProbeText(
        Transform parent,
        string name,
        TMP_FontAsset font,
        Material material,
        TMP_SpriteAsset spriteAsset,
        string content)
    {
        var textObject = new GameObject(
            name,
            typeof(RectTransform),
            typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.sizeDelta = new Vector2(880f, 120f);
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSharedMaterial = material;
        text.spriteAsset = spriteAsset;
        text.fontSize = 42f;
        text.maskable = true;
        text.text = content;
        text.ForceMeshUpdate();
        return text;
    }

    private static void CreateSpriteObject(
        string name,
        Vector3 position,
        Sprite sprite,
        Material material)
    {
        var gameObject = new GameObject(name);
        gameObject.transform.position = position;
        SpriteRenderer renderer = gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = material;
    }
}
