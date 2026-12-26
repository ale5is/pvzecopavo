using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    public static class CodeUIPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const long CodeButtonGameObjectId = 205016628;
        private const long CodeUIComponentId = 205016629;
        private const long AdapterComponentId = 196579845;
        private const long CodeTextComponentId = 1173420129;
        private const string CodeUIGuid = "4b92de0d9cda35a4a95a9b6696169afb";
        private const string AdapterGuid = "9d2a5f8e7c1b4a63a0e9d5f2b8c7e614";

        public static void ValidateCurrentProject()
        {
            Type contract = typeof(ICodeUIPresentation);
            Type controller = typeof(CodeUI);
            Type adapter = typeof(CodeUIPresentationAdapter);
            if (!contract.IsAssignableFrom(adapter) ||
                controller.GetField("codeText", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) != null ||
                controller.GetField("presentation", BindingFlags.Instance | BindingFlags.NonPublic)?.FieldType != contract ||
                adapter.GetField("codeText", BindingFlags.Instance | BindingFlags.NonPublic)?.FieldType != typeof(TMPro.TMP_Text))
                throw new InvalidOperationException("CodeUI text binding must be owned by its same-object presentation adapter.");

            string source = File.ReadAllText("Assets/Scripts/03_Multiplayer/OnlineNetcode/CodeUI.cs");
            if (!source.Contains("OfType<ICodeUIPresentation>().ToArray()") ||
                !source.Contains("copyButton.onClick.AddListener(CopyCode)") ||
                !source.Contains("copyButton.onClick.RemoveListener(CopyCode)") ||
                !source.Contains("CancelRestoreCoroutine()") ||
                !source.Contains("presentation.Text = copiedText"))
                throw new InvalidOperationException("CodeUI copy-button and restore-coroutine lifecycle must remain intact.");

            ValidateYaml();
            Scene previous = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previous == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved changes; refusing to close it for CodeUI validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            Scene anchor = default(Scene);
            try
            {
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("CodeUIPresentationMigration validation dirtied GameplayUI; refusing to serialize unrelated scene data during a read-only audit.");
                if (SceneManager.sceneCount <= 1)
                    anchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before CodeUI disk-reopen validation.");
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                ValidateLoadedScene(scene);
            }
            finally
            {
                if (!wasLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
                if (anchor.IsValid() && anchor.isLoaded)
                    EditorSceneManager.CloseScene(anchor, true);
                if (wasLoaded && wasActive && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.SetActiveScene(scene);
                else if (previous.IsValid() && previous.isLoaded)
                    EditorSceneManager.SetActiveScene(previous);
            }
            Debug.Log("[CodeUIPresentationMigration] PASS: CodeUI 205016629 keeps its Button/coroutine lifecycle and uses same-object adapter 196579845 for the original TMP text.");
        }

        private static void ValidateYaml()
        {
            string yaml = File.ReadAllText(ScenePath);
            string go = Block(yaml, 1, CodeButtonGameObjectId);
            string code = Block(yaml, 114, CodeUIComponentId);
            string adapter = Block(yaml, 114, AdapterComponentId);
            if (!go.Contains("- component: {fileID: " + AdapterComponentId + "}") ||
                !code.Contains("guid: " + CodeUIGuid) || Regex.IsMatch(code, @"(?m)^  codeText:") ||
                !adapter.Contains("guid: " + AdapterGuid) ||
                !Regex.IsMatch(adapter, @"(?m)^  m_GameObject: \{fileID: " + CodeButtonGameObjectId + @"\}$") ||
                !Regex.IsMatch(adapter, @"(?m)^  codeText: \{fileID: " + CodeTextComponentId + @"\}$"))
                throw new InvalidOperationException("CodeButton YAML must preserve the original CodeUI and TMP_Text identities while moving only the text binding.");
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for CodeUI validation.");
            GameObject root = scene.GetRootGameObjects().SingleOrDefault(item => item.name == "Canvas");
            Transform button = root != null ? root.transform.Find("CodeButton") : null;
            CodeUI controller = button != null ? button.GetComponent<CodeUI>() : null;
            CodeUIPresentationAdapter[] providers = button != null ? button.GetComponents<CodeUIPresentationAdapter>() : Array.Empty<CodeUIPresentationAdapter>();
            ICodeUIPresentation[] contracts = button != null ? button.GetComponents<MonoBehaviour>().OfType<ICodeUIPresentation>().ToArray() : Array.Empty<ICodeUIPresentation>();
            if (root == null || button == null || controller == null || providers.Length != 1 || contracts.Length != 1 ||
                LocalId(button.gameObject) != CodeButtonGameObjectId || LocalId(controller) != CodeUIComponentId ||
                LocalId(providers[0]) != AdapterComponentId || !ReferenceEquals(contracts[0], providers[0]))
                throw new InvalidOperationException("Reopened CodeButton must retain one CodeUI and one same-object presentation adapter.");
            SerializedObject serialized = new SerializedObject(providers[0]);
            SerializedProperty text = serialized.FindProperty("codeText");
            if (text == null || text.objectReferenceValue == null || LocalId(text.objectReferenceValue) != CodeTextComponentId)
                throw new InvalidOperationException("CodeUI adapter no longer points to the original TMP_Text component.");
        }

        private static long LocalId(UnityEngine.Object target)
        {
            string[] parts = GlobalObjectId.GetGlobalObjectIdSlow(target).ToString().Split('-');
            if (parts.Length < 3 || !long.TryParse(parts[parts.Length - 2], out long id))
                throw new InvalidOperationException("Could not resolve a stable scene fileID for " + target.name + ".");
            return id;
        }

        private static string Block(string yaml, int classId, long fileId)
        {
            Match match = Regex.Match(yaml, @"(?ms)^--- !u!" + classId + @" &" + fileId + @"\r?\n.*?(?=^--- !u!|\z)");
            if (!match.Success)
                throw new InvalidOperationException("Missing GameplayUI YAML block " + classId + "/" + fileId + ".");
            return match.Value;
        }
    }
}
