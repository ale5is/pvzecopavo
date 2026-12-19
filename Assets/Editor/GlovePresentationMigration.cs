using System;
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
    /// <summary>
    /// Validates that Glove retains placement/input behavior while its sprite assets and
    /// runtime cursor child are owned by a same-object view adapter.
    /// </summary>
    public static class GlovePresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private struct SpriteBinding
        {
            public readonly string Property;
            public readonly string AdapterField;
            public readonly string AssetPath;
            public readonly string Guid;

            public SpriteBinding(string property, string adapterField, string assetPath, string guid)
            {
                Property = property;
                AdapterField = adapterField;
                AssetPath = assetPath;
                Guid = guid;
            }
        }

        private static readonly SpriteBinding[] Sprites =
        {
            new SpriteBinding("AllGlove1", "allGlove1", "Assets/Sprite/AllGlove1.asset", "8e6296719e28937479d024da272ca8df"),
            new SpriteBinding("AllGlove2", "allGlove2", "Assets/Sprite/AllGlove2.asset", "5159e29e44d536145b28901ae5a4fe21"),
            new SpriteBinding("PlantGlove1", "plantGlove1", "Assets/Sprite/PlantGlove1.asset", "61670f899e7c4a9438c0d92ec0d19383"),
            new SpriteBinding("PlantGlove2", "plantGlove2", "Assets/Sprite/PlantGlove2.asset", "72d69caa487b0214299bfc41a2cb9cf6"),
            new SpriteBinding("ZombieGlove1", "zombieGlove1", "Assets/Sprite/ZombieGlove1.asset", "11e375039e1d5934fae20cc19c5d9a9c"),
            new SpriteBinding("ZombieGlove2", "zombieGlove2", "Assets/Sprite/ZombieGlove2.asset", "5bccfcdc4beed704ebc4b124135045dc")
        };

        [MenuItem("Tools/PvZ/Validate Glove presentation view port")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
            Debug.Log("[GlovePresentationMigration] PASS: six sprite assets and the cursor child are owned by the same-object view adapter; input/context behavior and exact targets survive saved-scene reopen.");
        }

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();
            ValidateCompatibilityFixture();

            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene temporaryAnchor = default(Scene);

            try
            {
                if (!wasLoaded)
                    scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("Glove presentation validation must not modify GameplayUI.");

                if (SceneManager.sceneCount <= 1)
                    temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before the saved-YAML reopen validation.");

                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                ValidateLoadedScene(scene);
                ValidateSavedYaml();
            }
            finally
            {
                if (!wasLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);

                if (temporaryAnchor.IsValid() && temporaryAnchor.isLoaded)
                    EditorSceneManager.CloseScene(temporaryAnchor, true);

                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                    EditorSceneManager.SetActiveScene(previousActiveScene);
                else if (wasLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.SetActiveScene(scene);
            }
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            for (int i = 0; i < Sprites.Length; i++)
            {
                PropertyInfo property = typeof(Glove).GetProperty(Sprites[i].Property, flags);
                if (property == null || property.PropertyType != typeof(Sprite) || !property.CanRead || !property.CanWrite ||
                    typeof(Glove).GetField(Sprites[i].Property, flags) != null)
                    throw new InvalidOperationException("Glove compatibility property " + Sprites[i].Property + " must remain writable while no longer being serialized on the controller.");
            }

            if (typeof(Glove).GetField("Indicator", flags)?.FieldType != typeof(Transform) ||
                typeof(GloveViewAdapter).GetMethod("Awake", flags) != null ||
                typeof(GloveViewAdapter).GetMethod("OnEnable", flags) != null ||
                typeof(GloveViewAdapter).GetMethod("OnDisable", flags) != null ||
                !typeof(IGloveView).IsAssignableFrom(typeof(GloveViewAdapter)) ||
                !typeof(IPointerClickHandler).IsAssignableFrom(typeof(Glove)) ||
                !typeof(IPointerEnterHandler).IsAssignableFrom(typeof(Glove)) ||
                !typeof(IPointerExitHandler).IsAssignableFrom(typeof(Glove)))
                throw new InvalidOperationException("Glove must retain its Indicator/input contract and use a lifecycle-free same-object view adapter.");

            string controllerSource = File.ReadAllText("Assets/Scripts/05_UI/Glove.cs");
            string adapterSource = File.ReadAllText("Assets/Scripts/05_UI/GloveViewAdapter.cs");
            if (!controllerSource.Contains("GetComponents<MonoBehaviour>()") ||
                controllerSource.Contains("gloveImg") ||
                !controllerSource.Contains("View.GloveImage") ||
                !controllerSource.Contains("IGloveSeedBankContext seedBankContext") ||
                !adapterSource.Contains("transform.Find(\"glove\")"))
                throw new InvalidOperationException("Glove must resolve the cursor and six sprite assets through its adapter while retaining the SeedBank context.");

            for (int i = 0; i < Sprites.Length; i++)
            {
                Sprite asset = AssetDatabase.LoadAssetAtPath<Sprite>(Sprites[i].AssetPath);
                string guid;
                long localId;
                if (asset == null || !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out guid, out localId) ||
                    guid != Sprites[i].Guid || localId != 21300000)
                    throw new InvalidOperationException("Glove sprite asset identity changed: " + Sprites[i].AssetPath);
            }
        }

        private static void ValidateCompatibilityFixture()
        {
            Glove previousInstance = Glove.Instance;
            GameObject owner = new GameObject("Glove view fixture", typeof(RectTransform));
            GameObject imageObject = new GameObject("glove", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageObject.transform.SetParent(owner.transform, false);
            try
            {
                GloveViewAdapter adapter = owner.AddComponent<GloveViewAdapter>();
                Glove controller = owner.AddComponent<Glove>();
                Sprite[] assets = new Sprite[Sprites.Length];
                for (int i = 0; i < Sprites.Length; i++)
                {
                    assets[i] = AssetDatabase.LoadAssetAtPath<Sprite>(Sprites[i].AssetPath);
                    typeof(GloveViewAdapter).GetProperty(Sprites[i].Property,
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.SetValue(adapter, assets[i]);
                    PropertyInfo compatibility = typeof(Glove).GetProperty(Sprites[i].Property,
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (compatibility == null || !ReferenceEquals(compatibility.GetValue(controller), assets[i]))
                        throw new InvalidOperationException("Glove pre-Awake compatibility getter failed for " + Sprites[i].Property + ".");
                }

                PropertyInfo gloveImage = typeof(Glove).GetProperty("GloveImage", BindingFlags.Instance | BindingFlags.NonPublic);
                if (gloveImage == null || !ReferenceEquals(gloveImage.GetValue(controller), imageObject.transform) ||
                    adapter.GloveImage != imageObject.transform || imageObject.GetComponent<Image>() == null)
                    throw new InvalidOperationException("Glove adapter must lazily resolve the original cursor child and its Image.");

                PropertyInfo allGlove1 = typeof(Glove).GetProperty("AllGlove1", BindingFlags.Instance | BindingFlags.Public);
                allGlove1.SetValue(controller, assets[1]);
                if (adapter.AllGlove1 != assets[1])
                    throw new InvalidOperationException("Glove compatibility setter did not update the adapter-owned sprite.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(owner);
                UnityEngine.Object.DestroyImmediate(imageObject);
                Glove.Instance = previousInstance;
            }
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not opened for Glove presentation validation.");

            GameObject canvas = FindRoot(scene, "Canvas");
            if (LocalFileId(canvas) != 914 || !canvas.activeSelf)
                throw new InvalidOperationException("The original active Canvas root identity changed.");

            Transform gloveTransform = canvas.transform.Find("Inicio/Glove");
            if (gloveTransform == null || LocalFileId(gloveTransform.gameObject) != 158 || !gloveTransform.gameObject.activeSelf)
                throw new InvalidOperationException("The original Inicio/Glove GameObject identity or activeSelf state changed.");

            Glove controller = gloveTransform.GetComponent<Glove>();
            GloveViewAdapter adapter = gloveTransform.GetComponent<GloveViewAdapter>();
            Transform imageTransform = gloveTransform.Find("glove");
            Image image = imageTransform != null ? imageTransform.GetComponent<Image>() : null;
            if (controller == null || LocalFileId(controller) != 5019 ||
                adapter == null || LocalFileId(adapter) != 196579876 ||
                !adapter.enabled || adapter.gameObject != controller.gameObject ||
                imageTransform == null || LocalFileId(imageTransform) != 4475 ||
                image == null || LocalFileId(image) != 1760620984 ||
                adapter.GloveImage != imageTransform ||
                controller.Indicator != null)
                throw new InvalidOperationException("Glove view adapter, cursor child, Image or untouched Indicator binding changed.");

            for (int i = 0; i < Sprites.Length; i++)
            {
                Sprite adapterSprite = GetAdapterSprite(adapter, Sprites[i].Property);
                Sprite controllerSprite = GetControllerSprite(controller, Sprites[i].Property);
                if (adapterSprite == null || controllerSprite != adapterSprite ||
                    AssetDatabase.GetAssetPath(adapterSprite) != Sprites[i].AssetPath)
                    throw new InvalidOperationException("Glove sprite binding changed: " + Sprites[i].Property);
            }

            if (canvas.GetComponentsInChildren<Glove>(true).Length != 1 ||
                canvas.GetComponentsInChildren<GloveViewAdapter>(true).Length != 1)
                throw new InvalidOperationException("GameplayUI must contain exactly one Glove controller and one Glove view adapter.");
        }

        private static void ValidateSavedYaml()
        {
            string yaml = File.ReadAllText(ScenePath);
            string controller = FindYamlBlock(yaml, 114, 5019);
            string adapter = FindYamlBlock(yaml, 114, 196579876);
            if (!Regex.IsMatch(controller, @"(?m)^  Indicator: \{fileID: 0\}$"))
                throw new InvalidOperationException("Glove.Indicator must remain untouched.");

            for (int i = 0; i < Sprites.Length; i++)
            {
                if (Regex.IsMatch(controller, @"(?m)^  " + Sprites[i].Property + @":"))
                    throw new InvalidOperationException("Glove still serializes moved sprite field " + Sprites[i].Property + ".");
                if (!Regex.IsMatch(adapter, @"(?m)^  " + Sprites[i].AdapterField + @": \{fileID: 21300000, guid: " + Sprites[i].Guid + @", type: 2\}$"))
                    throw new InvalidOperationException("Saved Glove adapter lost sprite binding " + Sprites[i].Property + ".");
            }
        }

        private static Sprite GetAdapterSprite(GloveViewAdapter adapter, string property)
        {
            return (Sprite)typeof(GloveViewAdapter).GetProperty(property,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(adapter);
        }

        private static Sprite GetControllerSprite(Glove controller, string property)
        {
            return (Sprite)typeof(Glove).GetProperty(property,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(controller);
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            GameObject[] matches = Array.FindAll(scene.GetRootGameObjects(), root => root.name == name);
            if (matches.Length != 1)
                throw new InvalidOperationException("Expected exactly one " + name + " root in " + ScenePath + ".");
            return matches[0];
        }

        private static long LocalFileId(UnityEngine.Object target)
        {
            string globalId = GlobalObjectId.GetGlobalObjectIdSlow(target).ToString();
            string[] parts = globalId.Split('-');
            if (parts.Length < 3 || !long.TryParse(parts[parts.Length - 2], out long fileId))
                throw new InvalidOperationException("Could not resolve a stable scene fileID for " + target.name + ": " + globalId);
            return fileId;
        }

        private static string FindYamlBlock(string yaml, int classId, long fileId)
        {
            Match match = Regex.Match(yaml, @"(?ms)^--- !u!" + classId + @" &" + fileId + @"\r?\n.*?(?=^--- !u!|\z)");
            if (!match.Success)
                throw new InvalidOperationException("Could not find GameplayUI YAML block " + classId + "/" + fileId + ".");
            return match.Value;
        }
    }
}
