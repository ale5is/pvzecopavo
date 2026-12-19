using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace Pavo.EditorAudit
{
    public static class MultiplayerCodePresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string MapPath = "AuditReports/UnityEditor/MultiplayerCodePresentation-migration-map.csv";
        private const string SummaryPath = "AuditReports/UnityEditor/MultiplayerCodePresentation-migration-summary.md";
        private const string CodeButtonSpriteGuid = "c455b1264e8b29940858489929fbd43b";

        [MenuItem("Tools/PvZ/Migrate Multiplayer Code Presentation")]
        public static void RunFromMenu()
        {
            Run();
        }

        public static void RunBatch()
        {
            try
            {
                Run();
                Debug.Log("MultiplayerCodePresentationMigration: PASS");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        public static void ValidateCurrentProject()
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException("Level scene is missing.", ScenePath);

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject canvas = FindRoot(scene, "Canvas");
            MultiplayerUI multiplayerUI = canvas.GetComponent<MultiplayerUI>();
            MultiplayerCodePresentationAdapter[] adapters = canvas.GetComponents<MultiplayerCodePresentationAdapter>();
            if (multiplayerUI == null || canvas.GetComponents<MultiplayerUI>().Length != 1 || adapters.Length != 1)
                throw new InvalidOperationException("Expected one MultiplayerUI and one code presentation adapter on Canvas.");

            string canvasId = GlobalObjectId.GetGlobalObjectIdSlow(canvas).ToString();
            string multiplayerUIId = GlobalObjectId.GetGlobalObjectIdSlow(multiplayerUI).ToString();
            string adapterId = GlobalObjectId.GetGlobalObjectIdSlow(adapters[0]).ToString();
            RequireLocalFileId(canvasId, 914, "Canvas");
            RequireLocalFileId(multiplayerUIId, 196579827, "MultiplayerUI");
            RequireLocalFileId(adapterId, 196579832, "MultiplayerCodePresentationAdapter");

            SerializedObject managerSerialized = new SerializedObject(multiplayerUI);
            SerializedProperty portProperty = managerSerialized.FindProperty("codePresentationComponent");
            SerializedProperty legacyCodeProperty = managerSerialized.FindProperty("codeUI");
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo presentationProperty = typeof(MultiplayerUI).GetProperty("CodePresentation", flags);
            if (portProperty != null ||
                (legacyCodeProperty != null && legacyCodeProperty.objectReferenceValue != null) ||
                typeof(MultiplayerUI).GetField("codePresentationComponent", flags) != null ||
                presentationProperty == null || presentationProperty.PropertyType != typeof(IMultiplayerCodePresentation) ||
                typeof(MultiplayerCodePresentationAdapter).GetMethod("OnEnable", flags) == null ||
                typeof(MultiplayerCodePresentationAdapter).GetMethod("OnDisable", flags) == null ||
                File.ReadAllText(ScenePath).Contains("codePresentationComponent:"))
                throw new InvalidOperationException("MultiplayerUI must resolve the code presenter from the scene registry without a serialized provider field.");

            SerializedObject adapterSerialized = new SerializedObject(adapters[0]);
            SerializedProperty codeProperty = adapterSerialized.FindProperty("codeUI");
            CodeUI codeUI = codeProperty == null ? null : codeProperty.objectReferenceValue as CodeUI;
            if (codeUI == null || codeUI.gameObject.name != "CodeButton" || codeUI.transform.parent != canvas.transform)
                throw new InvalidOperationException("Canvas adapter does not reference its direct CodeButton child.");

            GameObject codeButton = codeUI.gameObject;
            Button button = codeButton.GetComponent<Button>();
            Image image = codeButton.GetComponent<Image>();
            TMP_Text text = codeButton.GetComponentInChildren<TMP_Text>(true);
            RectTransform rect = codeButton.GetComponent<RectTransform>();
            CanvasRenderer renderer = codeButton.GetComponent<CanvasRenderer>();
            if (!codeButton.activeSelf || button == null || image == null || rect == null || renderer == null ||
                text == null || text.transform.parent != codeButton.transform || button.targetGraphic != image ||
                text.text != "KLFMLD" || button.onClick.GetPersistentEventCount() != 0 ||
                codeButton.GetComponent<Animator>() != null || codeButton.GetComponent<Animation>() != null)
                throw new InvalidOperationException("CodeButton hierarchy, TMP, Button, Image, placeholder or event state changed.");

            string spriteGuid;
            long spriteLocalId;
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(image.sprite, out spriteGuid, out spriteLocalId) ||
                spriteGuid != CodeButtonSpriteGuid || spriteLocalId != 21300000L)
                throw new InvalidOperationException("CodeButton sprite identity changed.");

            SerializedObject codeSerialized = new SerializedObject(codeUI);
            SerializedProperty copyProperty = codeSerialized.FindProperty("copyButton");
            CodeUIPresentationAdapter codeView = codeButton.GetComponent<CodeUIPresentationAdapter>();
            SerializedObject codeViewSerialized = codeView != null ? new SerializedObject(codeView) : null;
            SerializedProperty textProperty = codeViewSerialized != null ? codeViewSerialized.FindProperty("codeText") : null;
            if (codeView == null || textProperty == null || textProperty.objectReferenceValue != text ||
                codeSerialized.FindProperty("codeText") != null || copyProperty == null || copyProperty.objectReferenceValue != null)
                throw new InvalidOperationException("CodeUI serialized TMP binding or runtime Button lookup changed.");

            string codeButtonId = GlobalObjectId.GetGlobalObjectIdSlow(codeButton).ToString();
            string codeUIId = GlobalObjectId.GetGlobalObjectIdSlow(codeUI).ToString();
            string buttonId = GlobalObjectId.GetGlobalObjectIdSlow(button).ToString();
            string imageId = GlobalObjectId.GetGlobalObjectIdSlow(image).ToString();
            string rectId = GlobalObjectId.GetGlobalObjectIdSlow(rect).ToString();
            string rendererId = GlobalObjectId.GetGlobalObjectIdSlow(renderer).ToString();
            string textGameObjectId = GlobalObjectId.GetGlobalObjectIdSlow(text.gameObject).ToString();
            string textTransformId = GlobalObjectId.GetGlobalObjectIdSlow(text.transform).ToString();
            string textId = GlobalObjectId.GetGlobalObjectIdSlow(text).ToString();
            RequireLocalFileId(codeButtonId, 205016628, "CodeButton GameObject");
            RequireLocalFileId(codeUIId, 205016629, "CodeUI");
            RequireLocalFileId(rectId, 205016630, "CodeButton RectTransform");
            RequireLocalFileId(buttonId, 205016631, "CodeButton Button");
            RequireLocalFileId(imageId, 205016632, "CodeButton Image");
            RequireLocalFileId(rendererId, 205016633, "CodeButton CanvasRenderer");
            RequireLocalFileId(textGameObjectId, 1173420128, "Code TMP GameObject");
            RequireLocalFileId(textId, 1173420129, "Code TMP text");
            RequireLocalFileId(textTransformId, 1173420131, "Code TMP RectTransform");

            VerifyPresentationContract();
            VerifyRegistryContract();
            WriteReports(canvasId, multiplayerUIId, adapterId, codeButtonId, codeUIId,
                rectId, rendererId, imageId, buttonId, textGameObjectId, textTransformId, textId);
            Debug.Log("MultiplayerCodePresentation validation: PASS (read-only scene bindings and preview-scene behavior).");
        }

        public static void Run()
        {
            RemoveSerializedPortFromSceneYaml();
            ValidateCurrentProject();
        }

        private static void RunInitialSerializedPortMigration()
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException("Level scene is missing.", ScenePath);

            Directory.CreateDirectory("AuditReports/UnityEditor");
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject canvas = FindRoot(scene, "Canvas");
            MultiplayerUI multiplayerUI = canvas.GetComponent<MultiplayerUI>();
            if (multiplayerUI == null || canvas.GetComponents<MultiplayerUI>().Length != 1)
                throw new InvalidOperationException("Expected exactly one MultiplayerUI on Canvas.");

            string canvasId = GlobalObjectId.GetGlobalObjectIdSlow(canvas).ToString();
            string multiplayerUIId = GlobalObjectId.GetGlobalObjectIdSlow(multiplayerUI).ToString();
            RequireLocalFileId(canvasId, 914, "Canvas");
            RequireLocalFileId(multiplayerUIId, 196579827, "MultiplayerUI");

            SerializedObject managerSerialized = new SerializedObject(multiplayerUI);
            SerializedProperty portProperty = managerSerialized.FindProperty("codePresentationComponent");
            SerializedProperty legacyCodeProperty = managerSerialized.FindProperty("codeUI");
            if (portProperty == null)
                throw new InvalidOperationException("MultiplayerUI codePresentationComponent was not serialized.");

            MultiplayerCodePresentationAdapter[] existingAdapters = canvas.GetComponents<MultiplayerCodePresentationAdapter>();
            if (existingAdapters.Length > 1)
                throw new InvalidOperationException("Canvas has duplicate MultiplayerCodePresentationAdapter components.");
            MultiplayerCodePresentationAdapter adapter = existingAdapters.Length == 1
                ? existingAdapters[0]
                : canvas.AddComponent<MultiplayerCodePresentationAdapter>();

            SerializedObject adapterSerialized = new SerializedObject(adapter);
            SerializedProperty codeProperty = adapterSerialized.FindProperty("codeUI");
            if (codeProperty == null)
                throw new InvalidOperationException("Multiplayer code adapter field was not serialized.");

            CodeUI codeUI = legacyCodeProperty != null
                ? legacyCodeProperty.objectReferenceValue as CodeUI
                : null;
            if (codeUI == null)
                codeUI = codeProperty.objectReferenceValue as CodeUI;
            if (codeUI == null)
            {
                Transform hierarchyCodeButton = canvas.transform.Find("CodeButton");
                if (hierarchyCodeButton != null && hierarchyCodeButton.parent == canvas.transform)
                    codeUI = hierarchyCodeButton.GetComponent<CodeUI>();
            }
            if (codeUI == null)
                throw new InvalidOperationException("The former MultiplayerUI.codeUI reference is missing.");

            GameObject codeButton = codeUI.gameObject;
            if (codeButton.name != "CodeButton" || codeButton.transform.parent != canvas.transform)
                throw new InvalidOperationException("CodeButton ownership or hierarchy changed.");
            string codeButtonId = GlobalObjectId.GetGlobalObjectIdSlow(codeButton).ToString();
            string codeUIId = GlobalObjectId.GetGlobalObjectIdSlow(codeUI).ToString();
            RequireLocalFileId(codeButtonId, 205016628, "CodeButton GameObject");
            RequireLocalFileId(codeUIId, 205016629, "CodeUI");

            Button copyButton = codeButton.GetComponent<Button>();
            Image codeButtonImage = codeButton.GetComponent<Image>();
            RectTransform codeButtonTransform = codeButton.GetComponent<RectTransform>();
            CanvasRenderer codeButtonRenderer = codeButton.GetComponent<CanvasRenderer>();
            TMP_Text codeText = codeButton.GetComponentInChildren<TMP_Text>(true);
            if (copyButton == null || codeButtonImage == null || codeButtonTransform == null ||
                codeButtonRenderer == null || codeText == null)
                throw new InvalidOperationException("CodeButton no longer contains its original Button and TMP text.");
            if (codeText.transform.parent != codeButton.transform)
                throw new InvalidOperationException("CodeButton TMP text child hierarchy changed.");
            string buttonId = GlobalObjectId.GetGlobalObjectIdSlow(copyButton).ToString();
            string imageId = GlobalObjectId.GetGlobalObjectIdSlow(codeButtonImage).ToString();
            string rectId = GlobalObjectId.GetGlobalObjectIdSlow(codeButtonTransform).ToString();
            string rendererId = GlobalObjectId.GetGlobalObjectIdSlow(codeButtonRenderer).ToString();
            string textGameObjectId = GlobalObjectId.GetGlobalObjectIdSlow(codeText.gameObject).ToString();
            string textTransformId = GlobalObjectId.GetGlobalObjectIdSlow(codeText.transform).ToString();
            string textId = GlobalObjectId.GetGlobalObjectIdSlow(codeText).ToString();
            RequireLocalFileId(buttonId, 205016631, "CodeButton Button");
            RequireLocalFileId(imageId, 205016632, "CodeButton Image");
            RequireLocalFileId(rectId, 205016630, "CodeButton RectTransform");
            RequireLocalFileId(rendererId, 205016633, "CodeButton CanvasRenderer");
            RequireLocalFileId(textGameObjectId, 1173420128, "Code TMP GameObject");
            RequireLocalFileId(textTransformId, 1173420131, "Code TMP RectTransform");
            RequireLocalFileId(textId, 1173420129, "CodeButton TMP text");
            if (copyButton.targetGraphic != codeButtonImage || codeText.text != "KLFMLD")
                throw new InvalidOperationException("CodeButton Image target or original TMP placeholder changed.");
            string buttonSpriteGuid = string.Empty;
            long buttonSpriteLocalId = 0;
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(codeButtonImage.sprite, out buttonSpriteGuid, out buttonSpriteLocalId) ||
                buttonSpriteGuid != CodeButtonSpriteGuid || buttonSpriteLocalId != 21300000L)
                throw new InvalidOperationException("CodeButton sprite identity changed.");

            SerializedObject codeSerialized = new SerializedObject(codeUI);
            SerializedProperty textProperty = codeSerialized.FindProperty("codeText");
            SerializedProperty copyProperty = codeSerialized.FindProperty("copyButton");
            if (textProperty == null || textProperty.objectReferenceValue != codeText ||
                copyProperty == null || copyProperty.objectReferenceValue != null)
                throw new InvalidOperationException("CodeUI text binding or dynamic GetComponent<Button> fallback changed.");
            if (copyButton.onClick.GetPersistentEventCount() != 0)
                throw new InvalidOperationException("CodeButton has unexpected persistent Button listeners.");
            if (!codeButton.activeSelf)
                throw new InvalidOperationException("CodeButton activeSelf changed before runtime initialization.");

            if (codeProperty.objectReferenceValue != null && codeProperty.objectReferenceValue != codeUI)
                throw new InvalidOperationException("Code adapter already owns a different CodeUI reference.");
            if (portProperty.objectReferenceValue != null && portProperty.objectReferenceValue != adapter)
                throw new InvalidOperationException("MultiplayerUI already references a different code adapter.");

            codeProperty.objectReferenceValue = codeUI;
            adapterSerialized.ApplyModifiedPropertiesWithoutUndo();
            portProperty.objectReferenceValue = adapter;
            if (legacyCodeProperty != null)
                legacyCodeProperty.objectReferenceValue = null;
            managerSerialized.ApplyModifiedPropertiesWithoutUndo();

            string adapterId = GlobalObjectId.GetGlobalObjectIdSlow(adapter).ToString();
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save level0 after assigning the multiplayer code adapter.");

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            scene = SceneManager.GetActiveScene();
            canvas = FindRoot(scene, "Canvas");
            multiplayerUI = canvas.GetComponent<MultiplayerUI>();
            adapter = canvas.GetComponent<MultiplayerCodePresentationAdapter>();
            if (multiplayerUI == null || adapter == null || canvas.GetComponents<MultiplayerCodePresentationAdapter>().Length != 1)
                throw new InvalidOperationException("Multiplayer code adapter did not survive disk reload.");

            managerSerialized = new SerializedObject(multiplayerUI);
            portProperty = managerSerialized.FindProperty("codePresentationComponent");
            if (portProperty == null || portProperty.objectReferenceValue != adapter)
                throw new InvalidOperationException("MultiplayerUI does not reference the code adapter after reload.");
            if (managerSerialized.FindProperty("codeUI") != null &&
                managerSerialized.FindProperty("codeUI").objectReferenceValue != null)
                throw new InvalidOperationException("Legacy MultiplayerUI.codeUI reference was not cleared.");

            adapterSerialized = new SerializedObject(adapter);
            codeProperty = adapterSerialized.FindProperty("codeUI");
            codeUI = codeProperty != null ? codeProperty.objectReferenceValue as CodeUI : null;
            if (codeUI == null)
                throw new InvalidOperationException("Multiplayer code adapter lost its CodeUI reference after reload.");
            codeSerialized = new SerializedObject(codeUI);
            copyProperty = codeSerialized.FindProperty("copyButton");
            codeText = codeUI != null ? codeUI.GetComponentInChildren<TMP_Text>(true) : null;
            CodeUIPresentationAdapter codeView = codeUI != null ? codeUI.GetComponent<CodeUIPresentationAdapter>() : null;
            SerializedObject codeViewSerialized = codeView != null ? new SerializedObject(codeView) : null;
            textProperty = codeViewSerialized != null ? codeViewSerialized.FindProperty("codeText") : null;
            if (codeUI == null ||
                textProperty == null || textProperty.objectReferenceValue != codeText ||
                codeSerialized.FindProperty("codeText") != null ||
                copyProperty == null || copyProperty.objectReferenceValue != null ||
                GlobalObjectId.GetGlobalObjectIdSlow(canvas).ToString() != canvasId ||
                GlobalObjectId.GetGlobalObjectIdSlow(multiplayerUI).ToString() != multiplayerUIId ||
                GlobalObjectId.GetGlobalObjectIdSlow(adapter).ToString() != adapterId ||
                GlobalObjectId.GetGlobalObjectIdSlow(codeUI).ToString() != codeUIId ||
                GlobalObjectId.GetGlobalObjectIdSlow(codeUI.GetComponent<Button>()).ToString() != buttonId ||
                GlobalObjectId.GetGlobalObjectIdSlow(codeUI.GetComponent<Image>()).ToString() != imageId ||
                GlobalObjectId.GetGlobalObjectIdSlow(codeUI.GetComponent<RectTransform>()).ToString() != rectId ||
                GlobalObjectId.GetGlobalObjectIdSlow(codeUI.GetComponent<CanvasRenderer>()).ToString() != rendererId ||
                GlobalObjectId.GetGlobalObjectIdSlow(codeUI.GetComponentInChildren<TMP_Text>(true).gameObject).ToString() != textGameObjectId ||
                GlobalObjectId.GetGlobalObjectIdSlow(codeUI.GetComponentInChildren<TMP_Text>(true).transform).ToString() != textTransformId ||
                GlobalObjectId.GetGlobalObjectIdSlow(codeUI.GetComponentInChildren<TMP_Text>(true)).ToString() != textId ||
                !codeUI.gameObject.activeSelf ||
                codeUI.GetComponent<Button>().targetGraphic != codeUI.GetComponent<Image>() ||
                codeUI.GetComponentInChildren<TMP_Text>(true).text != "KLFMLD" ||
                !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(codeUI.GetComponent<Image>().sprite, out buttonSpriteGuid, out buttonSpriteLocalId) ||
                buttonSpriteGuid != CodeButtonSpriteGuid || buttonSpriteLocalId != 21300000L ||
                codeUI.GetComponent<Button>().onClick.GetPersistentEventCount() != 0 ||
                codeUI.GetComponents<MonoBehaviour>().Length != 4 ||
                codeUI.GetComponent<Image>() == null ||
                codeUI.GetComponent<Animator>() != null || codeUI.GetComponent<Animation>() != null)
                throw new InvalidOperationException("CodeUI, Button, TMP, runtime visibility or GlobalObjectIds changed after reload.");

            VerifyPresentationContract();

            WriteReports(canvasId, multiplayerUIId, adapterId, codeButtonId, codeUIId,
                rectId, rendererId, imageId, buttonId, textGameObjectId, textTransformId, textId);
        }

        private static void VerifyPresentationContract()
        {
            Scene previewScene = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject codeButton = new GameObject("CodeButton",
                    typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                GameObject textObject = new GameObject("CodeText",
                    typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                textObject.transform.SetParent(codeButton.transform, false);
                SceneManager.MoveGameObjectToScene(codeButton, previewScene);

                CodeUIPresentationAdapter codeView = codeButton.AddComponent<CodeUIPresentationAdapter>();
                SerializedObject codeViewSerialized = new SerializedObject(codeView);
                codeViewSerialized.FindProperty("codeText").objectReferenceValue = textObject.GetComponent<TMP_Text>();
                codeViewSerialized.ApplyModifiedPropertiesWithoutUndo();
                CodeUI codeUI = codeButton.GetComponent<CodeUI>();
                if (codeUI == null)
                    codeUI = codeButton.AddComponent<CodeUI>();
                TMP_Text codeText = textObject.GetComponent<TMP_Text>();
                ICodeUIPresentation codePresentation = codeButton.GetComponents<MonoBehaviour>()
                    .OfType<ICodeUIPresentation>().SingleOrDefault();
                FieldInfo presentationField = typeof(CodeUI).GetField("presentation",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                if (codePresentation == null || presentationField == null)
                    throw new InvalidOperationException("Preview CodeButton did not resolve its same-object text adapter.");
                presentationField.SetValue(codeUI, codePresentation);

                GameObject adapterObject = new GameObject("MultiplayerCodePresentationAdapter");
                SceneManager.MoveGameObjectToScene(adapterObject, previewScene);
                MultiplayerCodePresentationAdapter adapter = adapterObject.AddComponent<MultiplayerCodePresentationAdapter>();
                SerializedObject adapterSerialized = new SerializedObject(adapter);
                adapterSerialized.FindProperty("codeUI").objectReferenceValue = codeUI;
                adapterSerialized.ApplyModifiedPropertiesWithoutUndo();

                IMultiplayerCodePresentation presentation = adapter;
                presentation.Hide();
                if (codeUI.gameObject.activeSelf)
                    throw new InvalidOperationException("Presentation Hide did not deactivate CodeButton.");

                if (!presentation.Show("  TEST-RELAY-CODE  ") ||
                    !codeUI.gameObject.activeSelf || codeText.text != "TEST-RELAY-CODE")
                    throw new InvalidOperationException("Presentation Show did not activate CodeButton and trim/render the join code.");

                presentation.Hide();
                if (codeUI.gameObject.activeSelf)
                    throw new InvalidOperationException("Presentation Hide did not deactivate CodeButton after Show.");
            }
            finally
            {
                if (previewScene.IsValid())
                    EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        private sealed class TestPresentation : IMultiplayerCodePresentation
        {
            public int ShowCalls { get; private set; }
            public int HideCalls { get; private set; }
            public bool Show(string joinCode)
            {
                ShowCalls++;
                return !string.IsNullOrWhiteSpace(joinCode);
            }
            public void Hide() => HideCalls++;
        }

        private static void VerifyRegistryContract()
        {
            IMultiplayerCodePresentation previous = MultiplayerCodePresentationRegistry.Current;
            TestPresentation first = new TestPresentation();
            TestPresentation second = new TestPresentation();
            try
            {
                MultiplayerCodePresentationRegistry.Unregister(previous);
                if (!MultiplayerCodePresentationRegistry.Register(first) ||
                    MultiplayerCodePresentationRegistry.Register(second) ||
                    !ReferenceEquals(MultiplayerCodePresentationRegistry.Current, first))
                    throw new InvalidOperationException("Multiplayer code presentation registry did not enforce one active provider.");

                MultiplayerCodePresentationRegistry.Unregister(second);
                if (!ReferenceEquals(MultiplayerCodePresentationRegistry.Current, first) ||
                    !MultiplayerCodePresentationRegistry.Current.Show("TEST-RELAY-CODE"))
                    throw new InvalidOperationException("Unregistering a non-owner or resolving the active code presenter changed behavior.");
                MultiplayerCodePresentationRegistry.Current.Hide();
                if (first.ShowCalls != 1 || first.HideCalls != 1 || second.ShowCalls != 0)
                    throw new InvalidOperationException("Multiplayer code presentation registry did not forward to the active provider exactly once.");

                MultiplayerCodePresentationRegistry.Unregister(first);
                if (MultiplayerCodePresentationRegistry.Current != null || !MultiplayerCodePresentationRegistry.Register(second))
                    throw new InvalidOperationException("Multiplayer code presentation provider could not be replaced after owner teardown.");

                MethodInfo reset = typeof(MultiplayerCodePresentationRegistry).GetMethod(
                    "ResetForSubsystemRegistration", BindingFlags.Static | BindingFlags.NonPublic);
                if (reset == null)
                    throw new InvalidOperationException("Multiplayer code presentation registry has no subsystem reset.");
                reset.Invoke(null, null);
                if (MultiplayerCodePresentationRegistry.Current != null)
                    throw new InvalidOperationException("Multiplayer code presentation registry retained a provider across subsystem registration.");
            }
            finally
            {
                MultiplayerCodePresentationRegistry.Unregister(MultiplayerCodePresentationRegistry.Current);
                if (previous is UnityEngine.Object previousObject && previousObject == null)
                    previous = null;
                if (previous != null)
                    MultiplayerCodePresentationRegistry.Register(previous);
            }
        }

        private static void RemoveSerializedPortFromSceneYaml()
        {
            Scene loaded = SceneManager.GetSceneByPath(ScenePath);
            if (loaded.IsValid() && loaded.isLoaded)
                throw new InvalidOperationException("Close GameplayUI before removing the serialized MultiplayerUI code-presentation field.");

            string yaml = File.ReadAllText(ScenePath);
            const string header = "--- !u!114 &196579827\n";
            const string serializedFieldPattern = @"(?m)^  codePresentationComponent: \{fileID: 196579832\}\r?$";
            int start = yaml.IndexOf(header, StringComparison.Ordinal);
            if (start < 0)
                throw new InvalidOperationException("Could not find the exact MultiplayerUI component block.");
            int end = yaml.IndexOf("\n--- !u!", start + header.Length, StringComparison.Ordinal);
            if (end < 0)
                end = yaml.Length;
            string block = yaml.Substring(start, end - start);
            if (!block.Contains("guid: 9748ec54d7a6ba24ba61dfececd7376a, type: 3}") ||
                !block.Contains("m_GameObject: {fileID: 914}"))
                throw new InvalidOperationException("Component fileID 196579827 is no longer MultiplayerUI on Canvas.");
            MatchCollection serializedFields = Regex.Matches(block, serializedFieldPattern);
            if (serializedFields.Count == 0)
                return;
            if (serializedFields.Count != 1)
                throw new InvalidOperationException("MultiplayerUI must contain exactly one serialized code presenter field before extraction.");

            string updated = yaml.Replace(block, Regex.Replace(block, serializedFieldPattern, string.Empty));
            if (updated == yaml || updated.Contains("codePresentationComponent:"))
                throw new InvalidOperationException("Could not remove the exact MultiplayerUI code presenter field from GameplayUI.");
            string temporaryPath = ScenePath + ".code-presentation-registry.tmp";
            File.WriteAllText(temporaryPath, updated, new UTF8Encoding(false));
            if (File.ReadAllText(temporaryPath) != updated)
                throw new IOException("Could not verify the temporary GameplayUI scene after removing the serialized code presenter.");
            File.Replace(temporaryPath, ScenePath, null);
        }

        private static GameObject FindRoot(Scene scene, string rootName)
        {
            if (!scene.IsValid() || scene.path != ScenePath)
                throw new InvalidOperationException("Expected active scene " + ScenePath);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == rootName)
                    return root;
            }
            throw new InvalidOperationException("Scene root not found: " + rootName);
        }

        private static void RequireLocalFileId(string globalId, long expected, string label)
        {
            string[] parts = globalId.Split('-');
            if (parts.Length < 3 || parts[parts.Length - 2] != expected.ToString())
                throw new InvalidOperationException(label + " identity changed: " + globalId);
        }

        private static void WriteReports(string canvasId, string multiplayerUIId, string adapterId,
            string codeButtonId, string codeUIId, string rectId, string rendererId, string imageId,
            string buttonId, string textGameObjectId, string textTransformId, string textId)
        {
            StringBuilder map = new StringBuilder();
            map.AppendLine("source_component,source_global_object_id,former_field,previous_target_global_object_id,new_owner,new_owner_global_object_id,new_field,port_contract");
            map.AppendLine(Csv("MultiplayerUI") + "," + Csv(multiplayerUIId) + "," + Csv("codeUI") + "," + Csv(codeUIId) + "," + Csv("Canvas") + "," + Csv(adapterId) + "," + Csv("codeUI") + "," + Csv("IMultiplayerCodePresentation"));
            File.WriteAllText(MapPath, map.ToString(), new UTF8Encoding(false));

            string summary =
                "# Multiplayer code presentation migration\n\n" +
                "- Canvas identity preserved: `" + canvasId + "`\n" +
                "- MultiplayerUI identity preserved: `" + multiplayerUIId + "`\n" +
                "- New Canvas adapter identity: `" + adapterId + "`\n" +
                "- CodeButton GameObject identity preserved: `" + codeButtonId + "`\n" +
                "- CodeUI component identity preserved: `" + codeUIId + "`\n" +
                "- CodeButton RectTransform/CanvasRenderer/Image identities preserved: `" + rectId + "`, `" + rendererId + "`, `" + imageId + "`\n" +
                "- Button identity preserved: `" + buttonId + "`\n" +
                "- TMP child GameObject/RectTransform/component identities preserved: `" + textGameObjectId + "`, `" + textTransformId + "`, `" + textId + "`\n" +
                "- CodeButton sprite GUID `" + CodeButtonSpriteGuid + "`, original TMP placeholder, and Button targetGraphic are unchanged.\n" +
                "- `CodeUI.copyButton` remains null; `CodeUI.Awake` still resolves `GetComponent<Button>()` and attaches `CopyCode`, while `OnDestroy` removes it.\n" +
                "- Button persistent UnityEvents remain empty; Relay host requires a successful Show before closing its form, and all navigation paths invalidate pending presentation.\n" +
                "- Adapter Show returns false for a missing CodeUI/TMP binding or empty code; MultiplayerUI closes the new host instead of silently leaving an inaccessible Relay session.\n" +
                "- MultiplayerUI no longer serializes the adapter reference; MultiplayerCodePresentationAdapter registers/unregisters through MultiplayerCodePresentationRegistry and hides CodeButton on enable.\n" +
                "- CodeUI no longer serializes TMP_Text; same-object CodeUIPresentationAdapter owns the original TMP child through ICodeUIPresentation. CodeUI still cancels stale copied-text restoration on Show, disable and destroy.\n" +
                "- Remaining MultiplayerUI boundary: network/session orchestration plus four connection-form roots and nine TMP input fields. Eight persistent Button UnityEvents still target its public entrypoints and were preserved.\n" +
                "- Residual scene issue: hostStatusText, joinStatusText, relayHostStatusText and relayJoinStatusText are null in level0, so current status helpers have no visible TMP target. No new UI objects or layout changes were introduced in this extraction.\n" +
                "- The former relayJoinCodeText field was null and unused in level0; it was removed so the join code has one presentation owner.\n" +
                "- Serialized scene load and all GlobalObjectId checks: PASS\n" +
                "- Editor behavior smoke test through IMultiplayerCodePresentation (Hide, Show/trim, Hide, preview-scene cleanup): PASS\n";
            File.WriteAllText(SummaryPath, summary, new UTF8Encoding(false));
        }

        private static string Csv(string value)
        {
            return "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
        }
    }
}
