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
    /// Validates EditUser's exact local view adapter and persistent Button commands.
    /// </summary>
    public static class EditUserPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const long CanvasId = 914;
        private const long EditUserGameObjectId = 1061;
        private const long EditUserComponentId = 5904;
        private const long AdapterComponentId = 196579840;
        private const long InputFieldId = 1944933426;
        private const long ConfirmDeleteId = 1298;
        private const string AdapterGuid = "8e1b3c6a0f5d4492b7e8c3d2109a6f52";

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();
            ValidateSavedSceneYaml();

            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previousActiveScene == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved in-memory changes; refusing to close it for EditUser disk-reopen validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            Scene temporaryAnchor = default(Scene);
            try
            {
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("EditUser validation dirtied GameplayUI; refusing to serialize unrelated scene data during a read-only audit.");
                if (SceneManager.sceneCount <= 1)
                    temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before EditUser disk-reopen validation.");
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

            Debug.Log("[EditUserPresentationMigration] PASS: GO1061 adapter retains InputField 1944933426 and ConfirmDelete GO1298; five persistent EditUser Button events verified after scene reopen.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type contract = typeof(IEditUserPresentation);
            Type adapter = typeof(EditUserPresentationAdapter);
            FieldInfo input = adapter.GetField("inputField", flags);
            FieldInfo confirm = adapter.GetField("confirmDelete", flags);
            if (!contract.IsAssignableFrom(adapter) ||
                contract.GetProperty("InputField")?.PropertyType != typeof(InputField) ||
                contract.GetProperty("ConfirmDelete")?.PropertyType != typeof(GameObject) ||
                input?.FieldType != typeof(InputField) || confirm?.FieldType != typeof(GameObject) ||
                !input.IsDefined(typeof(SerializeField), true) || !confirm.IsDefined(typeof(SerializeField), true) ||
                typeof(EditUser).GetField("inputField", flags) != null ||
                typeof(EditUser).GetField("ConfirmDelete", flags) != null ||
                typeof(EditUser).GetMethod("SetPlayerName", flags)?.IsPublic != true)
                throw new InvalidOperationException("EditUser must expose its input/delete-panel bindings only through IEditUserPresentation and keep SetPlayerName as the ChooseSave facade.");

            string controller = File.ReadAllText("Assets/Scripts/00_Core/EditUser.cs");
            string chooseSave = File.ReadAllText("Assets/Scripts/00_Core/ChooseSave.cs");
            string chooseSaveAdapter = File.ReadAllText("Assets/Scripts/00_Core/ChooseSavePresentationAdapter.cs");
            string adapterSource = File.ReadAllText("Assets/Scripts/00_Core/EditUserPresentationAdapter.cs");
            if (!controller.Contains("OfType<IEditUserPresentation>()") ||
                !controller.Contains("presentation = providers[0];") ||
                !chooseSave.Contains("presentation.ShowEditUser(") ||
                chooseSave.Contains("EditUser.inputField") ||
                !chooseSaveAdapter.Contains("editUser.SetPlayerName(playerName)") ||
                adapterSource.Contains("Awake(") || adapterSource.Contains("OnEnable("))
                throw new InvalidOperationException("EditUser must resolve one same-object provider without leaking InputField to ChooseSave or depending on adapter lifecycle order.");
        }

        private static void ValidateSavedSceneYaml()
        {
            string yaml = File.ReadAllText(ScenePath).Replace("\r\n", "\n").Replace('\r', '\n');
            string gameObject = FindYamlBlock(yaml, 1, EditUserGameObjectId);
            string controller = FindYamlBlock(yaml, 114, EditUserComponentId);
            string adapter = FindYamlBlock(yaml, 114, AdapterComponentId);
            if (!gameObject.Contains("- component: {fileID: " + AdapterComponentId + "}") ||
                !controller.Contains("guid: d0ce1f07496a95dadf2d0fd390a06d44") ||
                Regex.IsMatch(controller, @"(?m)^  (?:ConfirmDelete|inputField):") ||
                !adapter.Contains("guid: " + AdapterGuid) ||
                !Regex.IsMatch(adapter, @"(?m)^  m_GameObject: \{fileID: " + EditUserGameObjectId + @"\}$") ||
                !Regex.IsMatch(adapter, @"(?m)^  inputField: \{fileID: " + InputFieldId + @"\}$") ||
                !Regex.IsMatch(adapter, @"(?m)^  confirmDelete: \{fileID: " + ConfirmDeleteId + @"\}$"))
                throw new InvalidOperationException("GameplayUI must attach the EditUser adapter to GO1061 and preserve its exact InputField/ConfirmDelete references.");

            string[] methods = { "EditConfirm", "EditCancel", "OpenDelete", "DeleteConfirm", "DeleteCancel" };
            foreach (string method in methods)
            {
                string pattern = @"(?ms)^      - m_Target: \{fileID: " + EditUserComponentId + @"\}\r?\n" +
                    @"        m_TargetAssemblyTypeName: EditUser, Assembly-CSharp\r?\n" +
                    @"        m_MethodName: " + Regex.Escape(method) + @"\r?\n" +
                    @"        m_Mode: 1\r?\n        m_Arguments:.*?\r?\n        m_CallState: 2$";
                if (!Regex.IsMatch(yaml, pattern))
                    throw new InvalidOperationException("EditUser persistent Button event was not preserved: " + method);
            }
            if (Regex.Matches(yaml, @"(?m)^        m_MethodName: (?:EditConfirm|EditCancel|OpenDelete|DeleteConfirm|DeleteCancel)$").Count != 5)
                throw new InvalidOperationException("EditUser must retain exactly five persistent Button event methods.");
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for EditUser presentation validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "Canvas");
            if (canvas == null || LocalFileId(canvas) != CanvasId)
                throw new InvalidOperationException("GameplayUI Canvas root identity changed.");

            EditUser[] controllers = canvas.GetComponentsInChildren<EditUser>(true);
            EditUserPresentationAdapter[] adapters = canvas.GetComponentsInChildren<EditUserPresentationAdapter>(true);
            IEditUserPresentation[] providers = canvas.GetComponentsInChildren<MonoBehaviour>(true)
                .OfType<IEditUserPresentation>().ToArray();
            if (controllers.Length != 1 || LocalFileId(controllers[0]) != EditUserComponentId ||
                LocalFileId(controllers[0].gameObject) != EditUserGameObjectId ||
                adapters.Length != 1 || LocalFileId(adapters[0]) != AdapterComponentId ||
                LocalFileId(adapters[0].gameObject) != EditUserGameObjectId ||
                providers.Length != 1 || !ReferenceEquals(providers[0], adapters[0]))
                throw new InvalidOperationException("Reopened GameplayUI must contain one EditUser controller and one same-object presentation provider on GO1061.");

            SerializedObject serialized = new SerializedObject(adapters[0]);
            SerializedProperty input = serialized.FindProperty("inputField");
            SerializedProperty confirm = serialized.FindProperty("confirmDelete");
            if (input == null || input.objectReferenceValue == null || LocalFileId(input.objectReferenceValue) != InputFieldId ||
                confirm == null || confirm.objectReferenceValue == null || LocalFileId(confirm.objectReferenceValue) != ConfirmDeleteId)
                throw new InvalidOperationException("Reopened EditUser adapter bindings changed their original InputField/ConfirmDelete targets.");

            Button[] buttons = controllers[0].GetComponentsInChildren<Button>(true);
            string[] expected = { "EditConfirm", "EditCancel", "OpenDelete", "DeleteConfirm", "DeleteCancel" };
            int count = 0;
            foreach (Button button in buttons)
            {
                for (int index = 0; index < button.onClick.GetPersistentEventCount(); index++)
                {
                    count++;
                    if (button.onClick.GetPersistentTarget(index) != controllers[0] ||
                        !expected.Contains(button.onClick.GetPersistentMethodName(index)))
                        throw new InvalidOperationException("An EditUser Button event no longer targets one of the original five EditUser commands.");
                }
            }
            if (count != expected.Length)
                throw new InvalidOperationException("EditUser subtree must retain exactly five persistent Button events.");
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
