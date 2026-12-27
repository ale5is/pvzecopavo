using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Validates the cached OutChat presenter contract and serialized bindings.
    /// </summary>
    public static class OutChatMessagePresentationRegistryMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string UIManagerGuid = "8fee9c72e836bc0b2aee6c80f9b602fb";
        private const string OutChatTextGroupGuid = "e0f4955e6d2dc1892de41250d376f548";
        private const string ChatTextPrefabGuid = "be2bbbedf8f3a19478081b8a11f7ae61";

        [MenuItem("Tools/PvZ/Validate OutChat cached presentation provider")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
            Debug.Log("[OutChatMessagePresentationRegistryMigration] PASS: OutChat source contract, cached provider discovery and serialized scene/prefab bindings are valid.");
        }

        public static void ValidateCurrentProject()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            if (!typeof(IOutChatMessagePresentation).IsAssignableFrom(typeof(OutChatTextGroup)) ||
                typeof(OutChatTextGroup).GetField("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) != null ||
                typeof(OutChatTextGroup).GetMethod("Awake", flags) != null)
                throw new InvalidOperationException("OutChatTextGroup still owns singleton lifecycle or does not implement its presentation contract.");

            MethodInfo managerAwake = typeof(UIManager).GetMethod("Awake", flags);
            MethodInfo managerDestroy = typeof(UIManager).GetMethod("OnDestroy", flags);
            if (managerAwake == null || managerDestroy == null ||
                typeof(UIManager).GetMethod("OnDisable", flags) != null ||
                typeof(UIManager).GetField("outChatMessagePresentationOwner", flags)?.FieldType != typeof(IOutChatMessagePresentation) ||
                typeof(UIManager).GetField("OutChatBox", flags) != null)
                throw new InvalidOperationException("UIManager must own OutChat registration through Awake/OnDestroy without a dead OutChatBox field.");

            string managerSource = System.IO.File.ReadAllText("Assets/Scripts/00_Core/UIManager.cs") + File.ReadAllText("Assets/Scripts/00_Core/UIManager.PresentationResolution.cs");
            string chatInputSource = System.IO.File.ReadAllText("Assets/Scripts/03_Multiplayer/ChatInput.cs").Replace("\r\n", "\n");
            string providerSource = System.IO.File.ReadAllText("Assets/Scripts/03_Multiplayer/OutChatTextGroup.cs");
            if (!managerSource.Contains("GetComponentsInChildren<MonoBehaviour>(true)") ||
                !managerSource.Contains("OfType<IOutChatMessagePresentation>()") ||
                !managerSource.Contains("ResolveOutChatMessagePresentation();") ||
                !managerSource.Contains("public IOutChatMessagePresentation OutChatMessagePresentation => outChatMessagePresentationOwner") ||
                managerSource.Contains("OutChatMessagePresentationRegistry") ||
                !chatInputSource.Contains("UIManager.Instance.ChatTextHistoryPresentation.InputContent(content);\n\t\tUIManager.Instance.OutChatMessagePresentation.InputContent(content);") ||
                !chatInputSource.Contains("UIManager.Instance.ChatTextHistoryPresentation.InputContent(content, color);\n\t\tUIManager.Instance.OutChatMessagePresentation.InputContent(content, color);") ||
                Regex.Matches(chatInputSource, @"UIManager\.Instance\.OutChatMessagePresentation\.InputContent\(").Count != 2 ||
                chatInputSource.Contains("OutChatTextGroup" + ".Instance") ||
                !providerSource.Contains("Instantiate(ChatTextPrefab, transform)") ||
                !providerSource.Contains("MaxMessages = 5") || !providerSource.Contains("MessageLifetime = 5f"))
                throw new InvalidOperationException("OutChat consumer ordering, overloads or existing message behavior changed.");

            string yaml = System.IO.File.ReadAllText(ScenePath);
            if (Regex.Matches(yaml, @"(?m)^  m_Script: \{fileID: 11500000, guid: " + OutChatTextGroupGuid + @",").Count != 1)
                throw new InvalidOperationException("GameplayUI must contain exactly one OutChatTextGroup provider component.");
            string manager = FindBlock(yaml, 114, 5764);
            string provider = FindBlock(yaml, 114, 6035);
            string providerObject = FindBlock(yaml, 1, 1200);
            string providerTransform = FindBlock(yaml, 224, 4652);
            string parent = FindBlock(yaml, 1, 771);
            string parentTransform = FindBlock(yaml, 224, 4359);
            if (!manager.Contains("guid: " + UIManagerGuid + ", type: 3}") ||
                !manager.Contains("m_GameObject: {fileID: 914}") ||
                Regex.IsMatch(manager, @"(?m)^  OutChatBox:") ||
                !provider.Contains("guid: " + OutChatTextGroupGuid + ", type: 3}") ||
                !provider.Contains("m_GameObject: {fileID: 1200}") ||
                !provider.Contains("ChatTextPrefab: {fileID: 1709254077376921, guid: " + ChatTextPrefabGuid + ", type: 3}") ||
                !providerObject.Contains("m_Name: ChatTextGroup") ||
                !providerObject.Contains("- component: {fileID: 6035}") ||
                !providerTransform.Contains("m_Father: {fileID: 4359}") ||
                !parent.Contains("m_Name: OutChatView") || !parent.Contains("m_IsActive: 1") ||
                !parent.Contains("- component: {fileID: 4359}") ||
                !parentTransform.Contains("m_Children:\n  - {fileID: 4652}"))
                throw new InvalidOperationException("GameplayUI OutChat provider identity, prefab binding or OutChatView parent relationship changed.");
            if (Regex.Matches(yaml, @"(?m)^  m_Target: \{fileID: 6035\}").Count != 0)
                throw new InvalidOperationException("A persistent UnityEvent unexpectedly targets OutChatTextGroup component 6035.");

            string prefabPath = AssetDatabase.GUIDToAssetPath(ChatTextPrefabGuid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null || prefab.GetComponent<ChatText>() == null)
                throw new InvalidOperationException("The original ChatTextPrefab asset no longer contains ChatText.");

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
