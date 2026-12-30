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
    /// Validates the AddUser view-binding boundary without changing profile behavior.
    /// </summary>
    public static class AddUserPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const long CanvasId = 914;
        private const long AddUserGameObjectId = 449;
        private const long AddUserComponentId = 5290;
        private const long AdapterComponentId = 196579839;
        private const long InputFieldId = 1952922996;
        private const long ErrorTextId = 83239908;
        private const string AdapterGuid = "5b8e0f3d7c2a4196b6d4e8f1027a5c93";

        [MenuItem("Tools/PvZ/Validate AddUser presentation port")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
            Debug.Log("[AddUserPresentationMigration] PASS: exact input/error bindings and both persistent AddUser Button events verified after scene reopen.");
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
                throw new InvalidOperationException("GameplayUI has unsaved in-memory changes; refusing to close it for AddUser disk-reopen validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            Scene temporaryAnchor = default(Scene);
            try
            {
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("AddUser validation dirtied GameplayUI; refusing to serialize unrelated scene data during a read-only audit.");
                if (SceneManager.sceneCount <= 1)
                    temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before AddUser disk-reopen validation.");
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

            Debug.Log("[AddUserPresentationMigration] PASS: GO449 adapter retains InputField 1952922996 and ErrorText 83239908; Confirm/Cancel events and disk-reopened scene identities verified.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type contract = typeof(IAddUserPresentation);
            Type adapter = typeof(AddUserPresentationAdapter);
            if (!contract.IsAssignableFrom(adapter) ||
                contract.GetProperty("InputField")?.PropertyType != typeof(UnityEngine.UI.InputField) ||
                contract.GetProperty("ErrorText")?.PropertyType != typeof(UnityEngine.UI.Text) ||
                adapter.GetField("inputField", flags)?.FieldType != typeof(UnityEngine.UI.InputField) ||
                adapter.GetField("errorText", flags)?.FieldType != typeof(UnityEngine.UI.Text) ||
                !adapter.GetField("inputField", flags).IsDefined(typeof(SerializeField), true) ||
                !adapter.GetField("errorText", flags).IsDefined(typeof(SerializeField), true) ||
                typeof(AddUser).GetField("inputField", flags) != null ||
                typeof(AddUser).GetField("Errortext", flags) != null ||
                typeof(AddUser).GetMethod("Confirm", flags)?.IsPublic != true ||
                typeof(AddUser).GetMethod("Cancel", flags)?.IsPublic != true)
                throw new InvalidOperationException("AddUser must keep its public Button commands while removing the two concrete serialized view fields.");

            string source = File.ReadAllText("Assets/Scripts/00_Core/AddUser.cs");
            string adapterSource = File.ReadAllText("Assets/Scripts/00_Core/AddUserPresentationAdapter.cs");
            if (!source.Contains("GetComponents<MonoBehaviour>()") ||
                !source.Contains("OfType<IAddUserPresentation>()") ||
                !source.Contains("presentation = providers[0];") ||
                !source.Contains("private InputField inputField =>") ||
                !source.Contains("private Text Errortext =>") ||
                adapterSource.Contains("Awake(") || adapterSource.Contains("OnEnable("))
                throw new InvalidOperationException("AddUser must resolve one same-object provider without adapter lifecycle ordering dependencies.");
        }

        private static void ValidateSavedSceneYaml()
        {
            string yaml = File.ReadAllText(ScenePath).Replace("\r\n", "\n").Replace('\r', '\n');
            string addUserObject = FindYamlBlock(yaml, 1, AddUserGameObjectId);
            string addUser = FindYamlBlock(yaml, 114, AddUserComponentId);
            string adapter = FindYamlBlock(yaml, 114, AdapterComponentId);
            if (!addUserObject.Contains("- component: {fileID: " + AdapterComponentId + "}") ||
                !Regex.IsMatch(addUser, @"(?m)^  m_GameObject: \{fileID: " + AddUserGameObjectId + @"\}$") ||
                !addUser.Contains("guid: 355e0184cbcd6013be9199542c87f39b") ||
                Regex.IsMatch(addUser, @"(?m)^  (inputField|Errortext):") ||
                !Regex.IsMatch(adapter, @"(?m)^  m_GameObject: \{fileID: " + AddUserGameObjectId + @"\}$") ||
                !adapter.Contains("guid: " + AdapterGuid) ||
                !Regex.IsMatch(adapter, @"(?m)^  inputField: \{fileID: " + InputFieldId + @"\}$") ||
                !Regex.IsMatch(adapter, @"(?m)^  errorText: \{fileID: " + ErrorTextId + @"\}$"))
                throw new InvalidOperationException("GameplayUI must attach the AddUser adapter to GO449 and preserve exact InputField/Text references.");

            MatchCollection calls = Regex.Matches(yaml,
                @"(?ms)^      - m_Target: \{fileID: " + AddUserComponentId + @"\}\r?\n        m_TargetAssemblyTypeName: AddUser, Assembly-CSharp\r?\n        m_MethodName: (?:Confirm|Cancel)\r?\n        m_Mode: 1\r?\n        m_Arguments:.*?\r?\n        m_CallState: 2$");
            if (calls.Count != 2 ||
                Regex.Matches(yaml, @"(?m)^        m_MethodName: (?:Confirm|Cancel)$").Count < 2)
                throw new InvalidOperationException("AddUser Confirm/Cancel persistent Button events must remain RuntimeOnly and target component 5290.");
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for AddUser presentation validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "Canvas");
            if (canvas == null || LocalFileId(canvas) != CanvasId)
                throw new InvalidOperationException("GameplayUI Canvas root identity changed.");

            AddUser[] controllers = canvas.GetComponentsInChildren<AddUser>(true);
            AddUserPresentationAdapter[] adapters = canvas.GetComponentsInChildren<AddUserPresentationAdapter>(true);
            IAddUserPresentation[] providers = canvas.GetComponentsInChildren<MonoBehaviour>(true)
                .OfType<IAddUserPresentation>().ToArray();
            if (controllers.Length != 1 || LocalFileId(controllers[0]) != AddUserComponentId ||
                LocalFileId(controllers[0].gameObject) != AddUserGameObjectId ||
                adapters.Length != 1 || LocalFileId(adapters[0]) != AdapterComponentId ||
                LocalFileId(adapters[0].gameObject) != AddUserGameObjectId ||
                providers.Length != 1 || !ReferenceEquals(providers[0], adapters[0]))
                throw new InvalidOperationException("Reopened GameplayUI must contain one AddUser controller and one same-object presentation provider on GO449.");

            SerializedObject serialized = new SerializedObject(adapters[0]);
            SerializedProperty input = serialized.FindProperty("inputField");
            SerializedProperty error = serialized.FindProperty("errorText");
            if (input == null || input.objectReferenceValue == null || LocalFileId(input.objectReferenceValue) != InputFieldId ||
                error == null || error.objectReferenceValue == null || LocalFileId(error.objectReferenceValue) != ErrorTextId)
                throw new InvalidOperationException("Reopened AddUser adapter bindings changed their original InputField/Text targets.");

            Button[] buttons = controllers[0].GetComponentsInChildren<Button>(true);
            int persistentCalls = 0;
            foreach (Button button in buttons)
            {
                for (int index = 0; index < button.onClick.GetPersistentEventCount(); index++)
                {
                    persistentCalls++;
                    if (button.onClick.GetPersistentTarget(index) != controllers[0] ||
                        (button.onClick.GetPersistentMethodName(index) != "Confirm" &&
                         button.onClick.GetPersistentMethodName(index) != "Cancel"))
                        throw new InvalidOperationException("An AddUser Button event no longer targets Confirm/Cancel on component 5290.");
                }
            }
            if (persistentCalls != 2)
                throw new InvalidOperationException("AddUser subtree must retain exactly two persistent Confirm/Cancel Button events.");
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
