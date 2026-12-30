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
    /// Validates the same-object reconnect view adapter without moving its UnityEvent owner.
    /// </summary>
    public static class ReConnectPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const long CanvasId = 914;
        private const long ActiveGameObjectId = 1438;
        private const long ActiveControllerId = 6263;
        private const long AdapterComponentId = 196579844;
        private const long ButtonTextComponentId = 344541757;
        private const long NameTextComponentId = 2000656745;
        private const long AnimationTextComponentId = 1622605444;
        private const long InactiveGameObjectId = 429;
        private const long InactiveControllerId = 5271;
        private const string ControllerGuid = "a85f2be13042bcf885a2af3a6339d210";
        private const string AdapterGuid = "e9346d61bfcf4380b4824a6aef2ed78d";

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();
            ValidateSavedSceneYaml();

            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previousActiveScene == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved in-memory changes; refusing to close it for ReConnect disk-reopen validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            Scene temporaryAnchor = default(Scene);
            try
            {
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("ReConnect validation dirtied GameplayUI; refusing to serialize unrelated scene data during a read-only audit.");
                if (SceneManager.sceneCount <= 1)
                    temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before ReConnect disk-reopen validation.");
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

            Debug.Log("[ReConnectPresentationMigration] PASS: active ReConnect 6263 retains the original three Text bindings on same-object adapter 196579844; inactive HostPassword copy and ReConnectBtn event are preserved.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type contract = typeof(IReConnectPresentation);
            Type adapter = typeof(ReConnectPresentationAdapter);
            string[] methods = { "ClearPlayerNames", "AppendPlayerName", "SetAnimationVisible" };
            if (!contract.IsAssignableFrom(adapter) ||
                methods.Any(name => contract.GetMethod(name, flags) == null) ||
                typeof(ReConnect).GetField("BtnText", flags) != null ||
                typeof(ReConnect).GetField("NameText", flags) != null ||
                typeof(ReConnect).GetField("AnimText", flags) != null ||
                typeof(ReConnect).GetField("presentation", flags)?.FieldType != contract ||
                adapter.GetField("buttonText", flags)?.FieldType != typeof(Text) ||
                adapter.GetField("nameText", flags)?.FieldType != typeof(Text) ||
                adapter.GetField("animationText", flags)?.FieldType != typeof(Text))
                throw new InvalidOperationException("ReConnect must keep its view bindings behind the narrow same-object presentation adapter.");

            string controller = File.ReadAllText("Assets/Scripts/03_Multiplayer/ReConnect.cs");
            string adapterSource = File.ReadAllText("Assets/Scripts/05_UI/ReConnectPresentationAdapter.cs");
            if (!controller.Contains("OfType<IReConnectPresentation>()") ||
                !controller.Contains("presentation = providers[0];") ||
                !controller.Contains("presentation.ClearPlayerNames()") ||
                !controller.Contains("presentation.AppendPlayerName(names[i])") ||
                !controller.Contains("presentation.SetAnimationVisible(true)") ||
                !controller.Contains("presentation.SetAnimationVisible(false)") ||
                !adapterSource.Contains("nameText.text += name + \"\\n\";") ||
                adapterSource.Contains("Awake(") || adapterSource.Contains("OnEnable("))
                throw new InvalidOperationException("ReConnect commands must delegate to a lifecycle-free same-object adapter while preserving player-list and animation operations.");

            string seedBank = File.ReadAllText("Assets/Scripts/05_UI/SeedBank.cs");
            string clientPath = "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.cs";
            string client = File.ReadAllText(clientPath);
            string[] clientPartials = Directory.GetFiles(
                Path.GetDirectoryName(clientPath), "OnlineNetworkClient.*.cs");
            Array.Sort(clientPartials, StringComparer.Ordinal);
            foreach (string partialPath in clientPartials)
                client += File.ReadAllText(partialPath);
            string server = File.ReadAllText("Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs");
            if (!seedBank.Contains("ReConnect.Instance.BindSeedBankContext(this)") ||
                !seedBank.Contains("ReConnect.Instance.UnbindSeedBankContext(this)") ||
                !client.Contains("ReConnect.Instance.OpenInit(false)") ||
                !client.Contains("ReConnect.Instance.LoadPlayerList(") ||
                !server.Contains("ReConnect.Instance?.OpenInit(false)") ||
                !server.Contains(".LoadPlayerList(names)"))
                throw new InvalidOperationException("ReConnect multiplayer and SeedBank context callers must remain on the existing controller facade.");
        }

        private static void ValidateSavedSceneYaml()
        {
            string yaml = File.ReadAllText(ScenePath).Replace("\r\n", "\n").Replace('\r', '\n');
            string activeObject = FindYamlBlock(yaml, 1, ActiveGameObjectId);
            string activeController = FindYamlBlock(yaml, 114, ActiveControllerId);
            string adapter = FindYamlBlock(yaml, 114, AdapterComponentId);
            string inactiveObject = FindYamlBlock(yaml, 1, InactiveGameObjectId);
            string inactiveController = FindYamlBlock(yaml, 114, InactiveControllerId);
            if (!activeObject.Contains("- component: {fileID: " + AdapterComponentId + "}") ||
                !activeController.Contains("guid: " + ControllerGuid) ||
                Regex.IsMatch(activeController, @"(?m)^  (BtnText|NameText|AnimText):") ||
                !adapter.Contains("guid: " + AdapterGuid) ||
                !Regex.IsMatch(adapter, @"(?m)^  m_GameObject: \{fileID: " + ActiveGameObjectId + @"\}$") ||
                !Regex.IsMatch(adapter, @"(?m)^  buttonText: \{fileID: " + ButtonTextComponentId + @"\}$") ||
                !Regex.IsMatch(adapter, @"(?m)^  nameText: \{fileID: " + NameTextComponentId + @"\}$") ||
                !Regex.IsMatch(adapter, @"(?m)^  animationText: \{fileID: " + AnimationTextComponentId + @"\}$") ||
                !inactiveObject.Contains("m_Name: HostPassword") ||
                !inactiveController.Contains("guid: " + ControllerGuid) ||
                Regex.IsMatch(inactiveController, @"(?m)^  (BtnText|NameText|AnimText):"))
                throw new InvalidOperationException("GameplayUI must move only the active ReConnect's three exact Text references to its same-object adapter and preserve the inactive HostPassword copy.");

            MatchCollection events = Regex.Matches(yaml,
                @"(?ms)^      - m_Target: \{fileID: " + ActiveControllerId + @"\}\r?\n        m_TargetAssemblyTypeName: ReConnect, Assembly-CSharp\r?\n        m_MethodName: ReConnectBtn\r?\n        m_Mode: 1\r?\n        m_Arguments:.*?\r?\n        m_CallState: 2$");
            if (events.Count != 1)
                throw new InvalidOperationException("The persistent ReConnect button event must still target ReConnect component 6263/ReConnectBtn with RuntimeOnly state.");
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for ReConnect presentation validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "Canvas");
            if (canvas == null || LocalFileId(canvas) != CanvasId)
                throw new InvalidOperationException("GameplayUI Canvas root identity changed.");

            ReConnect[] controllers = canvas.GetComponentsInChildren<ReConnect>(true);
            ReConnect active = controllers.SingleOrDefault(item => item.gameObject.activeInHierarchy);
            ReConnect inactive = controllers.SingleOrDefault(item => !item.gameObject.activeInHierarchy);
            ReConnectPresentationAdapter[] adapters = canvas.GetComponentsInChildren<ReConnectPresentationAdapter>(true);
            if (controllers.Length != 2 || active == null || inactive == null ||
                LocalFileId(active) != ActiveControllerId || LocalFileId(active.gameObject) != ActiveGameObjectId ||
                LocalFileId(inactive) != InactiveControllerId || LocalFileId(inactive.gameObject) != InactiveGameObjectId ||
                adapters.Length != 1 || LocalFileId(adapters[0]) != AdapterComponentId ||
                LocalFileId(adapters[0].gameObject) != ActiveGameObjectId ||
                !ReferenceEquals(active.GetComponents<MonoBehaviour>().OfType<IReConnectPresentation>().SingleOrDefault(), adapters[0]))
                throw new InvalidOperationException("Reopened GameplayUI must retain both original ReConnect controllers and one provider only on the active panel.");

            SerializedObject serialized = new SerializedObject(adapters[0]);
            RequireReference(serialized, "buttonText", ButtonTextComponentId);
            RequireReference(serialized, "nameText", NameTextComponentId);
            RequireReference(serialized, "animationText", AnimationTextComponentId);
        }

        private static void RequireReference(SerializedObject serialized, string propertyName, long expectedId)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || property.objectReferenceValue == null ||
                LocalFileId(property.objectReferenceValue) != expectedId)
                throw new InvalidOperationException("ReConnect adapter binding " + propertyName + " no longer points to component " + expectedId + ".");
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
