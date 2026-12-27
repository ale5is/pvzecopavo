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
    /// Validates the ChatInput controller's same-object InputField presentation binding.
    /// </summary>
    public static class ChatInputPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const long CanvasId = 914;
        private const long UIManagerComponentId = 5764;
        private const long ChatInputGameObjectId = 2015389939;
        private const long ChatInputComponentId = 2015389941;
        private const long AdapterComponentId = 196579842;
        private const long InputFieldComponentId = 2015389942;
        private const string AdapterGuid = "e46a8b0d3f7c4291b5e6d8a2039c7f14";

        public static void ValidateCurrentProject()
        {
            ValidateCommandParserBehavior();
            ValidateSourceContract();
            ValidateSavedSceneYaml();

            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previousActiveScene == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved in-memory changes; refusing to close it for ChatInput disk-reopen validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            Scene temporaryAnchor = default(Scene);
            try
            {
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("ChatInput validation dirtied GameplayUI; refusing to serialize unrelated scene data during a read-only audit.");
                if (SceneManager.sceneCount <= 1)
                    temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before ChatInput disk-reopen validation.");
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

            Debug.Log("[ChatInputPresentationMigration] PASS: GO2015389939 adapter retains the original InputField component 2015389942 after scene reopen.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type contract = typeof(IChatInputPresentation);
            Type adapter = typeof(ChatInputPresentationAdapter);
            FieldInfo input = adapter.GetField("inputField", flags);
            if (!contract.IsAssignableFrom(adapter) ||
                contract.GetProperty("InputField")?.PropertyType != typeof(InputField) ||
                input?.FieldType != typeof(InputField) || !input.IsDefined(typeof(SerializeField), true) ||
                typeof(ChatInput).GetField("InputField", flags) != null ||
                typeof(UIManager).GetField("chatInput", flags) != null ||
                typeof(UIManager).GetProperty("chatInput", flags)?.PropertyType != typeof(ChatInput))
                throw new InvalidOperationException("ChatInput must expose the InputField only through its adapter and UIManager must resolve the controller through its existing singleton.");
            if (typeof(ChatInput).GetMethod("FocusInputField", flags)?.IsPublic != true)
                throw new InvalidOperationException("ChatInput must keep its public focus command for UIManager callers.");
            if (typeof(ChatInput).GetMethod("HideInputField", flags)?.IsPublic != true ||
                typeof(ChatInput).GetField("inputCanvasGroup", flags)?.FieldType != typeof(CanvasGroup))
                throw new InvalidOperationException("ChatInput must hide the input visuals through a CanvasGroup without disabling its controller GameObject.");

            string controller = File.ReadAllText("Assets/Scripts/03_Multiplayer/ChatInput.cs");
            string adapterSource = File.ReadAllText("Assets/Scripts/03_Multiplayer/ChatInputPresentationAdapter.cs");
            string uiManager = File.ReadAllText("Assets/Scripts/00_Core/UIManager.cs") + File.ReadAllText("Assets/Scripts/00_Core/UIManager.PresentationResolution.cs");
            if (!controller.Contains("OfType<IChatInputPresentation>()") ||
                !controller.Contains("presentation = providers[0];") ||
                !controller.Contains("private InputField InputField =>") ||
                !controller.Contains("SetInputVisible(UIManager.Instance != null && UIManager.Instance.IsChatBoxOpen);") ||
                !controller.Contains("inputCanvasGroup.alpha = visible ? 1f : 0f;") ||
                !controller.Contains("InputField.DeactivateInputField();") ||
                !controller.Contains("ChatCommandParser.Parse(InputText)") ||
                controller.Contains("switch (array[0].ToLower())") ||
                controller.Contains("InputField.gameObject.SetActive(false)") ||
                !adapterSource.Contains("IChatInputPresentation.InputField => inputField") ||
                adapterSource.Contains("Awake(") || adapterSource.Contains("OnEnable("))
                throw new InvalidOperationException("ChatInput must resolve one same-object provider without adapter lifecycle-order dependencies.");
            if (!uiManager.Contains("private ChatInput chatInput => ChatInput.Instance;") ||
                !uiManager.Contains("chatInput.FocusInputField()") ||
                !uiManager.Contains("chatInput.HideInputField()") || uiManager.Contains("chatInput.InputField") ||
                Regex.IsMatch(uiManager, @"(?m)^\s*\[SerializeField\]\s+public\s+ChatInput\s+chatInput\s*;") ||
                Regex.IsMatch(uiManager, @"(?m)^\s*\[SerializeField\]\s+public\s+GameObject\s+(?:ChatBox|OutChatBox)\s*;"))
                throw new InvalidOperationException("UIManager must resolve ChatInput through its singleton and must not retain obsolete chat serialized bindings.");
        }

        private static void ValidateCommandParserBehavior()
        {
            string[] names =
            {
                "test", "sun", "summon", "time", "cd", "weather", "fill", "msg", "kick",
                "kill", "gamerule", "win", "card", "open", "money", "unlock", "create"
            };
            ChatCommandKind[] kinds =
            {
                ChatCommandKind.Test, ChatCommandKind.Sun, ChatCommandKind.Summon, ChatCommandKind.Time,
                ChatCommandKind.Cooldown, ChatCommandKind.Weather, ChatCommandKind.Fill, ChatCommandKind.Message,
                ChatCommandKind.Kick, ChatCommandKind.Kill, ChatCommandKind.GameRule, ChatCommandKind.Win,
                ChatCommandKind.Card, ChatCommandKind.Open, ChatCommandKind.Money, ChatCommandKind.Unlock,
                ChatCommandKind.Create
            };

            for (int i = 0; i < names.Length; i++)
            {
                ParsedChatCommand parsed = ChatCommandParser.Parse("/" + names[i] + " arg");
                if (parsed.Kind != kinds[i] || parsed.Arguments.Length != 2 ||
                    parsed.Arguments[0] != names[i] || parsed.Arguments[1] != "arg")
                    throw new InvalidOperationException("Slash command mapping changed for /" + names[i] + ".");
            }

            ParsedChatCommand mixedCase = ChatCommandParser.Parse("/TeSt alpha");
            ParsedChatCommand repeatedSpaces = ChatCommandParser.Parse("/test  alpha");
            ParsedChatCommand unknown = ChatCommandParser.Parse("/not-a-command arg");
            ParsedChatCommand empty = ChatCommandParser.Parse("/");
            if (mixedCase.Kind != ChatCommandKind.Test || repeatedSpaces.Arguments.Length != 3 ||
                repeatedSpaces.Arguments[1] != string.Empty || unknown.Kind != ChatCommandKind.Unknown ||
                empty.Kind != ChatCommandKind.Unknown)
                throw new InvalidOperationException("Slash command casing, empty argument slots or unknown-command behavior changed.");
        }

        private static void ValidateSavedSceneYaml()
        {
            string yaml = File.ReadAllText(ScenePath).Replace("\r\n", "\n").Replace('\r', '\n');
            string gameObject = FindYamlBlock(yaml, 1, ChatInputGameObjectId);
            string controller = FindYamlBlock(yaml, 114, ChatInputComponentId);
            string uiManager = FindYamlBlock(yaml, 114, UIManagerComponentId);
            string adapter = FindYamlBlock(yaml, 114, AdapterComponentId);
            if (!gameObject.Contains("- component: {fileID: " + AdapterComponentId + "}") ||
                !controller.Contains("guid: 1d6426bb21f22f0f16a425102bd671d9") ||
                Regex.IsMatch(controller, @"(?m)^  InputField:") ||
                Regex.IsMatch(uiManager, @"(?m)^  (?:chatInput|ChatBox|OutChatBox):") ||
                !adapter.Contains("guid: " + AdapterGuid) ||
                !Regex.IsMatch(adapter, @"(?m)^  m_GameObject: \{fileID: " + ChatInputGameObjectId + @"\}$") ||
                !Regex.IsMatch(adapter, @"(?m)^  inputField: \{fileID: " + InputFieldComponentId + @"\}$"))
                throw new InvalidOperationException("GameplayUI must attach the ChatInput adapter to GO2015389939 and preserve InputField component 2015389942.");
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for ChatInput presentation validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "Canvas");
            if (canvas == null || LocalFileId(canvas) != CanvasId)
                throw new InvalidOperationException("GameplayUI Canvas root identity changed.");

            ChatInput[] controllers = canvas.GetComponentsInChildren<ChatInput>(true);
            ChatInputPresentationAdapter[] adapters = canvas.GetComponentsInChildren<ChatInputPresentationAdapter>(true);
            IChatInputPresentation[] providers = canvas.GetComponentsInChildren<MonoBehaviour>(true)
                .OfType<IChatInputPresentation>().ToArray();
            if (controllers.Length != 1 || LocalFileId(controllers[0]) != ChatInputComponentId ||
                LocalFileId(controllers[0].gameObject) != ChatInputGameObjectId ||
                adapters.Length != 1 || LocalFileId(adapters[0]) != AdapterComponentId ||
                LocalFileId(adapters[0].gameObject) != ChatInputGameObjectId ||
                providers.Length != 1 || !ReferenceEquals(providers[0], adapters[0]))
                throw new InvalidOperationException("Reopened GameplayUI must contain one ChatInput controller and one same-object provider on GO2015389939.");

            SerializedObject serialized = new SerializedObject(adapters[0]);
            SerializedProperty input = serialized.FindProperty("inputField");
            if (input == null || input.objectReferenceValue == null ||
                LocalFileId(input.objectReferenceValue) != InputFieldComponentId)
                throw new InvalidOperationException("Reopened ChatInput adapter no longer points to the original InputField component.");
        }

        private static long LocalFileId(UnityEngine.Object target)
        {
            string[] parts = GlobalObjectId.GetGlobalObjectIdSlow(target).ToString().Split('-');
            if (parts.Length < 3 || !long.TryParse(parts[parts.Length - 2], out long fileId))
                throw new InvalidOperationException("Could not resolve a stable scene fileID for " + target.name + ".");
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
