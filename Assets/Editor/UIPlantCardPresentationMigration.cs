using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pavo.EditorAudit
{
    public static class UIPlantCardPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string PrefabPath = "Assets/GameObject/UICard.prefab";
        private const string AdapterGuid = "a89daeb462fe41b685a31050c2d41957";

        private struct SceneBinding
        {
            public readonly long GameObjectId;
            public readonly long ControllerId;
            public readonly long AdapterId;
            public readonly long OwnerSeedBankId;

            public SceneBinding(long gameObjectId, long controllerId, long adapterId, long ownerSeedBankId)
            {
                GameObjectId = gameObjectId;
                ControllerId = controllerId;
                AdapterId = adapterId;
                OwnerSeedBankId = ownerSeedBankId;
            }
        }

        private static readonly SceneBinding[] SceneBindings =
        {
            new SceneBinding(1504, 6318, 196579879, 5841),
            new SceneBinding(1508, 6322, 196579880, 953539086),
            new SceneBinding(1511, 6326, 196579881, 71418995),
            new SceneBinding(1513, 6330, 196579882, 1341827512)
        };

        [MenuItem("Tools/PvZ/Validate UIPlantCard presentation view port")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
            Debug.Log("[UIPlantCardPresentationMigration] PASS: UICard and all four scene cards resolve the original Image, mask and sun text through same-object view adapters; state styling and saved-scene bindings are preserved.");
        }

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();
            ValidateCompatibilityFixture();
            ValidatePrefab();
            ValidateSceneRoundTrip();
            ValidateSavedYaml();
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (string field in new[] { "maskImg", "image", "WantSunText" })
            {
                if (typeof(UIPlantCard).GetField(field, flags) != null)
                    throw new InvalidOperationException("UIPlantCard still owns serialized view field " + field + ".");
            }

            FieldInfo viewField = typeof(UIPlantCard).GetField("view", flags);
            if (viewField == null || viewField.FieldType != typeof(IUIPlantCardView) || !viewField.IsNotSerialized ||
                !typeof(IUIPlantCardView).IsAssignableFrom(typeof(UIPlantCardViewAdapter)))
                throw new InvalidOperationException("UIPlantCard must resolve one non-serialized IUIPlantCardView provider.");

            if (typeof(UIPlantCardViewAdapter).GetMethod("Awake", flags) != null ||
                typeof(UIPlantCardViewAdapter).GetMethod("Start", flags) != null ||
                typeof(UIPlantCardViewAdapter).GetMethod("OnEnable", flags) != null ||
                typeof(UIPlantCardViewAdapter).GetMethod("OnDisable", flags) != null)
                throw new InvalidOperationException("UIPlantCardViewAdapter must remain lifecycle-free.");

            if (typeof(UIPlantCard).GetProperty("CardState", flags)?.PropertyType != typeof(CardState) ||
                typeof(UIPlantCard).GetMethod("CDEnter", flags) == null ||
                typeof(UIPlantCard).GetMethod("AddChoose", flags) == null ||
                typeof(UIPlantCard).GetMethod("ClearChoose", flags, null, Type.EmptyTypes, null) == null)
                throw new InvalidOperationException("UIPlantCard state, cooldown and chooser compatibility API changed.");
        }

        private static void ValidateCompatibilityFixture()
        {
            GameObject owner = new GameObject("UIPlantCard view fixture", typeof(RectTransform));
            owner.SetActive(false);
            Image cardImage = owner.AddComponent<Image>();
            GameObject maskObject = new GameObject("mask", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            GameObject textObject = new GameObject("CardSunNumText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            maskObject.transform.SetParent(owner.transform, false);
            textObject.transform.SetParent(owner.transform, false);

            GameObject missingOwner = new GameObject("UIPlantCard missing view fixture");
            missingOwner.SetActive(false);
            Texture2D originalTexture = new Texture2D(1, 1);
            Texture2D replacementTexture = new Texture2D(1, 1);
            Sprite originalSprite = Sprite.Create(originalTexture, new Rect(0, 0, 1, 1), Vector2.one * 0.5f);
            Sprite replacementSprite = Sprite.Create(replacementTexture, new Rect(0, 0, 1, 1), Vector2.one * 0.5f);
            Material sharedMaterial = null;
            Material clonedCardMaterial = null;
            Material clonedMaskMaterial = null;

            try
            {
                UIPlantCardViewAdapter adapter = owner.AddComponent<UIPlantCardViewAdapter>();
                UIPlantCard controller = owner.AddComponent<UIPlantCard>();
                Image maskImage = maskObject.GetComponent<Image>();
                Text wantSunText = textObject.GetComponent<Text>();

                if (adapter.Image != cardImage || adapter.MaskImage != maskImage || adapter.WantSunText != wantSunText)
                    throw new InvalidOperationException("UIPlantCard adapter did not lazily resolve the original root Image, mask Image and sun Text.");

                cardImage.sprite = originalSprite;
                adapter.CaptureOriginalSprite();
                adapter.SetCardSprite(replacementSprite);
                adapter.RestoreOriginalSprite();
                if (cardImage.sprite != originalSprite || maskImage.sprite != originalSprite)
                    throw new InvalidOperationException("UIPlantCard view did not restore the original sprite on both Images.");

                adapter.SetWantSunText("175");
                if (wantSunText.text != "175")
                    throw new InvalidOperationException("UIPlantCard view did not update the original sun cost Text.");

                adapter.SetCooldownFill(0.65f);
                adapter.ReduceCooldownFill(0.15f);
                if (Mathf.Abs(maskImage.fillAmount - 0.5f) > 0.0001f)
                    throw new InvalidOperationException("UIPlantCard cooldown fill behavior changed.");

                maskImage.fillAmount = 0.65f;
                cardImage.color = Color.red;
                controller.CardState = CardState.NotCD;
                if (controller.CardState != CardState.NotCD || cardImage.color != new Color(0.75f, 0.75f, 0.75f) ||
                    Mathf.Abs(maskImage.fillAmount - 0.65f) > 0.0001f)
                    throw new InvalidOperationException("UIPlantCard NotCD state styling changed.");

                controller.CardState = CardState.NotSun;
                if (cardImage.color != new Color(0.75f, 0.75f, 0.75f) || maskImage.fillAmount != 0f)
                    throw new InvalidOperationException("UIPlantCard NotSun state styling changed.");

                maskImage.fillAmount = 0.4f;
                controller.CardState = CardState.NotAll;
                if (cardImage.color != new Color(0.5f, 0.5f, 0.5f) || Mathf.Abs(maskImage.fillAmount - 0.4f) > 0.0001f)
                    throw new InvalidOperationException("UIPlantCard NotAll state styling changed.");

                controller.CardState = CardState.CanPlace;
                if (cardImage.color != Color.white || maskImage.fillAmount != 0f)
                    throw new InvalidOperationException("UIPlantCard CanPlace state styling changed.");

                Shader uiShader = Shader.Find("UI/Default");
                if (uiShader != null)
                {
                    sharedMaterial = new Material(uiShader);
                    cardImage.material = sharedMaterial;
                    maskImage.material = sharedMaterial;
                    adapter.InitializeMaterials();
                    clonedCardMaterial = cardImage.material;
                    clonedMaskMaterial = maskImage.material;
                    if (clonedCardMaterial == sharedMaterial || clonedMaskMaterial == sharedMaterial ||
                        clonedCardMaterial == clonedMaskMaterial)
                        throw new InvalidOperationException("UIPlantCard must keep independent cloned materials for the card and mask.");
                }

                UIPlantCard missingController = missingOwner.AddComponent<UIPlantCard>();
                missingController.CardState = CardState.NotCD;
                if (missingController.CardState != CardState.CanPlace)
                    throw new InvalidOperationException("UIPlantCard must preserve its no-view fail-closed state behavior.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(owner);
                UnityEngine.Object.DestroyImmediate(missingOwner);
                if (clonedCardMaterial != null && clonedCardMaterial != sharedMaterial)
                    UnityEngine.Object.DestroyImmediate(clonedCardMaterial);
                if (clonedMaskMaterial != null && clonedMaskMaterial != sharedMaterial && clonedMaskMaterial != clonedCardMaterial)
                    UnityEngine.Object.DestroyImmediate(clonedMaskMaterial);
                if (sharedMaterial != null)
                    UnityEngine.Object.DestroyImmediate(sharedMaterial);
                UnityEngine.Object.DestroyImmediate(originalSprite);
                UnityEngine.Object.DestroyImmediate(replacementSprite);
                UnityEngine.Object.DestroyImmediate(originalTexture);
                UnityEngine.Object.DestroyImmediate(replacementTexture);
            }
        }

        private static void ValidatePrefab()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
                throw new InvalidOperationException("UICard prefab is missing.");

            UIPlantCard controller = prefab.GetComponent<UIPlantCard>();
            UIPlantCardViewAdapter[] adapters = prefab.GetComponents<UIPlantCardViewAdapter>();
            Transform mask = prefab.transform.Find("mask");
            Transform text = prefab.transform.Find("CardSunNumText");
            if (LocalAssetId(prefab) != 1709254077376921 || controller == null || LocalAssetId(controller) != 114099118695303065 ||
                adapters.Length != 1 || LocalAssetId(adapters[0]) != 196579883 ||
                adapters[0].Image != prefab.GetComponent<Image>() || mask == null || adapters[0].MaskImage != mask.GetComponent<Image>() ||
                text == null || adapters[0].WantSunText != text.GetComponent<Text>())
                throw new InvalidOperationException("UICard prefab must preserve its original controller and visual targets with one same-object adapter.");
        }

        private static void ValidateSceneRoundTrip()
        {
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved changes; refusing to close it for UIPlantCard validation.");

            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            Scene anchor = default(Scene);
            try
            {
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("UIPlantCard validation must not modify GameplayUI.");

                if (SceneManager.sceneCount <= 1)
                    anchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before UIPlantCard saved-YAML reopen validation.");

                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("UIPlantCard saved-scene validation dirtied GameplayUI.");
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
                throw new InvalidOperationException("GameplayUI was not opened for UIPlantCard validation.");

            UIPlantCard[] controllers = FindAllControllers(scene);
            if (controllers.Length != SceneBindings.Length)
                throw new InvalidOperationException("GameplayUI must retain exactly four direct UIPlantCard instances.");

            for (int i = 0; i < SceneBindings.Length; i++)
            {
                SceneBinding binding = SceneBindings[i];
                UIPlantCard controller = FindController(scene, binding.ControllerId);
                if (controller == null || LocalSceneId(controller.gameObject) != binding.GameObjectId ||
                    LocalSceneId(controller) != binding.ControllerId)
                    throw new InvalidOperationException("UIPlantCard scene owner/controller identity changed: " + binding.ControllerId);

                UIPlantCardViewAdapter[] adapters = controller.GetComponents<UIPlantCardViewAdapter>();
                Transform mask = controller.transform.Find("mask");
                Transform text = controller.transform.Find("CardSunNumText");
                if (adapters.Length != 1 || LocalSceneId(adapters[0]) != binding.AdapterId ||
                    adapters[0].gameObject != controller.gameObject || adapters[0].Image != controller.GetComponent<Image>() ||
                    mask == null || adapters[0].MaskImage != mask.GetComponent<Image>() ||
                    text == null || adapters[0].WantSunText != text.GetComponent<Text>())
                    throw new InvalidOperationException("UIPlantCard adapter lost its original root Image, mask or sun Text target: " + binding.ControllerId);

                SerializedObject serialized = new SerializedObject(controller);
                foreach (string legacyField in new[] { "maskImg", "image", "WantSunText" })
                {
                    if (serialized.FindProperty(legacyField) != null)
                        throw new InvalidOperationException("UIPlantCard still serializes legacy view field " + legacyField + ".");
                }

                SerializedProperty owner = serialized.FindProperty("ownerSeedBank");
                if (owner == null || owner.objectReferenceValue == null || LocalSceneId(owner.objectReferenceValue) != binding.OwnerSeedBankId)
                    throw new InvalidOperationException("UIPlantCard ownerSeedBank binding changed for controller " + binding.ControllerId);
            }
        }

        private static void ValidateSavedYaml()
        {
            string sceneYaml = File.ReadAllText(ScenePath);
            for (int i = 0; i < SceneBindings.Length; i++)
            {
                string controller = FindYamlBlock(sceneYaml, 114, SceneBindings[i].ControllerId);
                string adapter = FindYamlBlock(sceneYaml, 114, SceneBindings[i].AdapterId);
                if (ContainsLegacyViewField(controller) || !adapter.Contains("guid: " + AdapterGuid))
                    throw new InvalidOperationException("Saved GameplayUI has stale UIPlantCard view fields or a missing adapter component.");
            }

            string prefabYaml = File.ReadAllText(PrefabPath);
            string prefabController = FindYamlBlock(prefabYaml, 114, 114099118695303065);
            string prefabAdapter = FindYamlBlock(prefabYaml, 114, 196579883);
            if (ContainsLegacyViewField(prefabController) || !prefabAdapter.Contains("guid: " + AdapterGuid))
                throw new InvalidOperationException("Saved UICard prefab has stale UIPlantCard view fields or a missing adapter component.");
        }

        private static bool ContainsLegacyViewField(string yamlBlock)
        {
            return Regex.IsMatch(yamlBlock, @"(?m)^  (maskImg|image|WantSunText):");
        }

        private static UIPlantCard[] FindAllControllers(Scene scene)
        {
            System.Collections.Generic.List<UIPlantCard> result = new System.Collections.Generic.List<UIPlantCard>();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                result.AddRange(roots[i].GetComponentsInChildren<UIPlantCard>(true));
            return result.ToArray();
        }

        private static UIPlantCard FindController(Scene scene, long fileId)
        {
            UIPlantCard[] controllers = FindAllControllers(scene);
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

        private static long LocalAssetId(UnityEngine.Object target)
        {
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(target, out string guid, out long id))
                throw new InvalidOperationException("Could not resolve stable asset fileID for " + target.name + ".");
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
