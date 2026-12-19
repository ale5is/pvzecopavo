using System;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Pavo.EditorAudit
{
    internal sealed class ChatHistoryRegistryTestProvider : IChatTextHistoryPresentation
    {
        public int PlainCalls { get; private set; }
        public int ColoredCalls { get; private set; }
        public void InputContent(string content) => PlainCalls++;
        public void InputContent(string content, Color32 color) => ColoredCalls++;
    }

    /// <summary>
    /// Validates the persistent chat-history provider, registry and serialized bindings.
    /// Runtime prefab delivery is covered by ChatTextHistoryPresentationPlayModeSmokeTest.
    /// </summary>
    public static class ChatTextHistoryPresentationRegistryMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string UIManagerGuid = "8fee9c72e836bc0b2aee6c80f9b602fb";
        private const string ChatTextGroupGuid = "51d631f470f1b7d346e3fa4db9f5b26a";
        private const string ChatTextPrefabGuid = "be2bbbedf8f3a19478081b8a11f7ae61";
        private const string ChatTextGroupAdapterGuid = "b61e3a5c7d9f4b2a8c0e1f3d5a7b9c42";

        [MenuItem("Tools/PvZ/Validate ChatText history presentation registry")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
            Debug.Log("[ChatTextHistoryPresentationRegistryMigration] PASS: chat history contract, registry lifecycle and serialized scene/prefab bindings are valid.");
        }

        public static void ValidateCurrentProject()
        {
            const BindingFlags instanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            if (!typeof(IChatTextHistoryPresentation).IsAssignableFrom(typeof(ChatTextGroup)) ||
                typeof(ChatTextGroup).GetField("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) != null)
                throw new InvalidOperationException("ChatTextGroup must implement the history contract and have no singleton Instance field.");

            if (typeof(ChatTextGroup).GetField("rectTransform", instanceFlags) != null ||
                typeof(ChatTextGroup).GetField("ChatTextPrefab", instanceFlags) != null ||
                typeof(ChatTextGroup).GetField("view", instanceFlags)?.FieldType != typeof(IChatTextGroupView) ||
                !typeof(IChatTextGroupView).IsAssignableFrom(typeof(ChatTextGroupPresentationAdapter)))
                throw new InvalidOperationException("ChatTextGroup must resolve its serialized view through the same-object adapter.");

            MethodInfo managerAwake = typeof(UIManager).GetMethod("Awake", instanceFlags);
            MethodInfo managerDestroy = typeof(UIManager).GetMethod("OnDestroy", instanceFlags);
            if (managerAwake == null || managerDestroy == null ||
                typeof(UIManager).GetMethod("OnDisable", instanceFlags) != null ||
                typeof(UIManager).GetField("chatTextHistoryPresentationOwner", instanceFlags)?.FieldType != typeof(IChatTextHistoryPresentation))
                throw new InvalidOperationException("UIManager must own history registration through Awake/OnDestroy only.");

            string managerSource = System.IO.File.ReadAllText("Assets/Scripts/00_Core/UIManager.cs");
            string chatInputSource = System.IO.File.ReadAllText("Assets/Scripts/03_Multiplayer/ChatInput.cs").Replace("\r\n", "\n");
            string providerSource = System.IO.File.ReadAllText("Assets/Scripts/03_Multiplayer/ChatTextGroup.cs");
            string awakeSource = ExtractMethod(providerSource, "private void Awake()");
            if (!awakeSource.Contains("OfType<IChatTextGroupView>().ToArray()") || !awakeSource.Contains("providers.Length == 1") || awakeSource.Contains("Instance") ||
                !managerSource.Contains("GetComponentsInChildren<MonoBehaviour>(true)") ||
                !managerSource.Contains("OfType<IChatTextHistoryPresentation>()") ||
                !managerSource.Contains("ChatTextHistoryPresentationRegistry.Register") ||
                !managerSource.Contains("ChatTextHistoryPresentationRegistry.Unregister(chatTextHistoryPresentationOwner)"))
                throw new InvalidOperationException("ChatTextGroup Awake fallback or UIManager inactive-inclusive owner lifecycle changed.");

            if (!chatInputSource.Contains("ChatTextHistoryPresentationRegistry.Current.InputContent(content);\n\t\tOutChatMessagePresentationRegistry.Current.InputContent(content);") ||
                !chatInputSource.Contains("ChatTextHistoryPresentationRegistry.Current.InputContent(content, color);\n\t\tOutChatMessagePresentationRegistry.Current.InputContent(content, color);") ||
                Regex.Matches(chatInputSource, @"ChatTextHistoryPresentationRegistry\.Current\.InputContent\(").Count != 2 ||
                chatInputSource.Contains("ChatTextGroup" + ".Instance"))
                throw new InvalidOperationException("ChatInput must dispatch both history overloads before OutChat and preserve Color32.");

            RequireProviderBehavior(providerSource);
            ValidateSceneBindings();
            ValidateRegistryLifecycle();
        }

        private static void RequireProviderBehavior(string source)
        {
            source = source.Replace("\r\n", "\n").Replace("\r", "\n");
            string[] required = {
                "MaxMessages = 20", "BaseHeight = 400f", "LineHeight = 50f",
                "InputCompat.GetAxis(\"Mouse ScrollWheel\")", "Canvas.ForceUpdateCanvases()",
                "Mathf.CeilToInt", "Mathf.Clamp", "-225f", "LineHeight * scrollNum",
                "while (chatTexts.Count > MaxMessages)", "Instantiate(view.ChatTextPrefab)",
                "component.transform.SetParent(\n            transform,\n            false", "component.GetContent(content, color)",
                "public void Clear()", "chatTexts.Clear()", "scroll = 0", "scrollNum = 0"
            };
            if (required.Any(value => !source.Contains(value)))
                throw new InvalidOperationException("ChatTextGroup message cap, prefab parenting, content, scroll/layout or Clear behavior changed.");
        }

        private static void ValidateSceneBindings()
        {
            string yaml = System.IO.File.ReadAllText(ScenePath);
            if (Regex.Matches(yaml, @"(?m)^  m_Script: \{fileID: 11500000, guid: " + ChatTextGroupGuid + @",").Count != 1)
                throw new InvalidOperationException("GameplayUI must contain exactly one ChatTextGroup history provider.");
            if (Regex.Matches(yaml, @"(?m)^  m_Script: \{fileID: 11500000, guid: " + ChatTextGroupAdapterGuid + @",").Count != 1)
                throw new InvalidOperationException("GameplayUI must contain exactly one ChatTextGroup view adapter.");

            string manager = FindBlock(yaml, 114, 5764);
            string provider = FindBlock(yaml, 114, 5116);
            string adapter = FindBlock(yaml, 114, 196579851);
            string providerObject = FindBlock(yaml, 1, 259);
            string providerTransform = FindBlock(yaml, 224, 4016);
            string viewport = FindBlock(yaml, 1, 1166);
            string viewportTransform = FindBlock(yaml, 224, 4630);
            string chatbox = FindBlock(yaml, 1, 310);
            string chatboxTransform = FindBlock(yaml, 224, 4047);
            string canvas = FindBlock(yaml, 1, 914);
            string canvasTransform = FindBlock(yaml, 224, 4458);

            if (!manager.Contains("guid: " + UIManagerGuid + ", type: 3}") || !manager.Contains("m_GameObject: {fileID: 914}") ||
                !provider.Contains("guid: " + ChatTextGroupGuid + ", type: 3}") || !provider.Contains("m_GameObject: {fileID: 259}") ||
                provider.Contains("rectTransform:") || provider.Contains("ChatTextPrefab:") ||
                !adapter.Contains("guid: " + ChatTextGroupAdapterGuid + ", type: 3}") ||
                !adapter.Contains("m_GameObject: {fileID: 259}") ||
                !adapter.Contains("rectTransform: {fileID: 4016}") ||
                !adapter.Contains("chatTextPrefab: {fileID: 1709254077376921, guid: " + ChatTextPrefabGuid + ", type: 3}") ||
                !providerObject.Contains("m_Name: ChatTextGroup") || !providerObject.Contains("- component: {fileID: 5116}") ||
                !providerObject.Contains("- component: {fileID: 196579851}") ||
                !providerTransform.Contains("m_GameObject: {fileID: 259}") || !providerTransform.Contains("m_Father: {fileID: 4630}") ||
                !viewport.Contains("m_Name: ViewPort") || !viewportTransform.Contains("m_GameObject: {fileID: 1166}") ||
                !viewportTransform.Contains("m_Father: {fileID: 4047}") || !viewportTransform.Contains("- {fileID: 4016}") ||
                !chatbox.Contains("m_Name: Chatbox") || !chatboxTransform.Contains("m_GameObject: {fileID: 310}") ||
                !chatboxTransform.Contains("m_Father: {fileID: 4458}") || !chatboxTransform.Contains("- {fileID: 4630}") ||
                !canvas.Contains("m_Name: Canvas") || !canvas.Contains("- component: {fileID: 5764}") ||
                !canvasTransform.Contains("m_GameObject: {fileID: 914}") || !canvasTransform.Contains("- {fileID: 4047}") ||
                !chatbox.Contains("m_IsActive: 1") || !providerObject.Contains("m_IsActive: 1"))
                throw new InvalidOperationException("GameplayUI ChatTextGroup GO/component/Transform hierarchy or prefab reference changed.");

            string prefabPath = AssetDatabase.GUIDToAssetPath(ChatTextPrefabGuid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null || prefab.GetComponent<ChatText>() == null)
                throw new InvalidOperationException("The original ChatTextPrefab asset no longer contains ChatText.");
        }

        private static void ValidateRegistryLifecycle()
        {
            IChatTextHistoryPresentation previous = ChatTextHistoryPresentationRegistry.Current;
            ChatHistoryRegistryTestProvider first = new ChatHistoryRegistryTestProvider();
            ChatHistoryRegistryTestProvider second = new ChatHistoryRegistryTestProvider();
            try
            {
                ChatTextHistoryPresentationRegistry.Unregister(previous);
                if (!ChatTextHistoryPresentationRegistry.Register(first) || ChatTextHistoryPresentationRegistry.Register(second) ||
                    !ReferenceEquals(ChatTextHistoryPresentationRegistry.Current, first))
                    throw new InvalidOperationException("Chat history registry did not reject a second provider.");
                ChatTextHistoryPresentationRegistry.Unregister(second);
                ChatTextHistoryPresentationRegistry.Current.InputContent("plain");
                ChatTextHistoryPresentationRegistry.Current.InputContent("colored", new Color32(1, 2, 3, 4));
                if (first.PlainCalls != 1 || first.ColoredCalls != 1 || second.PlainCalls != 0)
                    throw new InvalidOperationException("Chat history registry did not dispatch both overloads to its owner.");
                ChatTextHistoryPresentationRegistry.Unregister(first);
                if (ChatTextHistoryPresentationRegistry.Current != null || !ChatTextHistoryPresentationRegistry.Register(second))
                    throw new InvalidOperationException("Chat history provider could not be replaced after identity-safe teardown.");
                MethodInfo reset = typeof(ChatTextHistoryPresentationRegistry).GetMethod(
                    "ResetForSubsystemRegistration", BindingFlags.Static | BindingFlags.NonPublic);
                if (reset == null)
                    throw new InvalidOperationException("Chat history registry has no subsystem reset.");
                reset.Invoke(null, null);
                if (ChatTextHistoryPresentationRegistry.Current != null)
                    throw new InvalidOperationException("Chat history registry retained a provider across subsystem registration.");
            }
            finally
            {
                ChatTextHistoryPresentationRegistry.Unregister(ChatTextHistoryPresentationRegistry.Current);
                if (previous is UnityEngine.Object previousObject && previousObject == null)
                    previous = null;
                if (previous != null)
                    ChatTextHistoryPresentationRegistry.Register(previous);
            }
        }

        private static string ExtractMethod(string source, string signature)
        {
            int start = source.IndexOf(signature, StringComparison.Ordinal);
            if (start < 0)
                throw new InvalidOperationException("Could not find method " + signature);
            int end = source.IndexOf("\n    }", start, StringComparison.Ordinal);
            if (end < 0)
                throw new InvalidOperationException("Could not find end of method " + signature);
            return source.Substring(start, end - start);
        }

        private static string FindBlock(string yaml, int classId, long fileId)
        {
            Match match = Regex.Match(yaml, @"(?ms)^--- !u!" + classId + @" &" + fileId + @"\r?\n.*?(?=^--- !u!|\z)");
            if (!match.Success)
                throw new InvalidOperationException("Could not find GameplayUI YAML block " + classId + "/" + fileId + ".");
            return match.Value;
        }
    }
}
