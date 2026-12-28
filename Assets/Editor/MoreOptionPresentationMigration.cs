using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Validates the SetPanel/MoreOption presentation boundary and its exact scene bindings.
    /// </summary>
    public static class MoreOptionPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const long CanvasId = 914;
        private const long CanvasTransformId = 4458;
        private const long MoreOptionGameObjectId = 653;
        private const long MoreOptionTransformId = 4280;
        private const long AdapterId = 196579838;
        private const long SetPanelGameObjectId = 1375;
        private const long SetPanelTransformId = 4766;
        private const long SetPanelId = 6204;
        private const string AdapterGuid = "0c3f851ad25c4b5d93e9eda795ba442a";

        private sealed class Binding
        {
            public readonly string Name;
            public readonly Type Type;
            public readonly long TargetId;
            public readonly bool IsGameObject;

            public Binding(string name, Type type, long targetId, bool isGameObject)
            {
                Name = name;
                Type = type;
                TargetId = targetId;
                IsGameObject = isGameObject;
            }
        }

        private static readonly Binding[] Bindings =
        {
            new Binding("AllMoreOptionPage", typeof(GameObject), 653, true),
            new Binding("GrapNoAndroid", typeof(GameObject), 392, true),
            new Binding("MOMainPage", typeof(GameObject), 1008, true),
            new Binding("MOHardPage", typeof(GameObject), 466, true),
            new Binding("MOGraphicsPage", typeof(GameObject), 642, true),
            new Binding("MOQuickChatPage", typeof(GameObject), 69, true),
            new Binding("MOStatisticsPage", typeof(GameObject), 867, true),
            new Binding("CardSlectorBt", typeof(Image), 527426272, false),
            new Binding("CdDownBt", typeof(Image), 1748352746, false),
            new Binding("LightningBt", typeof(Image), 1195925874, false),
            new Binding("NormalSunBt", typeof(Image), 2090933633, false),
            new Binding("OpenQChatBt", typeof(Image), 1091118306, false),
            new Binding("RainFogBt", typeof(Image), 681113992, false),
            new Binding("SlowSunBt", typeof(Image), 397420664, false),
            new Binding("SunUpBt", typeof(Image), 856049969, false),
            new Binding("VsyncBt", typeof(Image), 1188742768, false),
            new Binding("FrameDisplayBt", typeof(Image), 604851318, false),
            new Binding("FrameText", typeof(Text), 748999067, false),
            new Binding("ResolutionText", typeof(Text), 1250268743, false),
            new Binding("QuickChat1", typeof(InputField), 1249337655, false),
            new Binding("QuickChat2", typeof(InputField), 517833927, false),
            new Binding("QuickChat3", typeof(InputField), 527937618, false)
        };

        [MenuItem("Tools/PvZ/Validate MoreOption presentation port")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
            Debug.Log("[MoreOptionPresentationMigration] PASS: SetPanel delegates its 22 MoreOption bindings and QuickChatGroup visibility to the inactive Canvas adapter; all 19 persistent button events and serialized scene identities are preserved through close/reopen.");
        }

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();
            ValidateSavedSceneYaml();

            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previousActiveScene == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved in-memory changes; refusing to close it for MoreOption disk-reopen validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            Scene temporaryAnchor = default(Scene);
            try
            {
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("MoreOption validation dirtied GameplayUI; refusing to serialize unrelated scene data during a read-only audit.");

                if (SceneManager.sceneCount <= 1)
                    temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before MoreOption disk-reopen validation.");

                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                ValidateLoadedScene(scene);
            }
            finally
            {
                if (!wasLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
                if (temporaryAnchor.IsValid() && temporaryAnchor.isLoaded)
                    EditorSceneManager.CloseScene(temporaryAnchor, true);
                if (wasLoaded && wasActive && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.SetActiveScene(scene);
                else if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                    EditorSceneManager.SetActiveScene(previousActiveScene);
            }

            Debug.Log("[MoreOptionPresentationMigration] PASS: 22 exact bindings, inactive GO653 provider, QuickChatGroup delegation, 19 persistent Button events and disk-reopened GameplayUI identities verified.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type contract = typeof(IMoreOptionPresentation);
            Type adapterType = typeof(MoreOptionPresentationAdapter);
            FieldInfo[] serializedAdapterFields = adapterType.GetFields(flags)
                .Where(field => field.IsDefined(typeof(SerializeField), true)).ToArray();
            Type[] signatureTypes = contract.GetProperties().Select(property => property.PropertyType).ToArray();
            if (signatureTypes.Length != Bindings.Length || serializedAdapterFields.Length != Bindings.Length ||
                signatureTypes.Any(type => type == typeof(SetPanel)) ||
                !contract.IsAssignableFrom(adapterType) ||
                adapterType.GetMethod("Awake", flags) != null ||
                adapterType.GetMethod("OnEnable", flags) != null)
                throw new InvalidOperationException("IMoreOptionPresentation must remain a narrow view contract and its adapter must not require Awake/OnEnable initialization.");

            foreach (Binding binding in Bindings)
            {
                FieldInfo field = adapterType.GetField(binding.Name, flags);
                PropertyInfo property = contract.GetProperty(binding.Name);
                if (field == null || !field.IsDefined(typeof(SerializeField), true) || field.FieldType != binding.Type ||
                    property == null || property.PropertyType != binding.Type ||
                    typeof(SetPanel).GetField(binding.Name, flags) != null)
                    throw new InvalidOperationException("MoreOption adapter binding " + binding.Name + " must be serialized and exposed as " + binding.Type.Name + ".");
            }

            string setPanelSource = (File.ReadAllText("Assets/Scripts/05_UI/SetPanel.cs") +
                File.ReadAllText("Assets/Scripts/05_UI/SetPanel.DisplaySettings.cs") +
                File.ReadAllText("Assets/Scripts/05_UI/SetPanel.MoreOptions.cs") +
                File.ReadAllText("Assets/Scripts/05_UI/SetPanel.BattleFlow.cs") +
                File.ReadAllText("Assets/Scripts/05_UI/SetPanel.QuickChat.cs") +
                File.ReadAllText("Assets/Scripts/05_UI/SetPanel.SettingsActions.cs")).Replace("\r\n", "\n");
            string adapterSource = File.ReadAllText("Assets/Scripts/05_UI/MoreOptionPresentationAdapter.cs").Replace("\r\n", "\n");
            string gameManagerSource = (File.ReadAllText("Assets/Scripts/00_Core/GameManager.cs") +
                File.ReadAllText("Assets/Scripts/00_Core/GameManager.Profile.cs")).Replace("\r\n", "\n");
            string managerSource = File.ReadAllText("Assets/Scripts/00_Core/UIManager.cs") + File.ReadAllText("Assets/Scripts/00_Core/UIManager.PresentationResolution.cs").Replace("\r\n", "\n");
            Match awake = Regex.Match(setPanelSource,
                @"(?s)private\s+void\s+Awake\s*\(\s*\)(?<body>.*?)\n\s*}\s*\n\s*private\s+GameObject\s+AllMoreOptionPage");
            if (!awake.Success ||
                !awake.Groups["body"].Value.Contains("transform.root.GetComponentsInChildren<MonoBehaviour>(true)") ||
                !awake.Groups["body"].Value.Contains("descendants[i] as IMoreOptionPresentation") ||
                awake.Groups["body"].Value.IndexOf("moreOptionPresentation = candidate", StringComparison.Ordinal) < 0 ||
                awake.Groups["body"].Value.IndexOf("CreateMaximumPerformanceControl()", StringComparison.Ordinal) < 0 ||
                awake.Groups["body"].Value.IndexOf("moreOptionPresentation = candidate", StringComparison.Ordinal) >
                    awake.Groups["body"].Value.IndexOf("CreateMaximumPerformanceControl()", StringComparison.Ordinal))
                throw new InvalidOperationException("SetPanel.Awake must resolve the provider synchronously from the Canvas root, including inactive descendants, before creating the maximum-performance control.");

            if (adapterSource.Contains("Awake(") || adapterSource.Contains("OnEnable(") ||
                !setPanelSource.Contains("private Image FrameDisplayBt =>") ||
                Regex.IsMatch(setPanelSource, @"(?m)^\s*private\s+GameObject\s+FrameDisObj\s*=>") ||
                !setPanelSource.Contains("UIManager.Instance.SetFrameDisplayVisible(isDisFrame)") ||
                !setPanelSource.Contains("public bool TryGetQuickChatText(int slot, out string text)"))
                throw new InvalidOperationException("SetPanel/adapter lifecycle, independent FPS visibility delegation or QuickChat accessor contract changed.");

            Match quickChatVisibility = Regex.Match(setPanelSource,
                @"(?s)public\s+void\s+SetQuickChatGroupActive\s*\(bool\s+active\)(?<body>.*?)\n\s*}");
            Match openBattle = Regex.Match(managerSource,
                @"(?s)public\s+void\s+OpenBattleUI\s*\(\s*\)(?<body>.*?)\n\s*}\s*\n\s*public\s+void\s+CloseBattleUI");
            if (!quickChatVisibility.Success ||
                !quickChatVisibility.Groups["body"].Value.Contains("MOQuickChatPage") ||
                !quickChatVisibility.Groups["body"].Value.Contains("SetActive(active)") ||
                !openBattle.Success || Regex.IsMatch(managerSource, @"(?m)^\s*(?:\[SerializeField\]\s*)?public\s+GameObject\s+QuickChatGroup\s*;") ||
                !openBattle.Groups["body"].Value.Contains("SetPanel.SetQuickChatGroupActive(SetPanel.OpenQuickChat)") ||
                openBattle.Groups["body"].Value.IndexOf("SetPanel.SetQuickChatGroupActive(SetPanel.OpenQuickChat)", StringComparison.Ordinal) >
                    openBattle.Groups["body"].Value.IndexOf("SetBattleRootActive(true)", StringComparison.Ordinal))
                throw new InvalidOperationException("QuickChatGroup visibility must delegate through SetPanel's existing MOQuickChatPage adapter binding before the Battle-root visibility command; UIManager must not retain the concrete field.");

            Match accessor = Regex.Match(setPanelSource,
                @"(?s)public\s+bool\s+TryGetQuickChatText\s*\(int\s+slot,\s*out\s+string\s+text\)(?<body>.*?)\n\s*}\s*\n\s*public\s+void\s+BindSeedBankSettingsContext");
            Match save = Regex.Match(gameManagerSource,
                @"(?s)public\s+void\s+SaveUserInfo\s*\(\s*\)(?<body>.*?)\n\s*}\s*\n\s*public\s+void\s+SaveSAInfo");
            if (!accessor.Success || !save.Success ||
                !accessor.Groups["body"].Value.Contains("case 1:") ||
                !accessor.Groups["body"].Value.Contains("case 2:") ||
                !accessor.Groups["body"].Value.Contains("case 3:") ||
                !accessor.Groups["body"].Value.Contains("text = null;\n        return false;") ||
                !accessor.Groups["body"].Value.Contains("if (QuickChat1 != null)") ||
                !accessor.Groups["body"].Value.Contains("text = QuickChat1.text") ||
                !accessor.Groups["body"].Value.Contains("if (QuickChat2 != null)") ||
                !accessor.Groups["body"].Value.Contains("text = QuickChat2.text") ||
                !accessor.Groups["body"].Value.Contains("if (QuickChat3 != null)") ||
                !accessor.Groups["body"].Value.Contains("text = QuickChat3.text") ||
                !save.Groups["body"].Value.Contains("TryGetQuickChatText(1, out string quickChat1)") ||
                !save.Groups["body"].Value.Contains("TryGetQuickChatText(2, out string quickChat2)") ||
                save.Groups["body"].Value.Contains("TryGetQuickChatText(3") ||
                Regex.IsMatch(save.Groups["body"].Value, @"SetPanel\s*\.\s*QuickChat[12]\b"))
                throw new InvalidOperationException("GameManager.SaveUserInfo must use null-preserving QuickChat1/2 accessors only; QuickChat3 remains outside persistence.");

            foreach (Binding binding in Bindings)
            {
                if (Regex.IsMatch(setPanelSource,
                    @"(?m)^\s*(?:public|private|protected|internal)\s+" + Regex.Escape(binding.Type.Name) +
                    @"\s+" + Regex.Escape(binding.Name) + @"\s*;"))
                    throw new InvalidOperationException("SetPanel still declares the removed serialized field " + binding.Name + ".");
            }
        }

        private static void ValidateSavedSceneYaml()
        {
            string yaml = File.ReadAllText(ScenePath).Replace("\r\n", "\n").Replace('\r', '\n');
            string canvasBlock = FindYamlBlock(yaml, 1, CanvasId);
            string canvasTransformBlock = FindYamlBlock(yaml, 224, CanvasTransformId);
            string moreOptionBlock = FindYamlBlock(yaml, 1, MoreOptionGameObjectId);
            string moreOptionTransformBlock = FindYamlBlock(yaml, 224, MoreOptionTransformId);
            string adapterBlock = FindYamlBlock(yaml, 114, AdapterId,
                "MoreOption adapter component 196579838 is not attached yet. Prime must add it to inactive MoreOption GO653 before this validator can pass.");
            string setPanelBlock = FindYamlBlock(yaml, 114, SetPanelId);
            string uiManagerBlock = FindYamlBlock(yaml, 114, 5764);
            string setPanelGameObjectBlock = FindYamlBlock(yaml, 1, SetPanelGameObjectId);
            string setPanelAdapterBlock = FindYamlBlock(yaml, 114, 196579859,
                "SetPanel view adapter component 196579859 is missing from inactive GO1375.");
            string setPanelTransformBlock = FindYamlBlock(yaml, 224, SetPanelTransformId);

            if (!Regex.IsMatch(canvasBlock, @"(?m)^  m_Name: Canvas$") ||
                !Regex.IsMatch(canvasTransformBlock, @"(?m)^  m_GameObject: \{fileID: " + CanvasId + @"\}$") ||
                !Regex.IsMatch(canvasTransformBlock, @"(?m)^  m_Father: \{fileID: 0\}$") ||
                !moreOptionBlock.Contains("- component: {fileID: " + AdapterId + "}") ||
                !setPanelGameObjectBlock.Contains("- component: {fileID: " + SetPanelId + "}") ||
                !Regex.IsMatch(moreOptionBlock, @"(?m)^  m_IsActive: 0$") ||
                !Regex.IsMatch(moreOptionTransformBlock, @"(?m)^  m_GameObject: \{fileID: " + MoreOptionGameObjectId + @"\}$") ||
                !Regex.IsMatch(moreOptionTransformBlock, @"(?m)^  m_Father: \{fileID: " + CanvasTransformId + @"\}$") ||
                !Regex.IsMatch(adapterBlock, @"(?m)^  m_GameObject: \{fileID: " + MoreOptionGameObjectId + @"\}$") ||
                !adapterBlock.Contains("guid: " + AdapterGuid) ||
                !setPanelGameObjectBlock.Contains("- component: {fileID: 196579859}") ||
                !setPanelAdapterBlock.Contains("guid: 3f5a7b9d1e2c4486a0d3f5b7291c8e47") ||
                !Regex.IsMatch(setPanelBlock, @"(?m)^  m_GameObject: \{fileID: " + SetPanelGameObjectId + @"\}$") ||
                !Regex.IsMatch(setPanelTransformBlock, @"(?m)^  m_GameObject: \{fileID: " + SetPanelGameObjectId + @"\}$") ||
                !Regex.IsMatch(setPanelTransformBlock, @"(?m)^  m_Father: \{fileID: " + CanvasTransformId + @"\}$") ||
                Regex.IsMatch(setPanelAdapterBlock, @"(?m)^  frameDisObj:") ||
                Regex.IsMatch(uiManagerBlock, @"(?m)^  QuickChatGroup:"))
                throw new InvalidOperationException("GameplayUI must attach adapter 196579838 to inactive GO653, retain SetPanel 6204 on GO1375, and keep FPS visibility outside the SetPanel adapter.");

            foreach (Binding binding in Bindings)
            {
                if (!Regex.IsMatch(adapterBlock,
                    @"(?m)^  " + Regex.Escape(binding.Name) + @": \{fileID: " + binding.TargetId + @"\}$"))
                    throw new InvalidOperationException("Saved GameplayUI adapter reference " + binding.Name + " must point to exact fileID " + binding.TargetId + ".");
                if (Regex.IsMatch(setPanelBlock, @"(?m)^  " + Regex.Escape(binding.Name) + @":"))
                    throw new InvalidOperationException("Saved GameplayUI still serializes removed SetPanel field " + binding.Name + ".");
            }

        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for MoreOption presentation validation.");

            GameObject[] canvases = scene.GetRootGameObjects().Where(root => root.name == "Canvas").ToArray();
            if (canvases.Length != 1 || LocalFileId(canvases[0]) != CanvasId)
                throw new InvalidOperationException("GameplayUI Canvas root identity changed.");

            GameObject canvas = canvases[0];
            GameObject[] moreOptionRoots = canvas.GetComponentsInChildren<Transform>(true)
                .Where(transform => transform.name == "MoreOption" && LocalFileId(transform.gameObject) == MoreOptionGameObjectId)
                .Select(transform => transform.gameObject).ToArray();
            SetPanel[] setPanels = canvas.GetComponentsInChildren<SetPanel>(true);
            UIManager[] managers = canvas.GetComponents<UIManager>();
            SetPanelViewAdapter[] setPanelAdapters = canvas.GetComponentsInChildren<SetPanelViewAdapter>(true);
            MoreOptionPresentationAdapter[] adapters = canvas.GetComponentsInChildren<MoreOptionPresentationAdapter>(true);
            IMoreOptionPresentation[] providers = canvas.GetComponentsInChildren<MonoBehaviour>(true)
                .OfType<IMoreOptionPresentation>().ToArray();

            if (moreOptionRoots.Length != 1 || moreOptionRoots[0].activeSelf ||
                setPanels.Length != 1 || LocalFileId(setPanels[0]) != SetPanelId ||
                LocalFileId(setPanels[0].gameObject) != SetPanelGameObjectId ||
                managers.Length != 1 || new SerializedObject(managers[0]).FindProperty("QuickChatGroup") != null ||
                setPanelAdapters.Length != 1 || LocalFileId(setPanelAdapters[0]) != 196579859 ||
                LocalFileId(setPanelAdapters[0].gameObject) != SetPanelGameObjectId ||
                adapters.Length != 1 || LocalFileId(adapters[0]) != AdapterId ||
                LocalFileId(adapters[0].gameObject) != MoreOptionGameObjectId ||
                adapters[0].transform.root.gameObject != canvas ||
                setPanels[0].transform.root.gameObject != canvas ||
                providers.Length != 1 || !ReferenceEquals(providers[0], adapters[0]))
                throw new InvalidOperationException("Reopened GameplayUI must contain exactly one provider: adapter 196579838 on inactive GO653, with SetPanel 6204 on GO1375 under Canvas914.");

            SerializedObject adapterObject = new SerializedObject(adapters[0]);
            foreach (Binding binding in Bindings)
            {
                SerializedProperty property = adapterObject.FindProperty(binding.Name);
                UnityEngine.Object target = property != null ? property.objectReferenceValue : null;
                if (target == null || target.GetType() != binding.Type || LocalFileId(target) != binding.TargetId)
                    throw new InvalidOperationException("Reopened GameplayUI binding " + binding.Name + " must be " + binding.Type.Name + " fileID " + binding.TargetId + ".");
            }

            SetPanelViewAdapter setPanelAdapter = canvas.GetComponentsInChildren<SetPanelViewAdapter>(true)
                .SingleOrDefault(adapter => LocalFileId(adapter) == 196579859);
            SerializedObject setPanelObject = setPanelAdapter != null ? new SerializedObject(setPanelAdapter) : null;
            if (setPanelObject == null || setPanelObject.FindProperty("frameDisObj") != null)
                throw new InvalidOperationException("Reopened SetPanel view adapter must not serialize FPS visibility.");

            Button[] moreOptionButtons = moreOptionRoots[0].GetComponentsInChildren<Button>(true);
            int persistentCalls = 0;
            foreach (Button button in moreOptionButtons)
            {
                int count = button.onClick.GetPersistentEventCount();
                for (int index = 0; index < count; index++)
                {
                    persistentCalls++;
                    if (button.onClick.GetPersistentTarget(index) != setPanels[0] ||
                        string.IsNullOrEmpty(button.onClick.GetPersistentMethodName(index)))
                        throw new InvalidOperationException("A MoreOption persistent Button event no longer targets SetPanel component 6204.");
                }
            }
            if (persistentCalls != 19)
                throw new InvalidOperationException("Reopened MoreOption subtree must retain exactly 19 persistent Button events; found " + persistentCalls + ".");
        }

        private static long LocalFileId(UnityEngine.Object target)
        {
            string[] parts = GlobalObjectId.GetGlobalObjectIdSlow(target).ToString().Split('-');
            if (parts.Length < 3 || !long.TryParse(parts[parts.Length - 2], out long fileId))
                throw new InvalidOperationException("Could not resolve a stable scene fileID for " + target.name + ".");
            return fileId;
        }

        private static string FindYamlBlock(string yaml, int classId, long fileId, string missingMessage = null)
        {
            Match match = Regex.Match(yaml, @"(?ms)^--- !u!" + classId + @" &" + fileId + @"\r?\n.*?(?=^--- !u!|\z)");
            if (!match.Success)
                throw new InvalidOperationException(missingMessage ??
                    ("Could not find GameplayUI YAML block " + classId + "/" + fileId + "."));
            return match.Value;
        }
    }
}
