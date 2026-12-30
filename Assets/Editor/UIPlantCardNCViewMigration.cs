using System;
using System.Collections.Generic;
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
    public static class UIPlantCardNCViewMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string ControllerGuid = "9b65038fc415d893e0795e6792e1a6ab";
        private const string AdapterGuid = "59b72e7d859f4ed9b39c0e993294d336";
        private const long BaseAdapterFileId = 196580000;
        private const int ExpectedCount = 120;

        private static readonly Dictionary<long, string> ExpectedOwnerSprites = new Dictionary<long, string>
        {
            { 583, "3c2b8ee5fc0293149824d588b03825a4" },
            { 1017, "5a34f962a8e220445beaf62ca494e986" },
            { 1089, "8f0ca6207fff3d547818057a1d60a970" }
        };

        [MenuItem("Tools/PvZ/Validate UIPlantCardNC presentation view port")]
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
            Debug.Log("[UIPlantCardNCViewMigration] PASS: all 120 chooser cards use same-object view adapters; Image/Text fallbacks, OwnerSprite compatibility and gameplay-facing controller APIs are preserved.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            if (typeof(UIPlantCardNC).GetField("cardImage", flags) != null ||
                typeof(UIPlantCardNC).GetField("needText", flags) != null)
                throw new InvalidOperationException("UIPlantCardNC still owns serialized Image/Text references.");

            FieldInfo viewField = typeof(UIPlantCardNC).GetField("view", flags);
            if (viewField == null || viewField.FieldType != typeof(IUIPlantCardNCView) || !viewField.IsNotSerialized ||
                !typeof(IUIPlantCardNCView).IsAssignableFrom(typeof(UIPlantCardNCViewAdapter)) ||
                typeof(UIPlantCardNC).GetMethod("ResolveViewProvider", flags | BindingFlags.Static, null, new[] { typeof(MonoBehaviour[]) }, null) == null)
                throw new InvalidOperationException("UIPlantCardNC must resolve one non-serialized same-object view provider.");

            FieldInfo ownerSprite = typeof(UIPlantCardNC).GetField("OwnerSprite", flags);
            if (ownerSprite == null || ownerSprite.FieldType != typeof(Sprite) || !ownerSprite.IsPublic ||
                typeof(UIPlantCardNC).GetProperty("IsChoosed", flags)?.PropertyType != typeof(bool) ||
                typeof(UIPlantCardNC).GetProperty("IsUnLock", flags)?.PropertyType != typeof(bool) ||
                typeof(UIPlantCardNC).GetMethod("ClickThis", flags, null, new[] { typeof(bool) }, null) == null ||
                typeof(UIPlantCardNC).GetMethod("OnPointerDown", flags) == null ||
                typeof(UIPlantCardNC).GetMethod("BindSeedBankContext", flags) == null ||
                typeof(UIPlantCardNC).GetMethod("UnbindSeedBankContext", flags) == null)
                throw new InvalidOperationException("UIPlantCardNC gameplay-facing API or OwnerSprite compatibility changed.");

            if (typeof(UIPlantCardNCViewAdapter).GetMethod("Awake", flags) != null ||
                typeof(UIPlantCardNCViewAdapter).GetMethod("Start", flags) != null ||
                typeof(UIPlantCardNCViewAdapter).GetMethod("OnEnable", flags) != null ||
                typeof(UIPlantCardNCViewAdapter).GetMethod("OnDisable", flags) != null)
                throw new InvalidOperationException("UIPlantCardNCViewAdapter must remain lifecycle-free.");

        }

        private static void ValidateCompatibilityFixture()
        {
            ISeedBankCardChooserContext previousContext = SeedBankCardChooserContextRegistry.Current;
            LV previousLevel = LV.Instance;
            GameObject levelObject = null;
            Texture2D texture = null;
            Sprite originalSprite = null;
            Texture2D noCardTexture = null;
            Sprite noCardSprite = null;
            GameObject owner = null;
            GameObject needTextObject = null;
            GameObject missingImageOwner = null;
            GameObject missingImageTextObject = null;
            GameObject missingTextOwner = null;
            GameObject missingProviderOwner = null;
            GameObject duplicateProviderOwner = null;

            try
            {
                SeedBankCardChooserContextRegistry.Unregister(previousContext);

                levelObject = new GameObject("UIPlantCardNC LV fixture");
                levelObject.hideFlags = HideFlags.HideAndDontSave;
                levelObject.SetActive(false);
                LV level = levelObject.AddComponent<LV>();
                level.LvSpStates = new List<LVSpState>();
                LV.Instance = level;

                texture = new Texture2D(2, 2);
                originalSprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
                noCardTexture = new Texture2D(2, 2);
                noCardSprite = Sprite.Create(noCardTexture, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
                owner = new GameObject("UIPlantCardNC view fixture", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                needTextObject = new GameObject("NeedText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                missingImageOwner = new GameObject("UIPlantCardNC missing Image fixture", typeof(RectTransform));
                missingTextOwner = new GameObject("UIPlantCardNC missing Text fixture", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                missingProviderOwner = new GameObject("UIPlantCardNC missing view provider fixture", typeof(RectTransform));
                duplicateProviderOwner = new GameObject("UIPlantCardNC duplicate view provider fixture", typeof(RectTransform));
                owner.SetActive(false);
                missingImageOwner.SetActive(false);
                missingTextOwner.SetActive(false);
                missingProviderOwner.SetActive(false);
                duplicateProviderOwner.SetActive(false);
                needTextObject.transform.SetParent(owner.transform, false);
                needTextObject.SetActive(false);

                Image image = owner.GetComponent<Image>();
                image.sprite = originalSprite;
                UIPlantCardNCViewAdapter adapter = owner.AddComponent<UIPlantCardNCViewAdapter>();
                UIPlantCardNC controller = owner.AddComponent<UIPlantCardNC>();
                controller.NeedNum = 42;
                MethodInfo awake = typeof(UIPlantCardNC).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
                if (awake == null)
                    throw new InvalidOperationException("UIPlantCardNC Awake callback is missing.");
                awake.Invoke(controller, null);

                if (controller.OwnerSprite != originalSprite || adapter.CardImage != image ||
                    adapter.NeedText != needTextObject.GetComponent<Text>() || !adapter.HasCardImage || !adapter.HasNeedText)
                    throw new InvalidOperationException("UIPlantCardNC did not capture the original Image and inactive descendant Text targets.");

                UIPlantCardNCViewAdapter duplicateAdapter = duplicateProviderOwner.AddComponent<UIPlantCardNCViewAdapter>();
                ValidateProviderResolutionGuards(adapter, duplicateAdapter);
                controller.BindSeedBankContext(new TestCardContext(noCardSprite));
                controller.IsUnLock = true;
                if (image.sprite != originalSprite || image.color != Color.white || adapter.NeedText.text != "42")
                    throw new InvalidOperationException("UIPlantCardNC ordinary unlocked cost text changed.");

                level.LvSpStates.Add(LVSpState.FreeDay);
                controller.IsUnLock = true;
                if (adapter.NeedText.text != "0")
                    throw new InvalidOperationException("UIPlantCardNC FreeDay cost override changed.");

                controller.IsChoosed = true;
                if (image.color != new Color(0.3f, 0.3f, 0.3f))
                    throw new InvalidOperationException("UIPlantCardNC chosen visual state changed.");

                controller.IsUnLock = false;
                if (controller.IsChoosed || image.color != Color.white || image.sprite != noCardSprite || adapter.NeedText.text != string.Empty)
                    throw new InvalidOperationException("UIPlantCardNC locked visual state changed.");

                UIPlantCardNCViewAdapter missingImageAdapter = missingImageOwner.AddComponent<UIPlantCardNCViewAdapter>();
                UIPlantCardNC missingImageController = missingImageOwner.AddComponent<UIPlantCardNC>();
                missingImageController.OwnerSprite = originalSprite;
                missingImageTextObject = new GameObject("NeedText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                missingImageTextObject.transform.SetParent(missingImageOwner.transform, false);
                Text missingImageText = missingImageTextObject.GetComponent<Text>();
                missingImageText.text = "keep";
                MethodInfo missingImageAwake = typeof(UIPlantCardNC).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
                missingImageAwake.Invoke(missingImageController, null);
                missingImageController.IsChoosed = true;
                missingImageController.IsUnLock = false;
                if (missingImageController.OwnerSprite != originalSprite || missingImageController.IsUnLock ||
                    !missingImageController.IsChoosed || missingImageAdapter.HasCardImage || missingImageText.text != "keep")
                    throw new InvalidOperationException("UIPlantCardNC missing-Image null-guard behavior changed.");

                UIPlantCardNCViewAdapter missingTextAdapter = missingTextOwner.AddComponent<UIPlantCardNCViewAdapter>();
                UIPlantCardNC missingTextController = missingTextOwner.AddComponent<UIPlantCardNC>();
                MethodInfo missingTextAwake = typeof(UIPlantCardNC).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
                missingTextAwake.Invoke(missingTextController, null);
                missingTextController.NeedNum = 42;
                missingTextController.IsUnLock = true;
                if (!missingTextAdapter.HasCardImage || missingTextAdapter.HasNeedText || missingTextController.OwnerSprite != missingTextOwner.GetComponent<Image>().sprite)
                    throw new InvalidOperationException("UIPlantCardNC missing-Text null-guard behavior changed.");

                UIPlantCardNC missingProviderController = missingProviderOwner.AddComponent<UIPlantCardNC>();
                try
                {
                    awake.Invoke(missingProviderController, null);
                    throw new InvalidOperationException("UIPlantCardNC accepted a missing view provider.");
                }
                catch (TargetInvocationException exception) when (exception.InnerException is MissingComponentException)
                {
                }
            }
            finally
            {
                LV.Instance = previousLevel == null ? null : previousLevel;
                SeedBankCardChooserContextRegistry.Unregister(SeedBankCardChooserContextRegistry.Current);
                if (previousContext is UnityEngine.Object previousObject && previousObject == null)
                    previousContext = null;
                if (previousContext != null)
                    SeedBankCardChooserContextRegistry.Register(previousContext);

                DestroyFixtureObject(owner);
                DestroyFixtureObject(missingImageOwner);
                DestroyFixtureObject(missingTextOwner);
                DestroyFixtureObject(missingProviderOwner);
                DestroyFixtureObject(duplicateProviderOwner);
                DestroyFixtureObject(needTextObject);
                DestroyFixtureObject(missingImageTextObject);
                DestroyFixtureObject(originalSprite);
                DestroyFixtureObject(noCardSprite);
                DestroyFixtureObject(texture);
                DestroyFixtureObject(noCardTexture);
                DestroyFixtureObject(levelObject);
            }
        }

        private static void ValidateProviderResolutionGuards(UIPlantCardNCViewAdapter adapter, UIPlantCardNCViewAdapter duplicateAdapter)
        {
            MethodInfo resolver = typeof(UIPlantCardNC).GetMethod(
                "ResolveViewProvider",
                BindingFlags.Static | BindingFlags.NonPublic,
                null,
                new[] { typeof(MonoBehaviour[]) },
                null);
            if (resolver == null)
                throw new InvalidOperationException("UIPlantCardNC view provider resolver is missing.");

            object single = resolver.Invoke(null, new object[] { new MonoBehaviour[] { adapter } });
            if (!ReferenceEquals(single, adapter))
                throw new InvalidOperationException("UIPlantCardNC did not resolve its single view provider.");

            ExpectMissingProviderFailure(resolver, new MonoBehaviour[0], "UIPlantCardNC accepted an empty provider list.");
            ExpectMissingProviderFailure(resolver, new MonoBehaviour[] { adapter, duplicateAdapter }, "UIPlantCardNC accepted duplicate view providers.");
        }

        private static void ExpectMissingProviderFailure(MethodInfo resolver, MonoBehaviour[] components, string failureMessage)
        {
            try
            {
                resolver.Invoke(null, new object[] { components });
            }
            catch (TargetInvocationException exception) when (exception.InnerException is MissingComponentException)
            {
                return;
            }

            throw new InvalidOperationException(failureMessage);
        }

        private static void DestroyFixtureObject(UnityEngine.Object target)
        {
            if (target != null)
                UnityEngine.Object.DestroyImmediate(target);
        }

        private static void ValidateSceneRoundTrip()
        {
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved changes; refusing to close it for UIPlantCardNC validation.");

            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            Scene anchor = default(Scene);
            try
            {
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("UIPlantCardNC validation must not modify GameplayUI.");

                if (SceneManager.sceneCount <= 1)
                    anchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before UIPlantCardNC saved-YAML reopen validation.");

                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("UIPlantCardNC saved-scene validation dirtied GameplayUI.");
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
                throw new InvalidOperationException("GameplayUI was not opened for UIPlantCardNC validation.");

            UIPlantCardNC[] cards = FindAllCards(scene);
            if (cards.Length != ExpectedCount)
                throw new InvalidOperationException("GameplayUI must retain exactly 120 UIPlantCardNC cards.");
            Array.Sort(cards, (left, right) => LocalSceneId(left).CompareTo(LocalSceneId(right)));

            int ownerSpriteCount = 0;
            for (int i = 0; i < cards.Length; i++)
            {
                UIPlantCardNC card = cards[i];
                long gameObjectId = LocalSceneId(card.gameObject);
                long expectedAdapterId = BaseAdapterFileId + i;
                UIPlantCardNCViewAdapter[] adapters = card.GetComponents<UIPlantCardNCViewAdapter>();
                if (adapters.Length != 1 || LocalSceneId(adapters[0]) != expectedAdapterId || adapters[0].gameObject != card.gameObject)
                    throw new InvalidOperationException("UIPlantCardNC adapter identity mismatch at sorted index " + i + ".");

                adapters[0].ResolveTargets();
                Image expectedImage = card.GetComponent<Image>();
                Text expectedText = card.GetComponentInChildren<Text>(true);
                if (expectedImage == null || expectedText == null || adapters[0].CardImage != expectedImage || adapters[0].NeedText != expectedText)
                    throw new InvalidOperationException("UIPlantCardNC adapter changed the original Image/Text fallback targets for GameObject " + gameObjectId + ".");

                SerializedObject serialized = new SerializedObject(card);
                if (serialized.FindProperty("cardImage") != null || serialized.FindProperty("needText") != null || serialized.FindProperty("OwnerSprite") == null)
                    throw new InvalidOperationException("UIPlantCardNC serialized view fields or OwnerSprite compatibility changed for GameObject " + gameObjectId + ".");

                if (card.OwnerSprite != null)
                {
                    ownerSpriteCount++;
                    if (!ExpectedOwnerSprites.TryGetValue(gameObjectId, out string expectedGuid) ||
                        !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(card.OwnerSprite, out string actualGuid, out long localId) ||
                        actualGuid != expectedGuid || localId != 21300000)
                        throw new InvalidOperationException("UIPlantCardNC OwnerSprite reference changed for GameObject " + gameObjectId + ".");
                }
                else if (ExpectedOwnerSprites.ContainsKey(gameObjectId))
                {
                    throw new InvalidOperationException("UIPlantCardNC lost its serialized OwnerSprite reference for GameObject " + gameObjectId + ".");
                }
            }

            if (ownerSpriteCount != ExpectedOwnerSprites.Count)
                throw new InvalidOperationException("UIPlantCardNC serialized OwnerSprite compatibility count changed.");
        }

        private static void ValidateSavedYaml()
        {
            string yaml = File.ReadAllText(ScenePath);
            if (Regex.Matches(yaml, @"(?m)^  m_Script: \{fileID: 11500000, guid: " + AdapterGuid + @",").Count != ExpectedCount)
                throw new InvalidOperationException("Saved GameplayUI YAML must contain exactly 120 UIPlantCardNC view adapters.");
            List<KeyValuePair<long, long>> controllers = new List<KeyValuePair<long, long>>();
            foreach (Match match in Regex.Matches(yaml, @"(?ms)^--- !u!114 &(\d+)\r?\n.*?(?=^--- !u!|\z)"))
            {
                string block = match.Value;
                if (block.IndexOf("guid: " + ControllerGuid, StringComparison.Ordinal) < 0)
                    continue;
                Match gameObject = Regex.Match(block, @"(?m)^  m_GameObject: \{fileID: (\d+)\}");
                if (!gameObject.Success || Regex.IsMatch(block, @"(?m)^  (?:cardImage|needText):"))
                    throw new InvalidOperationException("Saved UIPlantCardNC YAML retains a legacy view field or missing owner.");
                controllers.Add(new KeyValuePair<long, long>(long.Parse(match.Groups[1].Value), long.Parse(gameObject.Groups[1].Value)));
            }

            controllers.Sort((left, right) => left.Key.CompareTo(right.Key));
            if (controllers.Count != ExpectedCount)
                throw new InvalidOperationException("Saved GameplayUI YAML must contain exactly 120 UIPlantCardNC controllers.");

            Dictionary<long, string> ownerSprites = new Dictionary<long, string>();
            for (int i = 0; i < controllers.Count; i++)
            {
                long controllerId = controllers[i].Key;
                long gameObjectId = controllers[i].Value;
                long adapterId = BaseAdapterFileId + i;
                string controller = FindYamlBlock(yaml, 114, controllerId);
                string adapter = FindYamlBlock(yaml, 114, adapterId);
                string owner = FindYamlBlock(yaml, 1, gameObjectId);
                Match ownerSprite = Regex.Match(controller, @"(?m)^  OwnerSprite: \{fileID: 21300000, guid: ([0-9a-f]{32}), type: 2\}");
                if (ownerSprite.Success)
                    ownerSprites[gameObjectId] = ownerSprite.Groups[1].Value;

                if (!adapter.Contains("guid: " + AdapterGuid) ||
                    !adapter.Contains("m_GameObject: {fileID: " + gameObjectId + "}") ||
                    owner.Split(new[] { "  - component: {fileID: " + adapterId + "}" }, StringSplitOptions.None).Length != 2)
                    throw new InvalidOperationException("Saved UIPlantCardNC adapter identity or owner component list changed at index " + i + ".");
            }

            if (ownerSprites.Count != ExpectedOwnerSprites.Count)
                throw new InvalidOperationException("Saved UIPlantCardNC YAML OwnerSprite reference count changed.");
            foreach (KeyValuePair<long, string> expected in ExpectedOwnerSprites)
                if (!ownerSprites.TryGetValue(expected.Key, out string actual) || actual != expected.Value)
                    throw new InvalidOperationException("Saved UIPlantCardNC YAML OwnerSprite reference changed for GameObject " + expected.Key + ".");
        }

        private static UIPlantCardNC[] FindAllCards(Scene scene)
        {
            List<UIPlantCardNC> result = new List<UIPlantCardNC>();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                result.AddRange(roots[i].GetComponentsInChildren<UIPlantCardNC>(true));
            return result.ToArray();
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

        private sealed class TestCardContext : ISeedBankCardChooserContext
        {
            public Sprite NoCardSprite { get; }
            public Vector3 WorldPosition => Vector3.zero;
            public bool IsFull => false;
            public int LastChosenCardId => 1;

            public TestCardContext(Sprite noCardSprite)
            {
                NoCardSprite = noCardSprite;
            }

            public bool ChooseCard(UIPlantCardNC card) => true;
            public UIPlantCardNC GetPlantCardInfo(PlantType plantType) => null;
        }
    }
}
