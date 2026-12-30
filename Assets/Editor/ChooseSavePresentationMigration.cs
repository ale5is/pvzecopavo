using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Validates the profile-selection controller's exact Canvas-owned view boundary.
    /// </summary>
    public static class ChooseSavePresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const long CanvasId = 914;
        private const long ChooseSaveComponentId = 1776070183;
        private const long AdapterComponentId = 196579841;
        private const long ContentId = 1075;
        private const long AddUserComponentId = 5290;
        private const long EditUserComponentId = 5904;
        private const long ShowCanvasId = 383;
        private const long SaveOptionPrefabId = 1709254077376921;
        private const string SaveOptionPrefabGuid = "b4fb95f620e442b43bb75532b577e204";
        private const string AdapterGuid = "b13e5f9d2a7c4486c0e1d3f4259b8a76";

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();
            ValidateSavedSceneYaml();

            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previousActiveScene == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved in-memory changes; refusing to close it for ChooseSave disk-reopen validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            Scene temporaryAnchor = default(Scene);
            try
            {
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("ChooseSave validation dirtied GameplayUI; refusing to serialize unrelated scene data during a read-only audit.");
                if (SceneManager.sceneCount <= 1)
                    temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before ChooseSave disk-reopen validation.");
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

            Debug.Log("[ChooseSavePresentationMigration] PASS: Canvas adapter owns the five exact profile-form/content/prefab bindings; both persistent ChooseSave entry events verified after scene reopen.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            MethodInfo registryReset = typeof(ProfileSelectionPresentationRegistry).GetMethod(
                "ResetForSubsystemRegistration", BindingFlags.Static | BindingFlags.NonPublic);
            if (registryReset == null || registryReset.ReturnType != typeof(void) || registryReset.GetParameters().Length != 0 ||
                registryReset.GetCustomAttributes(typeof(RuntimeInitializeOnLoadMethodAttribute), false).Length != 1)
                throw new InvalidOperationException("ProfileSelectionPresentationRegistry must clear its static provider at SubsystemRegistration.");

            Type contract = typeof(IChooseSavePresentation);
            Type adapter = typeof(ChooseSavePresentationAdapter);
            string[] fields = { "saveOptionPrefab", "content", "addUser", "editUser", "showCanvas" };
            Type[] types = { typeof(GameObject), typeof(GameObject), typeof(AddUser), typeof(EditUser), typeof(GameObject) };
            if (!contract.IsAssignableFrom(adapter))
                throw new InvalidOperationException("ChooseSavePresentationAdapter must implement IChooseSavePresentation.");
            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo field = adapter.GetField(fields[i], flags);
                if (field == null || field.FieldType != types[i] || !field.IsDefined(typeof(SerializeField), true))
                    throw new InvalidOperationException("ChooseSave adapter field is missing or changed type: " + fields[i]);
            }

            if (typeof(ChooseSave).GetField("SaveOption", flags) != null ||
                typeof(ChooseSave).GetField("Content", flags) != null ||
                typeof(ChooseSave).GetField("AddUser", flags) != null ||
                typeof(ChooseSave).GetField("EditUser", flags) != null ||
                typeof(ChooseSave).GetField("ShowCanvas", flags) != null ||
                typeof(ChooseSave).GetField("SelectedSaveOption", flags)?.FieldType != typeof(SaveOption) ||
                typeof(ChooseSave).GetMethod("ShowFirstAddUser", flags)?.IsPublic != true ||
                typeof(ChooseSave).GetMethod("ShowAddUser", flags)?.IsPublic != true ||
                typeof(ChooseSave).GetMethod("ShowEditUser", flags)?.IsPublic != true)
                throw new InvalidOperationException("ChooseSave must retain its runtime selected-profile state and public compatibility entrypoints, but remove the five concrete view fields.");

            string source = File.ReadAllText("Assets/Scripts/00_Core/ChooseSave.cs");
            string adapterSource = File.ReadAllText("Assets/Scripts/00_Core/ChooseSavePresentationAdapter.cs");
            if (!source.Contains("OfType<IChooseSavePresentation>()") ||
                !source.Contains("presentation = providers[0];") ||
                !source.Contains("presentation.CreateSaveOption()") ||
                !source.Contains("presentation.AttachSaveOption(component)") ||
                !source.Contains("presentation.SetContentHeight(45f * saveOptions.Count)") ||
                !adapterSource.Contains("addUser.Display(canCancel)") ||
                !adapterSource.Contains("public void ShowFirstAddUser()") ||
                !adapterSource.Contains("showCanvas.SetActive(false)") ||
                !source.Contains("presentation.ShowFirstAddUser()") ||
                !adapterSource.Contains("editUser.SetPlayerName(playerName)") ||
                !adapterSource.Contains("option.transform.SetParent(content.transform, false)"))
                throw new InvalidOperationException("ChooseSave controller must route panel, profile-form, prefab and content operations through the adapter.");
        }

        private static void ValidateSavedSceneYaml()
        {
            string yaml = File.ReadAllText(ScenePath).Replace("\r\n", "\n").Replace('\r', '\n');
            string canvas = FindYamlBlock(yaml, 1, CanvasId);
            string controller = FindYamlBlock(yaml, 114, ChooseSaveComponentId);
            string adapter = FindYamlBlock(yaml, 114, AdapterComponentId);
            if (!canvas.Contains("- component: {fileID: " + AdapterComponentId + "}") ||
                !controller.Contains("guid: 2d2a9f5717819d1e64d9df4f0ecf43de") ||
                Regex.IsMatch(controller, @"(?m)^  (?:SaveOption|Content|AddUser|EditUser|ShowCanvas):") ||
                !Regex.IsMatch(controller, @"(?m)^  SelectedSaveOption: \{fileID: 0\}$") ||
                !adapter.Contains("guid: " + AdapterGuid) ||
                !Regex.IsMatch(adapter, @"(?m)^  m_GameObject: \{fileID: " + CanvasId + @"\}$") ||
                !Regex.IsMatch(adapter, @"(?m)^  saveOptionPrefab: \{fileID: " + SaveOptionPrefabId + @", guid: " + SaveOptionPrefabGuid + @", type: 3\}$") ||
                !Regex.IsMatch(adapter, @"(?m)^  content: \{fileID: " + ContentId + @"\}$") ||
                !Regex.IsMatch(adapter, @"(?m)^  addUser: \{fileID: " + AddUserComponentId + @"\}$") ||
                !Regex.IsMatch(adapter, @"(?m)^  editUser: \{fileID: " + EditUserComponentId + @"\}$") ||
                !Regex.IsMatch(adapter, @"(?m)^  showCanvas: \{fileID: " + ShowCanvasId + @"\}$"))
                throw new InvalidOperationException("GameplayUI must preserve the five exact ChooseSave view targets on the Canvas adapter.");

            string[] methods = { "ShowAddUser", "ShowEditUser" };
            foreach (string method in methods)
            {
                string pattern = @"(?ms)^      - m_Target: \{fileID: " + ChooseSaveComponentId + @"\}\r?\n" +
                    @"        m_TargetAssemblyTypeName: ChooseSave, Assembly-CSharp\r?\n" +
                    @"        m_MethodName: " + method + @"\r?\n" +
                    @"        m_Mode: 1\r?\n        m_Arguments:.*?\r?\n        m_CallState: 2$";
                if (!Regex.IsMatch(yaml, pattern))
                    throw new InvalidOperationException("ChooseSave persistent Button entrypoint was not preserved: " + method);
            }
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for ChooseSave presentation validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "Canvas");
            if (canvas == null || LocalFileId(canvas) != CanvasId)
                throw new InvalidOperationException("GameplayUI Canvas root identity changed.");

            ChooseSave[] controllers = canvas.GetComponentsInChildren<ChooseSave>(true);
            ChooseSavePresentationAdapter[] adapters = canvas.GetComponentsInChildren<ChooseSavePresentationAdapter>(true);
            IChooseSavePresentation[] providers = canvas.GetComponentsInChildren<MonoBehaviour>(true)
                .OfType<IChooseSavePresentation>().ToArray();
            if (controllers.Length != 1 || LocalFileId(controllers[0]) != ChooseSaveComponentId ||
                LocalFileId(controllers[0].gameObject) != CanvasId ||
                adapters.Length != 1 || LocalFileId(adapters[0]) != AdapterComponentId ||
                LocalFileId(adapters[0].gameObject) != CanvasId ||
                providers.Length != 1 || !ReferenceEquals(providers[0], adapters[0]) ||
                !adapters[0].CanLoadSaveOptions)
                throw new InvalidOperationException("Reopened GameplayUI must contain one Canvas ChooseSave controller and one ready presentation adapter.");

            SerializedObject serialized = new SerializedObject(adapters[0]);
            AssertReference(serialized, "content", ContentId);
            AssertReference(serialized, "addUser", AddUserComponentId);
            AssertReference(serialized, "editUser", EditUserComponentId);
            AssertReference(serialized, "showCanvas", ShowCanvasId);
            SerializedProperty prefab = serialized.FindProperty("saveOptionPrefab");
            if (prefab == null || prefab.objectReferenceValue == null ||
                AssetDatabase.GetAssetPath(prefab.objectReferenceValue) != "Assets/GameObject/SaveOption.prefab")
                throw new InvalidOperationException("ChooseSave adapter no longer owns the original SaveOption prefab asset.");

            Button[] buttons = canvas.GetComponentsInChildren<Button>(true);
            int count = 0;
            foreach (Button button in buttons)
            {
                for (int index = 0; index < button.onClick.GetPersistentEventCount(); index++)
                {
                    string method = button.onClick.GetPersistentMethodName(index);
                    if (button.onClick.GetPersistentTarget(index) == controllers[0] &&
                        (method == "ShowAddUser" || method == "ShowEditUser"))
                    {
                        if (button.onClick.GetPersistentListenerState(index) != UnityEventCallState.RuntimeOnly)
                            throw new InvalidOperationException("ChooseSave profile entry Button event changed its RuntimeOnly call state.");
                        count++;
                    }
                }
            }
            if (count != 2)
                throw new InvalidOperationException("ChooseSave must retain exactly the two persistent ShowAddUser/ShowEditUser Button events.");
        }

        private static void AssertReference(SerializedObject serialized, string propertyName, long expectedId)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || property.objectReferenceValue == null ||
                LocalFileId(property.objectReferenceValue) != expectedId)
                throw new InvalidOperationException("ChooseSave adapter reference changed: " + propertyName);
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
