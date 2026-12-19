using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pavo.EditorAudit
{
    public static class SeedCChangePagePresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string ControllerGuid = "392a8d063293ee1285092bd0d9508bbb";
        private const string AdapterGuid = "74c5503356724f32a464cc6ee7b4a1f6";

        private struct SceneBinding
        {
            public readonly long GameObjectId;
            public readonly long ControllerId;
            public readonly long AdapterId;
            public readonly int ButtonType;
            public readonly long OwnerTransformId;
            public readonly long LightTransformId;
            public readonly long LightGameObjectId;
            public readonly long LightImageId;

            public SceneBinding(long gameObjectId, long controllerId, long adapterId, int buttonType,
                long ownerTransformId, long lightTransformId, long lightGameObjectId, long lightImageId)
            {
                GameObjectId = gameObjectId;
                ControllerId = controllerId;
                AdapterId = adapterId;
                ButtonType = buttonType;
                OwnerTransformId = ownerTransformId;
                LightTransformId = lightTransformId;
                LightGameObjectId = lightGameObjectId;
                LightImageId = lightImageId;
            }
        }

        private static readonly SceneBinding[] SceneBindings =
        {
            new SceneBinding(55, 4926, 196579883, 1, 3883, 4075, 354, 4076),
            new SceneBinding(391, 5233, 196579884, 4, 4097, 4252, 615, 1205973256),
            new SceneBinding(410, 5252, 196579885, 3, 4114, 4664, 1218, 4667),
            new SceneBinding(413, 5256, 196579886, 2, 4117, 4259, 624, 777725841),
            new SceneBinding(784, 5637, 196579887, 1, 4368, 4038, 296, 4043),
            new SceneBinding(1206, 6044, 196579888, 4, 4656, 4388, 810, 50094361),
            new SceneBinding(1305, 6127, 196579889, 2, 4719, 4384, 804, 4389),
            new SceneBinding(1475, 6303, 196579890, 3, 4834, 4352, 759, 672094692)
        };

        [MenuItem("Tools/PvZ/Validate SeedCChangePage presentation view port")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
        }

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();
            ValidateCompatibilityFixture();
            ValidateSceneRoundTrip();
            ValidateSavedYaml();
            Debug.Log("[SeedCChangePagePresentationMigration] PASS: all eight GameplayUI page controls preserve BtnType and EventSystem behavior while their Light Image visibility is owned by one same-object view adapter.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            if (typeof(SeedCChangePage).GetField("LightImage", flags) != null)
                throw new InvalidOperationException("SeedCChangePage still owns its Light Image reference.");

            FieldInfo viewField = typeof(SeedCChangePage).GetField("view", flags);
            if (viewField == null || viewField.FieldType != typeof(ISeedCChangePageView) || !viewField.IsNotSerialized ||
                !typeof(ISeedCChangePageView).IsAssignableFrom(typeof(SeedCChangePageViewAdapter)))
                throw new InvalidOperationException("SeedCChangePage must resolve a non-serialized same-object ISeedCChangePageView provider.");

            if (typeof(SeedCChangePage).GetField("BtnType", flags)?.FieldType != typeof(int) ||
                !typeof(IPointerEnterHandler).IsAssignableFrom(typeof(SeedCChangePage)) ||
                !typeof(IPointerExitHandler).IsAssignableFrom(typeof(SeedCChangePage)) ||
                !typeof(IPointerClickHandler).IsAssignableFrom(typeof(SeedCChangePage)) ||
                typeof(SeedCChangePage).GetMethod("OnPointerEnter", flags) == null ||
                typeof(SeedCChangePage).GetMethod("OnPointerExit", flags) == null ||
                typeof(SeedCChangePage).GetMethod("OnPointerClick", flags) == null)
                throw new InvalidOperationException("SeedCChangePage EventSystem callback or BtnType compatibility API changed.");

            if (typeof(SeedCChangePageViewAdapter).GetMethod("Awake", flags) != null ||
                typeof(SeedCChangePageViewAdapter).GetMethod("Start", flags) != null ||
                typeof(SeedCChangePageViewAdapter).GetMethod("OnEnable", flags) != null ||
                typeof(SeedCChangePageViewAdapter).GetMethod("OnDisable", flags) != null)
                throw new InvalidOperationException("SeedCChangePageViewAdapter must remain lifecycle-free.");
        }

        private static void ValidateCompatibilityFixture()
        {
            GameObject owner = new GameObject("SeedCChangePage view fixture", typeof(RectTransform));
            owner.SetActive(false);
            GameObject lightObject = new GameObject("Light", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            lightObject.transform.SetParent(owner.transform, false);

            GameObject missingLightOwner = new GameObject("SeedCChangePage missing Light fixture", typeof(RectTransform));
            missingLightOwner.SetActive(false);
            try
            {
                SeedCChangePageViewAdapter adapter = owner.AddComponent<SeedCChangePageViewAdapter>();
                SeedCChangePage controller = owner.AddComponent<SeedCChangePage>();
                Image lightImage = lightObject.GetComponent<Image>();
                if (adapter.GetType().GetProperty("LightImage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) == null)
                    throw new InvalidOperationException("SeedCChangePage adapter must retain a lazy Light Image binding.");

                MethodInfo awake = typeof(SeedCChangePage).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
                if (awake == null)
                    throw new InvalidOperationException("SeedCChangePage Awake callback is missing.");
                awake.Invoke(controller, null);
                if (lightImage.transform.localScale != Vector3.zero)
                    throw new InvalidOperationException("SeedCChangePage Awake must hide the Light Image.");

                controller.OnPointerEnter(null);
                if (lightImage.transform.localScale != Vector3.one)
                    throw new InvalidOperationException("SeedCChangePage pointer enter must show the Light Image.");

                controller.OnPointerExit(null);
                if (lightImage.transform.localScale != Vector3.zero)
                    throw new InvalidOperationException("SeedCChangePage pointer exit must hide the Light Image.");

                SeedCChangePageViewAdapter missingAdapter = missingLightOwner.AddComponent<SeedCChangePageViewAdapter>();
                bool missingLightFailedFast = false;
                try
                {
                    missingAdapter.SetLightVisible(false);
                }
                catch (MissingComponentException)
                {
                    missingLightFailedFast = true;
                }
                if (!missingLightFailedFast)
                    throw new InvalidOperationException("SeedCChangePage adapter must fail fast when the direct Light child is missing.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(owner);
                UnityEngine.Object.DestroyImmediate(missingLightOwner);
            }
        }

        private static void ValidateSceneRoundTrip()
        {
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved changes; refusing to close it for SeedCChangePage validation.");

            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            Scene anchor = default(Scene);
            try
            {
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("SeedCChangePage validation must not modify GameplayUI.");

                if (SceneManager.sceneCount <= 1)
                    anchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before SeedCChangePage saved-YAML reopen validation.");

                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("SeedCChangePage saved-scene validation dirtied GameplayUI.");
            }
            finally
            {
                if (!wasLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
                if (anchor.IsValid() && anchor.isLoaded)
                    EditorSceneManager.CloseScene(anchor, true);
                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                    EditorSceneManager.SetActiveScene(previousActiveScene);
                else if (wasLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.SetActiveScene(scene);
            }
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not opened for SeedCChangePage validation.");

            SeedCChangePage[] controllers = FindAllControllers(scene);
            if (controllers.Length != SceneBindings.Length)
                throw new InvalidOperationException("GameplayUI must retain exactly eight SeedCChangePage controls.");

            for (int i = 0; i < SceneBindings.Length; i++)
            {
                SceneBinding binding = SceneBindings[i];
                SeedCChangePage controller = FindController(scene, binding.ControllerId);
                if (controller == null || LocalSceneId(controller.gameObject) != binding.GameObjectId ||
                    LocalSceneId(controller) != binding.ControllerId || controller.BtnType != binding.ButtonType)
                    throw new InvalidOperationException("SeedCChangePage owner, component or BtnType changed: " + binding.ControllerId);

                SeedCChangePageViewAdapter[] adapters = controller.GetComponents<SeedCChangePageViewAdapter>();
                Transform light = controller.transform.Find("Light");
                if (adapters.Length != 1 || LocalSceneId(adapters[0]) != binding.AdapterId ||
                    adapters[0].gameObject != controller.gameObject || light == null ||
                    LocalSceneId(controller.transform) != binding.OwnerTransformId ||
                    LocalSceneId(light) != binding.LightTransformId ||
                    LocalSceneId(light.gameObject) != binding.LightGameObjectId ||
                    adapters[0].LightImage != light.GetComponent<Image>() ||
                    LocalSceneId(adapters[0].LightImage) != binding.LightImageId)
                    throw new InvalidOperationException("SeedCChangePage adapter lost its original Light Image target: " + binding.ControllerId);

                SerializedObject serialized = new SerializedObject(controller);
                SerializedProperty buttonType = serialized.FindProperty("BtnType");
                if (buttonType == null || buttonType.intValue != binding.ButtonType || serialized.FindProperty("LightImage") != null)
                    throw new InvalidOperationException("SeedCChangePage serialized BtnType or view ownership changed: " + binding.ControllerId);
            }
        }

        private static void ValidateSavedYaml()
        {
            string yaml = File.ReadAllText(ScenePath);
            for (int i = 0; i < SceneBindings.Length; i++)
            {
                SceneBinding binding = SceneBindings[i];
                string owner = FindYamlBlock(yaml, 1, binding.GameObjectId);
                string controller = FindYamlBlock(yaml, 114, binding.ControllerId);
                string adapter = FindYamlBlock(yaml, 114, binding.AdapterId);
                string ownerTransform = FindYamlBlock(yaml, 224, binding.OwnerTransformId);
                string lightTransform = FindYamlBlock(yaml, 224, binding.LightTransformId);
                string light = FindYamlBlock(yaml, 1, binding.LightGameObjectId);
                string image = FindYamlBlock(yaml, 114, binding.LightImageId);

                if (!owner.Contains("- component: {fileID: " + binding.AdapterId + "}") ||
                    !controller.Contains("guid: " + ControllerGuid) ||
                    !controller.Contains("BtnType: " + binding.ButtonType) ||
                    controller.Contains("LightImage:") ||
                    !adapter.Contains("guid: " + AdapterGuid) ||
                    !ownerTransform.Contains("- {fileID: " + binding.LightTransformId + "}") ||
                    !lightTransform.Contains("m_GameObject: {fileID: " + binding.LightGameObjectId + "}") ||
                    !light.Contains("m_Name: Light") ||
                    !light.Contains("- component: {fileID: " + binding.LightImageId + "}") ||
                    !image.Contains("m_GameObject: {fileID: " + binding.LightGameObjectId + "}"))
                    throw new InvalidOperationException("Saved GameplayUI has stale SeedCChangePage view data for component " + binding.ControllerId);
            }
        }

        private static SeedCChangePage[] FindAllControllers(Scene scene)
        {
            List<SeedCChangePage> result = new List<SeedCChangePage>();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                result.AddRange(roots[i].GetComponentsInChildren<SeedCChangePage>(true));
            return result.ToArray();
        }

        private static SeedCChangePage FindController(Scene scene, long fileId)
        {
            SeedCChangePage[] controllers = FindAllControllers(scene);
            for (int i = 0; i < controllers.Length; i++)
                if (LocalSceneId(controllers[i]) == fileId)
                    return controllers[i];
            return null;
        }

        private static long LocalSceneId(UnityEngine.Object target)
        {
            string[] parts = GlobalObjectId.GetGlobalObjectIdSlow(target).ToString().Split('-');
            if (parts.Length < 3 || !long.TryParse(parts[parts.Length - 2], out long id))
                throw new InvalidOperationException("Could not resolve stable scene fileID for " + target.name + ".");
            return id;
        }

        private static string FindYamlBlock(string yaml, int classId, long fileId)
        {
            Match match = Regex.Match(yaml, @"(?ms)^--- !u!" + classId + @" &" + fileId + @"\r?\n.*?(?=^--- !u!|\z)");
            if (!match.Success)
                throw new InvalidOperationException("Could not find YAML block " + classId + "/" + fileId + ".");
            return match.Value;
        }
    }
}
