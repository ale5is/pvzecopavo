using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pavo.EditorAudit
{
    public static class MultiplayerConnectionArchitectureMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string MapPath = "AuditReports/UnityEditor/MultiplayerConnectionArchitecture-migration-map.csv";
        private const string SummaryPath = "AuditReports/UnityEditor/MultiplayerConnectionArchitecture-migration-summary.md";

        private sealed class FormBindings
        {
            public GameObject LocalHostRoot;
            public TMP_InputField LocalHostAddress;
            public TMP_InputField LocalHostPort;
            public TMP_InputField LocalHostPassword;
            public GameObject LocalJoinRoot;
            public TMP_InputField LocalJoinAddress;
            public TMP_InputField LocalJoinPort;
            public TMP_InputField LocalJoinPassword;
            public GameObject RelayHostRoot;
            public TMP_InputField RelayHostPassword;
            public GameObject RelayJoinRoot;
            public TMP_InputField RelayJoinCode;
            public TMP_InputField RelayJoinPassword;
        }

        [MenuItem("Tools/PvZ/Migrate Multiplayer Connection Architecture")]
        public static void RunFromMenu() => Run();

        public static void RunBatch()
        {
            try
            {
                Run();
                Debug.Log("MultiplayerConnectionArchitectureMigration: PASS");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        public static void Run()
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException("Level scene is missing.", ScenePath);

            byte[] originalSceneBytes = File.ReadAllBytes(ScenePath);
            int relayMaxConnections = ReadRelayMaxConnections(originalSceneBytes);
            try
            {
                RunMigration(originalSceneBytes, relayMaxConnections);
            }
            catch
            {
                // A failed migration must never leave a partially rewritten
                // scene behind. Restore the exact original bytes, then reload
                // that asset so the Editor hierarchy matches the file again.
                File.WriteAllBytes(ScenePath, originalSceneBytes);
                AssetDatabase.ImportAsset(ScenePath, ImportAssetOptions.ForceUpdate);
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                throw;
            }
        }

        private static void RunMigration(byte[] originalSceneBytes, int relayMaxConnections)
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException("Level scene is missing.", ScenePath);

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject canvas = FindRoot(scene, "Canvas");
            MultiplayerUI multiplayerUI = RequireSingle<MultiplayerUI>(canvas, "MultiplayerUI");
            FormBindings bindings = ResolveFormBindings(canvas);
            string[] beforeIdentities = CaptureFormIdentities(bindings);
            string[] beforeEvents = CapturePersistentEvents(scene, multiplayerUI);
            string[] beforeCodePresentationState = CaptureCodePresentationState(scene);
            ValidateExpectedUnityEvents(beforeEvents, bindings, multiplayerUI, canvas);

            MultiplayerConnectionFormsAdapter formsAdapter = RequireAtMostOne<MultiplayerConnectionFormsAdapter>(canvas);
            if (formsAdapter == null)
                formsAdapter = Undo.AddComponent<MultiplayerConnectionFormsAdapter>(canvas);

            MultiplayerSessionService sessionService = RequireAtMostOne<MultiplayerSessionService>(canvas);
            if (sessionService == null)
                sessionService = Undo.AddComponent<MultiplayerSessionService>(canvas);

            MultiplayerConnectionFeedbackAdapter feedbackAdapter = RequireAtMostOne<MultiplayerConnectionFeedbackAdapter>(canvas);
            if (feedbackAdapter == null)
                feedbackAdapter = Undo.AddComponent<MultiplayerConnectionFeedbackAdapter>(canvas);

            LocalHostConnectionFormPresenter localHostPresenter = RequireAtMostOne<LocalHostConnectionFormPresenter>(canvas);
            if (localHostPresenter == null)
                localHostPresenter = Undo.AddComponent<LocalHostConnectionFormPresenter>(canvas);
            LocalJoinConnectionFormPresenter localJoinPresenter = RequireAtMostOne<LocalJoinConnectionFormPresenter>(canvas);
            if (localJoinPresenter == null)
                localJoinPresenter = Undo.AddComponent<LocalJoinConnectionFormPresenter>(canvas);
            RelayHostConnectionFormPresenter relayHostPresenter = RequireAtMostOne<RelayHostConnectionFormPresenter>(canvas);
            if (relayHostPresenter == null)
                relayHostPresenter = Undo.AddComponent<RelayHostConnectionFormPresenter>(canvas);
            RelayJoinConnectionFormPresenter relayJoinPresenter = RequireAtMostOne<RelayJoinConnectionFormPresenter>(canvas);
            if (relayJoinPresenter == null)
                relayJoinPresenter = Undo.AddComponent<RelayJoinConnectionFormPresenter>(canvas);

            SerializedObject serviceSerialized = new SerializedObject(sessionService);
            AssignInt(serviceSerialized, "relayMaxConnections", Mathf.Clamp(relayMaxConnections, 1, 100));
            serviceSerialized.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject localHostSerialized = new SerializedObject(localHostPresenter);
            Assign(localHostSerialized, "root", bindings.LocalHostRoot);
            Assign(localHostSerialized, "addressInput", bindings.LocalHostAddress);
            Assign(localHostSerialized, "portInput", bindings.LocalHostPort);
            Assign(localHostSerialized, "passwordInput", bindings.LocalHostPassword);
            Assign(localHostSerialized, "statusText", null);
            localHostSerialized.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject localJoinSerialized = new SerializedObject(localJoinPresenter);
            Assign(localJoinSerialized, "root", bindings.LocalJoinRoot);
            Assign(localJoinSerialized, "addressInput", bindings.LocalJoinAddress);
            Assign(localJoinSerialized, "portInput", bindings.LocalJoinPort);
            Assign(localJoinSerialized, "passwordInput", bindings.LocalJoinPassword);
            Assign(localJoinSerialized, "statusText", null);
            localJoinSerialized.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject relayHostSerialized = new SerializedObject(relayHostPresenter);
            Assign(relayHostSerialized, "root", bindings.RelayHostRoot);
            Assign(relayHostSerialized, "passwordInput", bindings.RelayHostPassword);
            Assign(relayHostSerialized, "statusText", null);
            relayHostSerialized.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject relayJoinSerialized = new SerializedObject(relayJoinPresenter);
            Assign(relayJoinSerialized, "root", bindings.RelayJoinRoot);
            Assign(relayJoinSerialized, "codeInput", bindings.RelayJoinCode);
            Assign(relayJoinSerialized, "passwordInput", bindings.RelayJoinPassword);
            Assign(relayJoinSerialized, "statusText", null);
            relayJoinSerialized.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject formsSerialized = new SerializedObject(formsAdapter);
            Assign(formsSerialized, "localHostPresenter", localHostPresenter);
            Assign(formsSerialized, "localJoinPresenter", localJoinPresenter);
            Assign(formsSerialized, "relayHostPresenter", relayHostPresenter);
            Assign(formsSerialized, "relayJoinPresenter", relayJoinPresenter);
            SerializedProperty defaultPort = formsSerialized.FindProperty("defaultPort");
            if (defaultPort == null)
                throw new InvalidOperationException("Connection forms adapter defaultPort field is missing.");
            defaultPort.intValue = 7777;
            formsSerialized.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject managerSerialized = new SerializedObject(multiplayerUI);
            Assign(managerSerialized, "connectionFormsComponent", formsAdapter);
            Assign(managerSerialized, "sessionServiceComponent", sessionService);
            Assign(managerSerialized, "connectionFeedbackComponent", feedbackAdapter);
            managerSerialized.ApplyModifiedPropertiesWithoutUndo();

            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save level0 after connection architecture migration.");

            // Unity's serializer adds trailing spaces to empty YAML scalars.
            // Restore the exact whitespace suffixes from the pre-migration
            // file, while leaving newly inserted adapter blocks clean.
            byte[] serializedSceneBytes = RemoveLegacyRelayCapacityFromManager(File.ReadAllBytes(ScenePath));
            File.WriteAllBytes(ScenePath, RestoreOriginalYamlWhitespace(originalSceneBytes, serializedSceneBytes));
            AssetDatabase.ImportAsset(ScenePath, ImportAssetOptions.ForceUpdate);

            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ValidateScene(scene, out string[] afterIdentities, out string[] afterEvents,
                out string canvasId, out string managerId, out string formsId, out string serviceId,
                out string feedbackId, out string codeAdapterId);

            if (!beforeIdentities.SequenceEqual(afterIdentities))
                throw new InvalidOperationException("A form root, descendant, input component or serialized UI component identity changed during migration.");
            if (!beforeEvents.SequenceEqual(afterEvents))
                throw new InvalidOperationException("A persistent UnityEvent source, target, order or method changed during migration.");
            string[] afterCodePresentationState = CaptureCodePresentationState(scene);
            if (!beforeCodePresentationState.SequenceEqual(afterCodePresentationState))
                throw new InvalidOperationException("The existing CodeButton GameObject, RectTransform, Button, Image, TMP or serialized UnityEvent state changed during migration.");

            VerifyConnectionFormsPreviewContract();
            VerifySessionServiceEventForwardingPreview();
            VerifyConnectionFeedbackAdapterPreview();
            VerifyMultiplayerUiIntegrationPreview();
            WriteReports(scene, canvasId, managerId, formsId, serviceId, feedbackId, codeAdapterId);
            AssetDatabase.SaveAssets();
            Debug.Log("Multiplayer connection architecture migration and preview integration: PASS.");
        }

        public static void ValidateCurrentProject()
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException("Level scene is missing.", ScenePath);

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ValidateScene(scene, out _, out _, out string canvasId, out string managerId,
                out string formsId, out string serviceId, out string feedbackId, out string codeAdapterId);
            VerifyConnectionFormsPreviewContract();
            VerifySessionServiceEventForwardingPreview();
            OnlineNetworkClientDuplicateDestroyPreview();
            OnlineNetworkServerDuplicateRootPreview();
            VerifyConnectionFeedbackAdapterPreview();
            VerifyMultiplayerUiIntegrationPreview();
            WriteReports(scene, canvasId, managerId, formsId, serviceId, feedbackId, codeAdapterId);
            Debug.Log("MultiplayerConnectionArchitecture validation: PASS (scene graph, serialized form bindings, persistent UnityEvents and preview integration).");
        }

        public static void ValidateConnectionFormPresenterContract()
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException("Level scene is missing.", ScenePath);
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ValidateScene(scene, out _, out _, out _, out _, out _, out _, out _, out _);
            VerifyConnectionFormsPreviewContract();
            Debug.Log("Connection form presenter EditMode contract: PASS (Canvas ownership, unique bindings, lifecycle passivity, resets and navigation).");
        }

        public static void OnlineNetworkClientDuplicateDestroyPreview()
        {
            Scene previewScene = EditorSceneManager.NewPreviewScene();
            FieldInfo instanceField = typeof(OnlineNetworkClient).GetField(
                "Instance", BindingFlags.Public | BindingFlags.Static);
            FieldInfo establishedField = typeof(OnlineNetworkClient).GetField(
                "ConnectionEstablished", BindingFlags.NonPublic | BindingFlags.Instance);
            MethodInfo onDestroy = typeof(OnlineNetworkClient).GetMethod(
                "OnDestroy", BindingFlags.NonPublic | BindingFlags.Instance);
            if (instanceField == null || establishedField == null || onDestroy == null)
                throw new InvalidOperationException("OnlineNetworkClient duplicate-destroy preview could not resolve its singleton/event/cleanup contract.");

            OnlineNetworkClient previousOwner = OnlineNetworkClient.Instance;
            GameObject ownerObject = new GameObject("OnlineNetworkClientPreviewOwner");
            GameObject duplicateObject = new GameObject("OnlineNetworkClientPreviewDuplicate");
            SceneManager.MoveGameObjectToScene(ownerObject, previewScene);
            SceneManager.MoveGameObjectToScene(duplicateObject, previewScene);
            ownerObject.SetActive(false);
            duplicateObject.SetActive(false);
            OnlineNetworkClient owner = ownerObject.AddComponent<OnlineNetworkClient>();
            OnlineNetworkClient duplicate = duplicateObject.AddComponent<OnlineNetworkClient>();
            Action handler = () => { };

            try
            {
                instanceField.SetValue(null, owner);
                owner.ConnectionEstablished += handler;
                object establishedBeforeDuplicateDestroy = establishedField.GetValue(owner);
                if (establishedBeforeDuplicateDestroy == null)
                    throw new InvalidOperationException("Preview owner did not retain its ConnectionEstablished subscriber before duplicate cleanup.");

                onDestroy.Invoke(duplicate, null);

                object establishedAfterDuplicateDestroy = establishedField.GetValue(owner);
                if (!ReferenceEquals(OnlineNetworkClient.Instance, owner) ||
                    !ReferenceEquals(establishedBeforeDuplicateDestroy, establishedAfterDuplicateDestroy))
                {
                    throw new InvalidOperationException("Destroying a duplicate OnlineNetworkClient changed the active singleton or removed its ConnectionEstablished subscriber.");
                }

                Debug.Log("OnlineNetworkClient duplicate-destroy preview: PASS (persistent owner and ConnectionEstablished subscription retained).");
            }
            finally
            {
                instanceField.SetValue(null, previousOwner);
                owner.ConnectionEstablished -= handler;
                UnityEngine.Object.DestroyImmediate(duplicateObject);
                UnityEngine.Object.DestroyImmediate(ownerObject);
                if (previewScene.IsValid())
                    EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        public static void OnlineNetworkServerDuplicateRootPreview()
        {
            Scene previewScene = EditorSceneManager.NewPreviewScene();
            FieldInfo instanceField = typeof(OnlineNetworkServer).GetField(
                "Instance", BindingFlags.Public | BindingFlags.Static);
            MethodInfo awake = typeof(OnlineNetworkServerSingletonGuard).GetMethod(
                "Awake", BindingFlags.NonPublic | BindingFlags.Instance);
            if (instanceField == null || awake == null)
                throw new InvalidOperationException("OnlineNetworkServer duplicate-root preview could not resolve its singleton/guard contract.");

            OnlineNetworkServer previousOwner = OnlineNetworkServer.Instance;
            GameObject ownerObject = new GameObject("OnlineNetworkServerPreviewOwner");
            GameObject duplicateObject = new GameObject("OnlineNetworkServerPreviewDuplicate");
            SceneManager.MoveGameObjectToScene(ownerObject, previewScene);
            SceneManager.MoveGameObjectToScene(duplicateObject, previewScene);
            ownerObject.SetActive(false);
            duplicateObject.SetActive(false);
            OnlineNetworkServer owner = ownerObject.AddComponent<OnlineNetworkServer>();
            OnlineNetworkServer duplicate = duplicateObject.AddComponent<OnlineNetworkServer>();
            OnlineNetworkServerSingletonGuard guard = duplicateObject.AddComponent<OnlineNetworkServerSingletonGuard>();

            try
            {
                instanceField.SetValue(null, owner);
                awake.Invoke(guard, null);
                if (!ReferenceEquals(OnlineNetworkServer.Instance, owner) || duplicateObject.activeSelf || guard.enabled)
                    throw new InvalidOperationException("Duplicate server-root guard changed the authoritative singleton or left the duplicate active.");

                UnityEngine.Object.DestroyImmediate(duplicateObject);
                duplicateObject = null;
                if (!ReferenceEquals(OnlineNetworkServer.Instance, owner))
                    throw new InvalidOperationException("Destroying the rejected duplicate server root cleared the authoritative server singleton.");

                Debug.Log("OnlineNetworkServer duplicate-root preview: PASS (authoritative singleton retained; duplicate disabled before NGO initialization).");
            }
            finally
            {
                instanceField.SetValue(null, previousOwner);
                if (duplicateObject != null)
                    UnityEngine.Object.DestroyImmediate(duplicateObject);
                UnityEngine.Object.DestroyImmediate(ownerObject);
                if (previewScene.IsValid())
                    EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        private static void ValidateScene(Scene scene, out string[] identities, out string[] events,
            out string canvasId, out string managerId, out string formsId, out string serviceId,
            out string feedbackId, out string codeAdapterId)
        {
            GameObject canvas = FindRoot(scene, "Canvas");
            MultiplayerUI multiplayerUI = RequireSingle<MultiplayerUI>(canvas, "MultiplayerUI");
            MultiplayerConnectionFormsAdapter formsAdapter = RequireSingle<MultiplayerConnectionFormsAdapter>(canvas, "MultiplayerConnectionFormsAdapter");
            LocalHostConnectionFormPresenter localHostPresenter = RequireSingle<LocalHostConnectionFormPresenter>(canvas, "LocalHostConnectionFormPresenter");
            LocalJoinConnectionFormPresenter localJoinPresenter = RequireSingle<LocalJoinConnectionFormPresenter>(canvas, "LocalJoinConnectionFormPresenter");
            RelayHostConnectionFormPresenter relayHostPresenter = RequireSingle<RelayHostConnectionFormPresenter>(canvas, "RelayHostConnectionFormPresenter");
            RelayJoinConnectionFormPresenter relayJoinPresenter = RequireSingle<RelayJoinConnectionFormPresenter>(canvas, "RelayJoinConnectionFormPresenter");
            MultiplayerSessionService sessionService = RequireSingle<MultiplayerSessionService>(canvas, "MultiplayerSessionService");
            MultiplayerConnectionFeedbackAdapter feedbackAdapter = RequireSingle<MultiplayerConnectionFeedbackAdapter>(canvas, "MultiplayerConnectionFeedbackAdapter");
            MultiplayerCodePresentationAdapter codeAdapter = RequireSingle<MultiplayerCodePresentationAdapter>(canvas, "MultiplayerCodePresentationAdapter");

            canvasId = GlobalObjectId.GetGlobalObjectIdSlow(canvas).ToString();
            managerId = GlobalObjectId.GetGlobalObjectIdSlow(multiplayerUI).ToString();
            formsId = GlobalObjectId.GetGlobalObjectIdSlow(formsAdapter).ToString();
            serviceId = GlobalObjectId.GetGlobalObjectIdSlow(sessionService).ToString();
            feedbackId = GlobalObjectId.GetGlobalObjectIdSlow(feedbackAdapter).ToString();
            codeAdapterId = GlobalObjectId.GetGlobalObjectIdSlow(codeAdapter).ToString();
            RequireLocalFileId(canvasId, 914, "Canvas");
            RequireLocalFileId(managerId, 196579827, "MultiplayerUI");
            RequireLocalFileId(feedbackId, 196579835, "MultiplayerConnectionFeedbackAdapter");
            RequireLocalFileId(codeAdapterId, 196579832, "MultiplayerCodePresentationAdapter");

            FormBindings bindings = ResolveFormBindings(canvas);
            ValidateConnectionFormPresenterBindings(canvas, formsAdapter, bindings,
                localHostPresenter, localJoinPresenter, relayHostPresenter, relayJoinPresenter);
            SerializedObject managerSerialized = new SerializedObject(multiplayerUI);
            RequireReference(managerSerialized, "connectionFormsComponent", formsAdapter);
            RequireReference(managerSerialized, "sessionServiceComponent", sessionService);
            RequireReference(managerSerialized, "connectionFeedbackComponent", feedbackAdapter);
            const BindingFlags presentationFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo presentationProperty = typeof(MultiplayerUI).GetProperty("CodePresentation", presentationFlags);
            PropertyInfo cachedProviderProperty = typeof(UIManager).GetProperty("MultiplayerCodePresentation", presentationFlags);
            if (managerSerialized.FindProperty("codePresentationComponent") != null ||
                typeof(MultiplayerUI).GetField("codePresentationComponent", presentationFlags) != null ||
                presentationProperty == null || presentationProperty.PropertyType != typeof(IMultiplayerCodePresentation) ||
                cachedProviderProperty == null || cachedProviderProperty.PropertyType != typeof(IMultiplayerCodePresentation) ||
                !typeof(IMultiplayerCodePresentation).IsAssignableFrom(typeof(MultiplayerCodePresentationAdapter)))
                throw new InvalidOperationException("MultiplayerUI must resolve IMultiplayerCodePresentation from UIManager's cached Canvas provider, not a serialized component reference or static registry.");
            if (managerSerialized.FindProperty("hostCanvas") != null ||
                managerSerialized.FindProperty("hostIPInput") != null ||
                managerSerialized.FindProperty("relayJoinCodeInput") != null ||
                managerSerialized.FindProperty("defaultPort") != null ||
                managerSerialized.FindProperty("relayMaxConnections") != null)
                throw new InvalidOperationException("MultiplayerUI still owns legacy serialized form fields.");

            string managerYamlBlock = System.Text.RegularExpressions.Regex.Match(File.ReadAllText(ScenePath),
                @"(?ms)^--- !u!114 &196579827\n.*?(?=^--- !u!|\Z)").Value;
            if (System.Text.RegularExpressions.Regex.IsMatch(managerYamlBlock, @"(?m)^  relayMaxConnections:"))
                throw new InvalidOperationException("level0 still serializes relayMaxConnections on MultiplayerUI instead of the session service.");
            if (System.Text.RegularExpressions.Regex.IsMatch(managerYamlBlock, @"(?m)^  codePresentationComponent:"))
                throw new InvalidOperationException("level0 still serializes the code presentation provider on MultiplayerUI instead of using UIManager's cached provider.");

            SerializedObject serviceSerialized = new SerializedObject(sessionService);
            int relayMaxConnections = serviceSerialized.FindProperty("relayMaxConnections")?.intValue ?? 0;
            if (relayMaxConnections < 1 || relayMaxConnections > 100)
                throw new InvalidOperationException("MultiplayerSessionService relayMaxConnections must remain within 1..100.");

            ValidateLogPanelFeedbackBinding(scene);

            if (!formsAdapter.isActiveAndEnabled || !sessionService.isActiveAndEnabled || !feedbackAdapter.isActiveAndEnabled)
                throw new InvalidOperationException("Connection forms, session service or feedback adapter is disabled.");

            identities = CaptureFormIdentities(bindings);
            events = CapturePersistentEvents(scene, multiplayerUI);
            ValidateExpectedUnityEvents(events, bindings, multiplayerUI, canvas);
            ValidateCodePresentationBinding(multiplayerUI, codeAdapter);
        }

        private static void ValidateConnectionFormPresenterBindings(GameObject canvas,
            MultiplayerConnectionFormsAdapter formsAdapter, FormBindings bindings,
            LocalHostConnectionFormPresenter localHostPresenter,
            LocalJoinConnectionFormPresenter localJoinPresenter,
            RelayHostConnectionFormPresenter relayHostPresenter,
            RelayJoinConnectionFormPresenter relayJoinPresenter)
        {
            MonoBehaviour[] presenters =
            {
                localHostPresenter, localJoinPresenter, relayHostPresenter, relayJoinPresenter
            };
            if (presenters.Distinct().Count() != 4)
                throw new InvalidOperationException("Each connection form must have one unique presenter component.");

            foreach (MonoBehaviour presenter in presenters)
            {
                if (presenter == null || presenter.gameObject != canvas || !presenter.isActiveAndEnabled)
                    throw new InvalidOperationException("Every connection form presenter must be enabled on the active Canvas GameObject.");
                string presenterId = GlobalObjectId.GetGlobalObjectIdSlow(presenter).ToString();
                if (string.IsNullOrWhiteSpace(presenterId))
                    throw new InvalidOperationException("A connection form presenter has no stable scene component identity.");
                foreach (string callback in new[] { "Awake", "OnEnable", "OnDisable", "Start", "OnDestroy" })
                {
                    if (presenter.GetType().GetMethod(callback,
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly) != null)
                        throw new InvalidOperationException(presenter.GetType().Name + " must remain passive and cannot declare " + callback + ".");
                }
            }

            if (!canvas.activeInHierarchy)
                throw new InvalidOperationException("Connection form presenters must live on the active Canvas hierarchy.");

            SerializedObject localHost = new SerializedObject(localHostPresenter);
            RequireReference(localHost, "root", bindings.LocalHostRoot);
            RequireReference(localHost, "addressInput", bindings.LocalHostAddress);
            RequireReference(localHost, "portInput", bindings.LocalHostPort);
            RequireReference(localHost, "passwordInput", bindings.LocalHostPassword);
            RequireNull(localHost, "statusText");

            SerializedObject localJoin = new SerializedObject(localJoinPresenter);
            RequireReference(localJoin, "root", bindings.LocalJoinRoot);
            RequireReference(localJoin, "addressInput", bindings.LocalJoinAddress);
            RequireReference(localJoin, "portInput", bindings.LocalJoinPort);
            RequireReference(localJoin, "passwordInput", bindings.LocalJoinPassword);
            RequireNull(localJoin, "statusText");

            SerializedObject relayHost = new SerializedObject(relayHostPresenter);
            RequireReference(relayHost, "root", bindings.RelayHostRoot);
            RequireReference(relayHost, "passwordInput", bindings.RelayHostPassword);
            RequireNull(relayHost, "statusText");

            SerializedObject relayJoin = new SerializedObject(relayJoinPresenter);
            RequireReference(relayJoin, "root", bindings.RelayJoinRoot);
            RequireReference(relayJoin, "codeInput", bindings.RelayJoinCode);
            RequireReference(relayJoin, "passwordInput", bindings.RelayJoinPassword);
            RequireNull(relayJoin, "statusText");

            SerializedObject formsSerialized = new SerializedObject(formsAdapter);
            RequireReference(formsSerialized, "localHostPresenter", localHostPresenter);
            RequireReference(formsSerialized, "localJoinPresenter", localJoinPresenter);
            RequireReference(formsSerialized, "relayHostPresenter", relayHostPresenter);
            RequireReference(formsSerialized, "relayJoinPresenter", relayJoinPresenter);
            foreach (string legacyField in new[]
            {
                "localHostRoot", "localHostAddressInput", "localHostPortInput", "localHostPasswordInput", "localHostStatusText",
                "localJoinRoot", "localJoinAddressInput", "localJoinPortInput", "localJoinPasswordInput", "localJoinStatusText",
                "relayHostRoot", "relayHostPasswordInput", "relayHostStatusText",
                "relayJoinRoot", "relayJoinCodeInput", "relayJoinPasswordInput", "relayJoinStatusText"
            })
            {
                if (formsSerialized.FindProperty(legacyField) != null)
                    throw new InvalidOperationException("The compatibility coordinator still serializes presenter-owned field " + legacyField + ".");
            }
            if (formsSerialized.FindProperty("defaultPort")?.intValue != 7777)
                throw new InvalidOperationException("Connection forms default port changed from 7777.");
        }

        private static FormBindings ResolveFormBindings(GameObject canvas)
        {
            FormBindings bindings = new FormBindings
            {
                LocalHostRoot = FindChild(canvas, "HostGameC", 160702175),
                LocalJoinRoot = FindChild(canvas, "JoinGameLoc", 1451),
                RelayHostRoot = FindChild(canvas, "HostGameOnline", 1910760105),
                RelayJoinRoot = FindChild(canvas, "JoinGameOnline", 1450873265),
                LocalHostAddress = FindInput(canvas, "HostGameC/HostGame/HostIPInputField(TMP)", 2118488488),
                LocalHostPort = FindInput(canvas, "HostGameC/HostGame/HostPortInputField(TMP)", 1339219824),
                LocalHostPassword = FindInput(canvas, "HostGameC/HostGame/HostPassInputField(TMP)", 1570423566),
                LocalJoinAddress = FindInput(canvas, "JoinGameLoc/JoinGame/JoinIPInputField(TMP)", 1994178970),
                LocalJoinPort = FindInput(canvas, "JoinGameLoc/JoinGame/JoinPortInputField(TMP)", 1855897975),
                LocalJoinPassword = FindInput(canvas, "JoinGameLoc/JoinGame/JoinPassInputField(TMP)", 112486459),
                RelayHostPassword = FindInput(canvas, "HostGameOnline/HostGame/HostPassInputField(TMP)", 1100387161),
                RelayJoinCode = FindInput(canvas, "JoinGameOnline/JoinGame/JoinCodeInputField(TMP)", 1303685558),
                RelayJoinPassword = FindInput(canvas, "JoinGameOnline/JoinGame/JoinPassInputField(TMP)", 705957819)
            };

            if (new[] { bindings.LocalHostRoot, bindings.LocalJoinRoot, bindings.RelayHostRoot, bindings.RelayJoinRoot }.Any(root => root.activeSelf))
                throw new InvalidOperationException("Connection form roots must remain inactive in the serialized level0 scene.");

            TMP_InputField[] inputs =
            {
                bindings.LocalHostAddress, bindings.LocalHostPort, bindings.LocalHostPassword,
                bindings.LocalJoinAddress, bindings.LocalJoinPort, bindings.LocalJoinPassword,
                bindings.RelayHostPassword, bindings.RelayJoinCode, bindings.RelayJoinPassword
            };
            if (inputs.Distinct().Count() != 9)
                throw new InvalidOperationException("A TMP input field is missing or duplicated across connection forms.");

            return bindings;
        }

        private static GameObject FindChild(GameObject canvas, string path, long expectedFileId)
        {
            Transform target = canvas.transform.Find(path);
            if (target == null || target.parent != canvas.transform)
                throw new InvalidOperationException("Connection form root is missing or no longer a direct Canvas child: " + path);
            RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(target.gameObject).ToString(), expectedFileId, path);
            return target.gameObject;
        }

        private static TMP_InputField FindInput(GameObject canvas, string path, long expectedFileId)
        {
            Transform target = canvas.transform.Find(path);
            TMP_InputField input = target != null ? target.GetComponent<TMP_InputField>() : null;
            if (input == null)
                throw new InvalidOperationException("Connection form TMP input is missing: " + path);
            RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(input).ToString(), expectedFileId, path);
            return input;
        }

        private static string[] CaptureFormIdentities(FormBindings bindings)
        {
            GameObject[] roots = { bindings.LocalHostRoot, bindings.LocalJoinRoot, bindings.RelayHostRoot, bindings.RelayJoinRoot };
            List<string> state = new List<string>();
            foreach (GameObject root in roots)
                CaptureHierarchySerializedState(root, state);
            return state.OrderBy(value => value, StringComparer.Ordinal).ToArray();
        }

        private static string[] CaptureCodePresentationState(Scene scene)
        {
            GameObject canvas = FindRoot(scene, "Canvas");
            RequireSingle<MultiplayerUI>(canvas, "MultiplayerUI");
            MultiplayerCodePresentationAdapter adapter = RequireSingle<MultiplayerCodePresentationAdapter>(canvas, "MultiplayerCodePresentationAdapter");
            if (adapter == null)
                throw new InvalidOperationException("Code presentation adapter is missing while capturing its serialized state.");
            SerializedObject adapterSerialized = new SerializedObject(adapter);
            CodeUI codeUI = adapterSerialized.FindProperty("codeUI")?.objectReferenceValue as CodeUI;
            if (codeUI == null)
                throw new InvalidOperationException("CodeUI is missing while capturing its serialized state.");

            List<string> state = new List<string>();
            CaptureHierarchySerializedState(codeUI.gameObject, state);
            return state.OrderBy(value => value, StringComparer.Ordinal).ToArray();
        }

        private static void CaptureHierarchySerializedState(GameObject root, List<string> state)
        {
            foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
            {
                GameObject gameObject = transform.gameObject;
                string gameObjectId = GlobalObjectId.GetGlobalObjectIdSlow(gameObject).ToString();
                state.Add("GameObject|" + gameObjectId + "|" + gameObject.name + "|activeSelf=" + gameObject.activeSelf);
                CaptureSerializedObjectState(gameObject, gameObjectId, state);

                foreach (Component component in transform.GetComponents<Component>())
                {
                    if (component == null)
                        continue;
                    string componentId = GlobalObjectId.GetGlobalObjectIdSlow(component).ToString();
                    state.Add("Component|" + componentId + "|" + component.GetType().AssemblyQualifiedName);
                    CaptureSerializedObjectState(component, componentId, state);
                }
            }
        }

        private static void CaptureSerializedObjectState(UnityEngine.Object target, string ownerId, List<string> state)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.GetIterator();
            bool enterChildren = true;
            while (property.Next(enterChildren))
            {
                enterChildren = property.propertyType == SerializedPropertyType.Generic && property.hasVisibleChildren;
                if (enterChildren || ShouldSkipSerializedMetadata(property.propertyPath))
                    continue;
                state.Add(ownerId + "|" + property.propertyPath + "|" + SerializePropertyValue(property));
            }
        }

        private static bool ShouldSkipSerializedMetadata(string propertyPath)
        {
            string rootProperty = propertyPath.Split('.')[0];
            return rootProperty == "m_ObjectHideFlags" || rootProperty == "m_CorrespondingSourceObject" ||
                   rootProperty == "m_PrefabInstance" || rootProperty == "m_PrefabAsset" ||
                   rootProperty == "m_GameObject" || rootProperty == "m_Script" ||
                   rootProperty == "m_EditorHideFlags" || rootProperty == "m_Name" ||
                   rootProperty == "m_EditorClassIdentifier";
        }

        private static string SerializePropertyValue(SerializedProperty property)
        {
            switch (property.propertyType)
            {
                case SerializedPropertyType.ObjectReference:
                    return property.objectReferenceValue == null
                        ? "null"
                        : GlobalObjectId.GetGlobalObjectIdSlow(property.objectReferenceValue).ToString();
                case SerializedPropertyType.ExposedReference:
                    return property.exposedReferenceValue == null
                        ? "null"
                        : GlobalObjectId.GetGlobalObjectIdSlow(property.exposedReferenceValue).ToString();
                case SerializedPropertyType.String:
                    return property.stringValue ?? "";
                case SerializedPropertyType.Boolean:
                    return property.boolValue ? "true" : "false";
                case SerializedPropertyType.Integer:
                case SerializedPropertyType.ArraySize:
                case SerializedPropertyType.LayerMask:
                case SerializedPropertyType.Character:
                case SerializedPropertyType.FixedBufferSize:
                    return property.intValue.ToString(CultureInfo.InvariantCulture);
                case SerializedPropertyType.Float:
                    return property.floatValue.ToString("R", CultureInfo.InvariantCulture);
                case SerializedPropertyType.Enum:
                    return property.enumValueIndex.ToString(CultureInfo.InvariantCulture);
                case SerializedPropertyType.Color:
                    return SerializeVector(property.colorValue.r, property.colorValue.g, property.colorValue.b, property.colorValue.a);
                case SerializedPropertyType.Vector2:
                    return SerializeVector(property.vector2Value.x, property.vector2Value.y);
                case SerializedPropertyType.Vector3:
                    return SerializeVector(property.vector3Value.x, property.vector3Value.y, property.vector3Value.z);
                case SerializedPropertyType.Vector4:
                    return SerializeVector(property.vector4Value.x, property.vector4Value.y, property.vector4Value.z, property.vector4Value.w);
                case SerializedPropertyType.Quaternion:
                    return SerializeVector(property.quaternionValue.x, property.quaternionValue.y, property.quaternionValue.z, property.quaternionValue.w);
                case SerializedPropertyType.Rect:
                    return SerializeVector(property.rectValue.x, property.rectValue.y, property.rectValue.width, property.rectValue.height);
                case SerializedPropertyType.Bounds:
                    return SerializeVector(property.boundsValue.center.x, property.boundsValue.center.y,
                        property.boundsValue.center.z, property.boundsValue.size.x, property.boundsValue.size.y, property.boundsValue.size.z);
                case SerializedPropertyType.Vector2Int:
                    return property.vector2IntValue.x + "," + property.vector2IntValue.y;
                case SerializedPropertyType.Vector3Int:
                    return property.vector3IntValue.x + "," + property.vector3IntValue.y + "," + property.vector3IntValue.z;
                case SerializedPropertyType.RectInt:
                    return property.rectIntValue.x + "," + property.rectIntValue.y + "," +
                           property.rectIntValue.width + "," + property.rectIntValue.height;
                case SerializedPropertyType.BoundsInt:
                    return property.boundsIntValue.position + "|" + property.boundsIntValue.size;
                case SerializedPropertyType.ManagedReference:
                    return property.managedReferenceFullTypename + "#" + property.managedReferenceId;
                case SerializedPropertyType.AnimationCurve:
                    return SerializeCurve(property.animationCurveValue);
                default:
                    return property.propertyType + ":" + property.type;
            }
        }

        private static string SerializeVector(params float[] values)
        {
            return string.Join(",", values.Select(value => value.ToString("R", CultureInfo.InvariantCulture)));
        }

        private static string SerializeCurve(AnimationCurve curve)
        {
            if (curve == null)
                return "null";
            return string.Join(";", curve.keys.Select(key => SerializeVector(key.time, key.value,
                key.inTangent, key.outTangent, key.inWeight, key.outWeight) + "," + key.weightedMode));
        }

        private static string[] CapturePersistentEvents(Scene scene, MultiplayerUI target)
        {
            List<string> entries = new List<string>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Button button in root.GetComponentsInChildren<Button>(true))
                {
                    for (int index = 0; index < button.onClick.GetPersistentEventCount(); index++)
                    {
                        UnityEngine.Object eventTarget = button.onClick.GetPersistentTarget(index);
                        if (eventTarget != target)
                            continue;
                        entries.Add(string.Join("|",
                            GlobalObjectId.GetGlobalObjectIdSlow(button).ToString(),
                            index.ToString(),
                            GlobalObjectId.GetGlobalObjectIdSlow(eventTarget).ToString(),
                            button.onClick.GetPersistentMethodName(index)));
                    }
                }
            }
            return entries.OrderBy(value => value, StringComparer.Ordinal).ToArray();
        }

        private static void ValidateExpectedUnityEvents(string[] events, FormBindings bindings,
            MultiplayerUI target, GameObject canvas)
        {
            Dictionary<string, string> expectedMethods = new Dictionary<string, string>
            {
                { "388361120", "JoinGame" },
                { "1029397678", "CloseJoinCanvas" },
                { "1977520011", "JoinRelayGame" },
                { "1286702588", "CloseRelayJoinCanvas" },
                { "431953534", "CreateGame" },
                { "1874130445", "CloseHostCanvas" },
                { "1257705016", "CreateRelayGame" },
                { "1247638896", "CloseRelayHostCanvas" }
            };
            Dictionary<string, GameObject> expectedRoots = new Dictionary<string, GameObject>
            {
                { "388361120", bindings.LocalJoinRoot },
                { "1029397678", bindings.LocalJoinRoot },
                { "1977520011", bindings.RelayJoinRoot },
                { "1286702588", bindings.RelayJoinRoot },
                { "431953534", bindings.LocalHostRoot },
                { "1874130445", bindings.LocalHostRoot },
                { "1257705016", bindings.RelayHostRoot },
                { "1247638896", bindings.RelayHostRoot }
            };

            if (events.Length != expectedMethods.Count)
                throw new InvalidOperationException("Expected exactly eight original MultiplayerUI Button UnityEvents, found " + events.Length + ".");

            string targetId = GlobalObjectId.GetGlobalObjectIdSlow(target).ToString();
            Dictionary<string, string> actualMethods = new Dictionary<string, string>();
            foreach (string entry in events)
            {
                string[] parts = entry.Split('|');
                if (parts.Length != 4)
                    throw new InvalidOperationException("Malformed persistent UnityEvent audit entry: " + entry);
                string buttonFileId = GetLocalFileId(parts[0]);
                if (!expectedMethods.TryGetValue(buttonFileId, out string expectedMethod) ||
                    expectedMethod != parts[3] || parts[1] != "0" || parts[2] != targetId)
                    throw new InvalidOperationException("Persistent UnityEvent source/target/method changed: " + entry);
                if (actualMethods.ContainsKey(buttonFileId))
                    throw new InvalidOperationException("Duplicate persistent UnityEvent source Button fileID: " + buttonFileId);
                actualMethods.Add(buttonFileId, parts[3]);
            }

            Button[] buttons = canvas.GetComponentsInChildren<Button>(true);
            foreach (KeyValuePair<string, string> expected in expectedMethods)
            {
                if (!actualMethods.TryGetValue(expected.Key, out string actualMethod) || actualMethod != expected.Value)
                    throw new InvalidOperationException("Original UnityEvent Button fileID " + expected.Key + " is missing or has the wrong method.");

                Button button = buttons.SingleOrDefault(candidate => GetLocalFileId(
                    GlobalObjectId.GetGlobalObjectIdSlow(candidate).ToString()) == expected.Key);
                if (button == null || button.onClick.GetPersistentEventCount() != 1 ||
                    button.onClick.GetPersistentTarget(0) != target ||
                    button.onClick.GetPersistentMethodName(0) != expected.Value ||
                    !button.transform.IsChildOf(expectedRoots[expected.Key].transform))
                    throw new InvalidOperationException("Original UnityEvent Button " + expected.Key +
                        " changed its component, persistent listener or connection-form hierarchy.");
            }
        }

        private static string GetLocalFileId(string globalId)
        {
            string[] parts = globalId.Split('-');
            if (parts.Length < 3)
                throw new InvalidOperationException("Invalid GlobalObjectId: " + globalId);
            return parts[parts.Length - 2];
        }

        private static void ValidateCodePresentationBinding(MultiplayerUI multiplayerUI, MultiplayerCodePresentationAdapter codeAdapter)
        {
            SerializedObject manager = new SerializedObject(multiplayerUI);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo provider = typeof(MultiplayerUI).GetProperty("CodePresentation", flags);
            UIManager uiManager = multiplayerUI.GetComponent<UIManager>();
            MethodInfo resolver = typeof(UIManager).GetMethod("ResolveMultiplayerCodePresentation", flags);
            if (manager.FindProperty("codePresentationComponent") != null ||
                typeof(MultiplayerUI).GetField("codePresentationComponent", flags) != null ||
                provider == null || provider.PropertyType != typeof(IMultiplayerCodePresentation) ||
                uiManager == null || resolver == null || !(codeAdapter is IMultiplayerCodePresentation))
                throw new InvalidOperationException("MultiplayerUI code presentation must resolve through UIManager's cached Canvas provider.");
            resolver.Invoke(uiManager, null);
            if (!ReferenceEquals(uiManager.MultiplayerCodePresentation, codeAdapter))
                throw new InvalidOperationException("UIManager did not cache the exact active MultiplayerCodePresentationAdapter.");
            SerializedObject adapter = new SerializedObject(codeAdapter);
            CodeUI codeUI = adapter.FindProperty("codeUI")?.objectReferenceValue as CodeUI;
            if (codeUI == null || codeUI.gameObject.name != "CodeButton" || codeUI.GetComponent<Button>() == null ||
                codeUI.GetComponent<Image>() == null || codeUI.GetComponentInChildren<TMP_Text>(true) == null)
                throw new InvalidOperationException("Existing MultiplayerCodePresentation binding or Button/Image/TMP hierarchy changed.");
            RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(codeUI).ToString(), 205016629, "CodeUI");
        }

        private static string[] ValidateLogPanelFeedbackBinding(Scene scene)
        {
            UIManager[] managers = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<UIManager>(true)).ToArray();
            if (managers.Length != 1 || !managers[0].isActiveAndEnabled)
                throw new InvalidOperationException("Expected one enabled UIManager to compose the existing error LogPanel.");

            UIManager manager = managers[0];
            LogPanel panel = manager.GetComponentsInChildren<MonoBehaviour>(true).OfType<LogPanel>().SingleOrDefault();
            ILogPanelPresentation provider = manager.GetComponentsInChildren<MonoBehaviour>(true)
                .OfType<ILogPanelPresentation>().SingleOrDefault();
            LogPanelPresentationAdapter view = panel != null ? panel.GetComponent<LogPanelPresentationAdapter>() : null;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo presentationProperty = typeof(UIManager).GetProperty("LogPanel", flags);
            if (typeof(UIManager).GetField("LogPanel", flags) != null ||
                presentationProperty == null || presentationProperty.PropertyType != typeof(ILogPanelPresentation) ||
                !ReferenceEquals(provider, panel))
                throw new InvalidOperationException("UIManager must resolve the inactive LogPanel view through ILogPanelPresentation composition.");
            if (panel == null || view == null || view.LogText == null || view.Button == null ||
                !view.LogText.transform.IsChildOf(panel.transform) ||
                !view.Button.transform.IsChildOf(panel.transform))
                throw new InvalidOperationException("UIManager.LogPanel must retain its existing Text and confirm Button references.");

            if (view.Button.onClick.GetPersistentEventCount() != 1 ||
                view.Button.onClick.GetPersistentTarget(0) != panel ||
                view.Button.onClick.GetPersistentMethodName(0) != "Confirm")
                throw new InvalidOperationException("The existing LogPanel confirm Button must retain its persistent LogPanel.Confirm listener.");

            return new[]
            {
                GlobalObjectId.GetGlobalObjectIdSlow(manager).ToString(),
                GlobalObjectId.GetGlobalObjectIdSlow(panel).ToString(),
                GlobalObjectId.GetGlobalObjectIdSlow(view).ToString(),
                GlobalObjectId.GetGlobalObjectIdSlow(view.LogText).ToString(),
                GlobalObjectId.GetGlobalObjectIdSlow(view.ButtonText).ToString(),
                GlobalObjectId.GetGlobalObjectIdSlow(view.Button).ToString()
            };
        }

        private static void VerifyConnectionFormsPreviewContract()
        {
            Scene previewScene = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject canvas = new GameObject("ConnectionFormsPreview", typeof(RectTransform));
                GameObject localHost = CreateFormRoot("LocalHost", canvas.transform);
                GameObject localJoin = CreateFormRoot("LocalJoin", canvas.transform);
                GameObject relayHost = CreateFormRoot("RelayHost", canvas.transform);
                GameObject relayJoin = CreateFormRoot("RelayJoin", canvas.transform);
                TMP_InputField hostAddress = CreateInput("HostAddress", localHost.transform);
                TMP_InputField hostPort = CreateInput("HostPort", localHost.transform);
                TMP_InputField hostPassword = CreateInput("HostPassword", localHost.transform);
                TMP_InputField joinAddress = CreateInput("JoinAddress", localJoin.transform);
                TMP_InputField joinPort = CreateInput("JoinPort", localJoin.transform);
                TMP_InputField joinPassword = CreateInput("JoinPassword", localJoin.transform);
                TMP_InputField relayHostPassword = CreateInput("RelayHostPassword", relayHost.transform);
                TMP_InputField relayCode = CreateInput("RelayCode", relayJoin.transform);
                TMP_InputField relayPassword = CreateInput("RelayPassword", relayJoin.transform);
                TMP_Text relayStatus = CreateText("RelayStatus", relayJoin.transform);
                SceneManager.MoveGameObjectToScene(canvas, previewScene);

                MultiplayerConnectionFormsAdapter adapter = canvas.AddComponent<MultiplayerConnectionFormsAdapter>();
                AssignPreviewForms(adapter, new FormBindingsPreview
                {
                    LocalHost = localHost,
                    LocalJoin = localJoin,
                    RelayHost = relayHost,
                    RelayJoin = relayJoin,
                    HostAddress = hostAddress,
                    HostPort = hostPort,
                    HostPassword = hostPassword,
                    JoinAddress = joinAddress,
                    JoinPort = joinPort,
                    JoinPassword = joinPassword,
                    RelayHostPassword = relayHostPassword,
                    RelayCode = relayCode,
                    RelayPassword = relayPassword,
                    RelayStatus = relayStatus
                });

                LocalHostConnectionFormPresenter localHostPresenter = canvas.GetComponent<LocalHostConnectionFormPresenter>();
                LocalJoinConnectionFormPresenter localJoinPresenter = canvas.GetComponent<LocalJoinConnectionFormPresenter>();
                RelayHostConnectionFormPresenter relayHostPresenter = canvas.GetComponent<RelayHostConnectionFormPresenter>();
                RelayJoinConnectionFormPresenter relayJoinPresenter = canvas.GetComponent<RelayJoinConnectionFormPresenter>();
                MonoBehaviour[] presenters = { localHostPresenter, localJoinPresenter, relayHostPresenter, relayJoinPresenter };
                if (presenters.Any(presenter => presenter == null || !presenter.isActiveAndEnabled))
                    throw new InvalidOperationException("Connection form presenters must stay enabled on the Canvas while form roots are inactive.");
                foreach (MonoBehaviour presenter in presenters)
                {
                    foreach (string callback in new[] { "Awake", "OnEnable", "OnDisable", "Start", "OnDestroy" })
                    {
                        if (presenter.GetType().GetMethod(callback,
                            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly) != null)
                            throw new InvalidOperationException(presenter.GetType().Name + " must not declare lifecycle callback " + callback + ".");
                    }
                }

                hostAddress.text = "host-address-stale";
                hostPort.text = "host-port-stale";
                hostPassword.text = "host-password-stale";
                joinAddress.text = "join-address-stale";
                joinPort.text = "join-port-stale";
                joinPassword.text = "join-password-stale";
                relayHostPassword.text = "relay-host-password-stale";
                relayCode.text = "relay-code-stale";
                relayPassword.text = "relay-password-stale";
                relayStatus.text = "relay-status-stale";

                adapter.Initialize();
                if (localHost.activeSelf || localJoin.activeSelf || relayHost.activeSelf || relayJoin.activeSelf ||
                    hostAddress.text != "" || hostPort.text != "7777" || hostPassword.text != "" ||
                    joinAddress.text != "" || joinPort.text != "7777" || joinPassword.text != "" ||
                    relayHostPassword.text != "" || relayCode.text != "" || relayPassword.text != "" ||
                    relayStatus.text != "")
                    throw new InvalidOperationException("Connection form initialization did not reset fields and hide every form.");

                if (!adapter.TryGetPort(MultiplayerConnectionForm.LocalHost, out int defaultHostPort) || defaultHostPort != 7777)
                    throw new InvalidOperationException("Connection form adapter did not supply the default host port.");
                hostPort.text = "invalid";
                if (adapter.TryGetPort(MultiplayerConnectionForm.LocalHost, out _))
                    throw new InvalidOperationException("Connection form adapter accepted a non-numeric port.");
                hostPort.text = "65536";
                if (adapter.TryGetPort(MultiplayerConnectionForm.LocalHost, out _))
                    throw new InvalidOperationException("Connection form adapter accepted an out-of-range port.");
                hostPort.text = "";
                adapter.Show(MultiplayerConnectionForm.LocalHost);
                if (hostPort.text != "7777" || !adapter.IsLocalHostAddressEmpty)
                    throw new InvalidOperationException("Local host Show did not ensure the default port or report an empty address.");
                adapter.SetLocalHostAddressIfEmpty("198.51.100.5");
                if (hostAddress.text != "198.51.100.5" || adapter.IsLocalHostAddressEmpty)
                    throw new InvalidOperationException("Local host presenter did not set an empty address.");
                hostAddress.text = "192.0.2.10";
                adapter.SetLocalHostAddressIfEmpty("203.0.113.99");
                if (hostAddress.text != "192.0.2.10")
                    throw new InvalidOperationException("Local host presenter overwrote a user-edited address.");
                if (!localHostPresenter.isActiveAndEnabled || !localJoinPresenter.isActiveAndEnabled ||
                    !relayHostPresenter.isActiveAndEnabled || !relayJoinPresenter.isActiveAndEnabled)
                    throw new InvalidOperationException("Toggling a form root changed presenter component lifetimes.");
                hostPassword.text = "host-secret";
                LocalHostConnectionInput hostInput = adapter.ReadLocalHost();
                if (!localHost.activeSelf || localJoin.activeSelf || relayHost.activeSelf || relayJoin.activeSelf ||
                    hostInput.Address != "192.0.2.10" || hostInput.Port != "7777" || hostInput.Password != "host-secret")
                    throw new InvalidOperationException("Local host form visibility or data contract failed.");

                joinAddress.text = "stale-address";
                joinPort.text = "12345";
                joinPassword.text = "stale-password";
                adapter.Show(MultiplayerConnectionForm.LocalJoin);
                if (localHost.activeSelf || !localJoin.activeSelf || joinAddress.text != "" ||
                    joinPort.text != "7777" || joinPassword.text != "")
                    throw new InvalidOperationException("Local join navigation/reset behavior changed.");
                joinAddress.text = "198.51.100.20";
                joinPassword.text = "local-join-secret";
                LocalJoinConnectionInput joinInput = adapter.ReadLocalJoin();
                if (joinInput.Address != "198.51.100.20" || joinInput.Port != "7777" ||
                    joinInput.Password != "local-join-secret" ||
                    !adapter.TryGetPort(MultiplayerConnectionForm.LocalJoin, out int joinPortValue) || joinPortValue != 7777)
                    throw new InvalidOperationException("Local join presenter read/port contract failed.");
                joinPort.text = "invalid";
                if (adapter.TryGetPort(MultiplayerConnectionForm.LocalJoin, out _))
                    throw new InvalidOperationException("Local join presenter accepted a non-numeric port.");
                joinPort.text = "65536";
                if (adapter.TryGetPort(MultiplayerConnectionForm.LocalJoin, out _))
                    throw new InvalidOperationException("Local join presenter accepted an out-of-range port.");
                joinPort.text = "";
                if (!adapter.TryGetPort(MultiplayerConnectionForm.LocalJoin, out joinPortValue) ||
                    joinPortValue != 7777 || joinPort.text != "7777")
                    throw new InvalidOperationException("Local join presenter did not restore the default port for an empty value.");

                relayHostPassword.text = "relay-host-secret";
                adapter.Show(MultiplayerConnectionForm.RelayHost);
                if (!relayHost.activeSelf || localJoin.activeSelf ||
                    adapter.ReadRelayHostPassword() != "relay-host-secret" ||
                    adapter.SetStatus(MultiplayerConnectionForm.RelayHost, "no status view"))
                    throw new InvalidOperationException("Relay host presenter read/null-status contract failed.");

                relayCode.text = "stale-code";
                relayPassword.text = "stale-password";
                relayStatus.text = "stale-status";
                adapter.Show(MultiplayerConnectionForm.RelayJoin);
                if (!relayJoin.activeSelf || localHost.activeSelf || localJoin.activeSelf || relayHost.activeSelf ||
                    relayCode.text != "" || relayPassword.text != "" || relayStatus.text != "")
                    throw new InvalidOperationException("Relay join Show did not reset its fields/status after activation.");
                relayCode.text = "TESTCODE";
                relayPassword.text = "join-secret";
                if (!adapter.SetStatus(MultiplayerConnectionForm.RelayJoin, "simulated service error"))
                    throw new InvalidOperationException("Connection forms adapter rejected an assigned optional status target.");
                RelayJoinConnectionInput relayInput = adapter.ReadRelayJoin();
                if (!relayJoin.activeSelf || localJoin.activeSelf || relayInput.Code != "TESTCODE" ||
                    relayInput.Password != "join-secret" || relayStatus.text != "simulated service error")
                    throw new InvalidOperationException("Relay join form data/status contract failed.");

                if (adapter.SetStatus(MultiplayerConnectionForm.LocalHost, "no status view") ||
                    adapter.SetStatus(MultiplayerConnectionForm.LocalJoin, "no status view"))
                    throw new InvalidOperationException("A form without an optional status TMP unexpectedly accepted status text.");

                adapter.Hide(MultiplayerConnectionForm.RelayJoin);
                if (relayJoin.activeSelf || !localHostPresenter.isActiveAndEnabled ||
                    !localJoinPresenter.isActiveAndEnabled || !relayHostPresenter.isActiveAndEnabled ||
                    !relayJoinPresenter.isActiveAndEnabled)
                    throw new InvalidOperationException("Connection form Hide did not deactivate the selected root.");

                adapter.Show(MultiplayerConnectionForm.LocalHost);
                adapter.Hide(MultiplayerConnectionForm.LocalHost);
                adapter.Show(MultiplayerConnectionForm.LocalJoin);
                adapter.Hide(MultiplayerConnectionForm.LocalJoin);
                adapter.Show(MultiplayerConnectionForm.RelayHost);
                adapter.Hide(MultiplayerConnectionForm.RelayHost);
                if (localHost.activeSelf || localJoin.activeSelf || relayHost.activeSelf || relayJoin.activeSelf ||
                    presenters.Any(presenter => !presenter.isActiveAndEnabled))
                    throw new InvalidOperationException("Hiding each form must only deactivate its root and leave all Canvas presenters enabled.");
            }
            finally
            {
                if (previewScene.IsValid())
                    EditorSceneManager.ClosePreviewScene(previewScene);
            }

            VerifyMissingPresenterFallbackPreview();
        }

        private static void VerifyMissingPresenterFallbackPreview()
        {
            Scene previewScene = EditorSceneManager.NewPreviewScene();
            GameObject canvas = null;
            try
            {
                canvas = new GameObject("MissingConnectionPresentersPreview", typeof(RectTransform));
                SceneManager.MoveGameObjectToScene(canvas, previewScene);
                MultiplayerConnectionFormsAdapter adapter = canvas.AddComponent<MultiplayerConnectionFormsAdapter>();

                adapter.Initialize();
                foreach (MultiplayerConnectionForm form in Enum.GetValues(typeof(MultiplayerConnectionForm)))
                {
                    adapter.Show(form);
                    adapter.Hide(form);
                    if (adapter.SetStatus(form, "missing presenter status"))
                        throw new InvalidOperationException("A missing connection-form presenter unexpectedly accepted status text for " + form + ".");
                }

                LocalHostConnectionInput localHost = adapter.ReadLocalHost();
                LocalJoinConnectionInput localJoin = adapter.ReadLocalJoin();
                RelayJoinConnectionInput relayJoin = adapter.ReadRelayJoin();
                if (localHost.Address != "" || localHost.Port != "" || localHost.Password != "" ||
                    localJoin.Address != "" || localJoin.Port != "" || localJoin.Password != "" ||
                    adapter.ReadRelayHostPassword() != "" || relayJoin.Code != "" || relayJoin.Password != "")
                    throw new InvalidOperationException("Missing connection-form presenters must return empty input values.");

                if (!adapter.IsLocalHostAddressEmpty)
                    throw new InvalidOperationException("A missing local-host presenter must report an empty address.");
                adapter.SetLocalHostAddressIfEmpty("198.51.100.7");

                int expectedDefaultPort = adapter.DefaultPort;
                if (expectedDefaultPort != 7777 ||
                    adapter.TryGetPort(MultiplayerConnectionForm.LocalHost, out int hostPort) || hostPort != expectedDefaultPort ||
                    adapter.TryGetPort(MultiplayerConnectionForm.LocalJoin, out int joinPort) || joinPort != expectedDefaultPort ||
                    adapter.TryGetPort(MultiplayerConnectionForm.RelayHost, out int relayHostPort) || relayHostPort != expectedDefaultPort ||
                    adapter.TryGetPort(MultiplayerConnectionForm.RelayJoin, out int relayJoinPort) || relayJoinPort != expectedDefaultPort)
                    throw new InvalidOperationException("Missing connection-form presenters must fail port reads safely and preserve the default out value.");

                Debug.Log("Connection form adapter missing-presenter fallback: PASS (no-throw navigation/reset, empty reads, false status/port results).");
            }
            finally
            {
                if (canvas != null)
                    UnityEngine.Object.DestroyImmediate(canvas);
                if (previewScene.IsValid())
                    EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        private static void VerifySessionServiceEventForwardingPreview()
        {
            Scene previewScene = EditorSceneManager.NewPreviewScene();
            OnlineNetworkClient previousClient = OnlineNetworkClient.Instance;
            GameManager previousGameManager = GameManager.Instance;
            bool previousRunInBackground = Application.runInBackground;
            GameObject clientObject = null;
            GameObject replacementClientObject = null;
            GameObject duplicateClientObject = null;
            GameObject serviceObject = null;
            GameObject gameManagerObject = null;
            try
            {
                clientObject = new GameObject("OnlineNetworkClientEventPreview");
                SceneManager.MoveGameObjectToScene(clientObject, previewScene);
                OnlineNetworkClient client = clientObject.AddComponent<OnlineNetworkClient>();
                OnlineNetworkClient.Instance = client;

                serviceObject = new GameObject("MultiplayerSessionServiceEventPreview");
                SceneManager.MoveGameObjectToScene(serviceObject, previewScene);
                MultiplayerSessionService service = serviceObject.AddComponent<MultiplayerSessionService>();
                MethodInfo onEnable = typeof(MultiplayerSessionService).GetMethod(
                    "OnEnable", BindingFlags.Instance | BindingFlags.NonPublic);
                MethodInfo onDisable = typeof(MultiplayerSessionService).GetMethod(
                    "OnDisable", BindingFlags.Instance | BindingFlags.NonPublic);
                if (onEnable == null || onDisable == null)
                    throw new InvalidOperationException("Session service enable/disable lifecycle methods are missing.");
                onEnable.Invoke(service, null);

                FieldInfo publicIpGeneration = typeof(MultiplayerSessionService).GetField(
                    "publicIpRequestGeneration", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo activePublicIpRequest = typeof(MultiplayerSessionService).GetField(
                    "activePublicIpRequest", BindingFlags.Instance | BindingFlags.NonPublic);
                if (publicIpGeneration == null || activePublicIpRequest == null)
                    throw new InvalidOperationException("Session service public-IP request lifecycle state is missing.");
                int publicIpGenerationBeforeCancel = (int)publicIpGeneration.GetValue(service);
                service.CancelPublicIpAddress();
                if ((int)publicIpGeneration.GetValue(service) != publicIpGenerationBeforeCancel + 1 ||
                    activePublicIpRequest.GetValue(service) != null)
                    throw new InvalidOperationException("Public-IP cancellation did not invalidate the pending request generation and release its request handle.");

                int establishedCalls = 0;
                int messageCalls = 0;
                int confirmCalls = 0;
                string forwardedMessage = null;
                bool forwardedReconnect = false;
                service.ConnectionEstablished += () => establishedCalls++;
                service.ConnectionMessageRequested += (message, reconnect) =>
                {
                    messageCalls++;
                    forwardedMessage = message;
                    forwardedReconnect = reconnect;
                };
                service.ConnectionConfirmRequested += () => confirmCalls++;

                MethodInfo ensureSubscription = typeof(MultiplayerSessionService).GetMethod(
                    "EnsureClientEventSubscription", BindingFlags.Instance | BindingFlags.NonPublic);
                if (ensureSubscription == null)
                    throw new InvalidOperationException("Session service event subscription method is missing.");
                FieldInfo establishedEvent = typeof(OnlineNetworkClient).GetField(
                    "ConnectionEstablished", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo messageEvent = typeof(OnlineNetworkClient).GetField(
                    "ConnectionMessageRequested", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo confirmEvent = typeof(OnlineNetworkClient).GetField(
                    "ConnectionConfirmRequested", BindingFlags.Instance | BindingFlags.NonPublic);
                if (establishedEvent == null || messageEvent == null || confirmEvent == null)
                    throw new InvalidOperationException("OnlineNetworkClient event declarations are missing.");
                ensureSubscription.Invoke(service, null);
                ensureSubscription.Invoke(service, null);

                replacementClientObject = new GameObject("OnlineNetworkClientReplacementPreview");
                SceneManager.MoveGameObjectToScene(replacementClientObject, previewScene);
                OnlineNetworkClient replacementClient = replacementClientObject.AddComponent<OnlineNetworkClient>();
                OnlineNetworkClient.Instance = replacementClient;
                ensureSubscription.Invoke(service, null);

                if (establishedEvent.GetValue(client) != null || messageEvent.GetValue(client) != null ||
                    confirmEvent.GetValue(client) != null)
                    throw new InvalidOperationException("Replacing OnlineNetworkClient left the session service subscribed to the previous client instance.");

                Action establishedHandlers = establishedEvent.GetValue(replacementClient) as Action;
                Action<string, bool> messageHandlers = messageEvent.GetValue(replacementClient) as Action<string, bool>;
                Action confirmHandlers = confirmEvent.GetValue(replacementClient) as Action;
                if (establishedHandlers == null || messageHandlers == null || confirmHandlers == null)
                    throw new InvalidOperationException("Session service did not subscribe to all three OnlineNetworkClient events.");

                if (establishedHandlers.GetInvocationList().Length != 1 || messageHandlers.GetInvocationList().Length != 1 ||
                    confirmHandlers.GetInvocationList().Length != 1)
                    throw new InvalidOperationException("Session service attached duplicate handlers to OnlineNetworkClient.");

                gameManagerObject = new GameObject("GameManagerConnectionSuccessPreview");
                SceneManager.MoveGameObjectToScene(gameManagerObject, previewScene);
                GameManager previewGameManager = gameManagerObject.AddComponent<GameManager>();
                GameManager.Instance = previewGameManager;
                MethodInfo connectSuccess = typeof(OnlineNetworkClient).GetMethod(
                    "ConnectSuccess", BindingFlags.Instance | BindingFlags.NonPublic);
                if (connectSuccess == null)
                    throw new InvalidOperationException("OnlineNetworkClient connection-established producer is missing.");
                connectSuccess.Invoke(replacementClient, null);
                if (establishedCalls != 1 || !previewGameManager.isOnline)
                    throw new InvalidOperationException("The real connection-established producer did not forward exactly once and mark the game online.");
                previewGameManager.isOnline = false;

                messageHandlers.Invoke("forwarded connection message", true);
                confirmHandlers.Invoke();
                if (messageCalls != 1 || confirmCalls != 1 ||
                    forwardedMessage != "forwarded connection message" || !forwardedReconnect)
                    throw new InvalidOperationException("Session service did not forward each network-client event exactly once with its payload.");

                MethodInfo processConnection = typeof(OnlineNetworkClient).GetMethod(
                    "ProcessConnection", BindingFlags.Instance | BindingFlags.NonPublic);
                MethodInfo waitLog = typeof(OnlineNetworkClient).GetMethod(
                    "WaitLog", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(float) }, null);
                FieldInfo responseReceived = typeof(OnlineNetworkClient).GetField(
                    "connectionResponseReceived", BindingFlags.Instance | BindingFlags.NonPublic);
                if (processConnection == null || waitLog == null || responseReceived == null)
                    throw new InvalidOperationException("OnlineNetworkClient rejection/timeout event producers are missing.");
                processConnection.Invoke(replacementClient, new object[] { (byte)1, "{\"msg\":\"simulated server rejection\"}" });
                if (messageCalls != 2 || forwardedMessage != "simulated server rejection" || !forwardedReconnect)
                    throw new InvalidOperationException("The real server-rejection producer did not forward its message and reconnect flag through the session service.");
                responseReceived.SetValue(replacementClient, false);
                System.Collections.IEnumerator startupRoutine = waitLog.Invoke(replacementClient, new object[] { 1f }) as System.Collections.IEnumerator;
                if (startupRoutine == null || !startupRoutine.MoveNext())
                    throw new InvalidOperationException("WaitLog must yield on its first MoveNext even before StartCoroutine assigns waitConnect.");
                responseReceived.SetValue(replacementClient, true);
                while (startupRoutine.MoveNext()) { }

                responseReceived.SetValue(replacementClient, false);
                System.Collections.IEnumerator timeoutRoutine = waitLog.Invoke(replacementClient, new object[] { 0f }) as System.Collections.IEnumerator;
                if (timeoutRoutine == null)
                    throw new InvalidOperationException("OnlineNetworkClient timeout coroutine did not return an enumerator.");
                while (timeoutRoutine.MoveNext()) { }
                if (confirmCalls != 2)
                    throw new InvalidOperationException("The real connection-timeout producer did not forward ConnectionConfirmRequested exactly once.");

                service.enabled = false;
                onDisable.Invoke(service, null);
                bool inactivePublicIpFailed = false;
                System.Collections.IEnumerator inactivePublicIp = service.FetchPublicIpAddress(
                    _ => throw new InvalidOperationException("Disabled session service unexpectedly completed a public-IP request."),
                    _ => inactivePublicIpFailed = true);
                if (inactivePublicIp.MoveNext() || !inactivePublicIpFailed || activePublicIpRequest.GetValue(service) != null)
                    throw new InvalidOperationException("Disabled session service started a public-IP HTTP request instead of failing without network activity.");
                ensureSubscription.Invoke(service, null);
                Action<string, bool> disabledMessageHandlers = messageEvent.GetValue(replacementClient) as Action<string, bool>;
                disabledMessageHandlers?.Invoke("must not be forwarded while disabled", false);
                if (messageCalls != 2)
                    throw new InvalidOperationException("Disabled session service retained network-client event subscriptions.");
                if (establishedEvent.GetValue(replacementClient) != null || messageEvent.GetValue(replacementClient) != null ||
                    confirmEvent.GetValue(replacementClient) != null)
                    throw new InvalidOperationException("A disabled session service re-subscribed when an operation attempted to ensure client events.");

                service.enabled = true;
                onEnable.Invoke(service, null);
                messageHandlers = messageEvent.GetValue(replacementClient) as Action<string, bool>;
                messageHandlers?.Invoke("resubscribed message", false);
                if (messageCalls != 3 || forwardedMessage != "resubscribed message" || forwardedReconnect)
                    throw new InvalidOperationException("Re-enabled session service did not restore exactly one network-client event subscription. " +
                        "calls=" + messageCalls + ", message='" + forwardedMessage + "', reconnect=" + forwardedReconnect +
                        ", handlers=" + (messageHandlers != null ? messageHandlers.GetInvocationList().Length : 0) +
                        ", serviceActive=" + service.isActiveAndEnabled +
                        ", clientCurrent=" + ReferenceEquals(OnlineNetworkClient.Instance, replacementClient));

                MethodInfo clientOnDestroy = typeof(OnlineNetworkClient).GetMethod(
                    "OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic);
                if (clientOnDestroy == null)
                    throw new InvalidOperationException("OnlineNetworkClient destruction cleanup is missing.");

                Action establishedBeforeDuplicateDestroy = establishedEvent.GetValue(replacementClient) as Action;
                Action<string, bool> messageBeforeDuplicateDestroy = messageEvent.GetValue(replacementClient) as Action<string, bool>;
                Action confirmBeforeDuplicateDestroy = confirmEvent.GetValue(replacementClient) as Action;
                NetworkManager networkManagerBeforeDuplicateDestroy = NetworkManager.Singleton;
                duplicateClientObject = new GameObject("OnlineNetworkClientDuplicateDestroyPreview");
                duplicateClientObject.SetActive(false);
                SceneManager.MoveGameObjectToScene(duplicateClientObject, previewScene);
                OnlineNetworkClient duplicateClient = duplicateClientObject.AddComponent<OnlineNetworkClient>();
                clientOnDestroy.Invoke(duplicateClient, null);
                if (!ReferenceEquals(OnlineNetworkClient.Instance, replacementClient) ||
                    !ReferenceEquals(establishedEvent.GetValue(replacementClient), establishedBeforeDuplicateDestroy) ||
                    !ReferenceEquals(messageEvent.GetValue(replacementClient), messageBeforeDuplicateDestroy) ||
                    !ReferenceEquals(confirmEvent.GetValue(replacementClient), confirmBeforeDuplicateDestroy) ||
                    !ReferenceEquals(NetworkManager.Singleton, networkManagerBeforeDuplicateDestroy))
                    throw new InvalidOperationException("Destroying a duplicate OnlineNetworkClient shut down or unsubscribed the persistent owner.");
                UnityEngine.Object.DestroyImmediate(duplicateClientObject);
                duplicateClientObject = null;

                clientOnDestroy.Invoke(replacementClient, null);
                UnityEngine.Object.DestroyImmediate(replacementClientObject);
                replacementClientObject = null;
                OnlineNetworkClient.Instance = null;
                if (establishedEvent.GetValue(replacementClient) != null || messageEvent.GetValue(replacementClient) != null ||
                    confirmEvent.GetValue(replacementClient) != null)
                    throw new InvalidOperationException("Destroyed OnlineNetworkClient retained managed subscribers in its three connection events.");
                ensureSubscription.Invoke(service, null);
                FieldInfo subscribedClientField = typeof(MultiplayerSessionService).GetField(
                    "subscribedClient", BindingFlags.Instance | BindingFlags.NonPublic);
                if (subscribedClientField == null || !ReferenceEquals(subscribedClientField.GetValue(service), null))
                    throw new InvalidOperationException("Session service retained a destroyed OnlineNetworkClient reference after reconciling its subscription.");

                service.enabled = false;
                onDisable.Invoke(service, null);
                UnityEngine.Object.DestroyImmediate(serviceObject);
                serviceObject = null;
            }
            finally
            {
                if (serviceObject != null)
                    UnityEngine.Object.DestroyImmediate(serviceObject);
                if (clientObject != null)
                    UnityEngine.Object.DestroyImmediate(clientObject);
                if (replacementClientObject != null)
                    UnityEngine.Object.DestroyImmediate(replacementClientObject);
                if (duplicateClientObject != null)
                    UnityEngine.Object.DestroyImmediate(duplicateClientObject);
                if (gameManagerObject != null)
                    UnityEngine.Object.DestroyImmediate(gameManagerObject);
                OnlineNetworkClient.Instance = previousClient;
                GameManager.Instance = previousGameManager;
                Application.runInBackground = previousRunInBackground;
                if (previewScene.IsValid())
                    EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        private static void VerifyConnectionFeedbackAdapterPreview()
        {
            Scene previewScene = EditorSceneManager.NewPreviewScene();
            UIManager previousUiManager = UIManager.Instance;
            ILogPanelPresentation previousLogPanelPresentation = LogPanelPresentationRegistry.Current;
            GameObject managerObject = null;
            GameObject logObject = null;
            GameObject adapterObject = null;
            try
            {
                managerObject = new GameObject("UIManagerFeedbackPreview");
                logObject = new GameObject("LogPanelFeedbackPreview");
                logObject.transform.SetParent(managerObject.transform, false);
                logObject.SetActive(false);
                GameObject logTextObject = new GameObject("LogText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                logTextObject.transform.SetParent(logObject.transform, false);
                GameObject buttonObject = new GameObject("ConfirmButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                buttonObject.transform.SetParent(logObject.transform, false);
                GameObject buttonTextObject = new GameObject("ButtonText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                buttonTextObject.transform.SetParent(buttonObject.transform, false);
                LogPanelPresentationAdapter panelView = logObject.AddComponent<LogPanelPresentationAdapter>();
                const BindingFlags viewFlags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(LogPanelPresentationAdapter).GetField("logText", viewFlags).SetValue(panelView, logTextObject.GetComponent<Text>());
                typeof(LogPanelPresentationAdapter).GetField("buttonText", viewFlags).SetValue(panelView, buttonTextObject.GetComponent<Text>());
                typeof(LogPanelPresentationAdapter).GetField("button", viewFlags).SetValue(panelView, buttonObject.GetComponent<Button>());
                adapterObject = new GameObject("ConnectionFeedbackAdapterPreview");
                SceneManager.MoveGameObjectToScene(managerObject, previewScene);
                SceneManager.MoveGameObjectToScene(adapterObject, previewScene);

                LogPanel panel = logObject.AddComponent<LogPanel>();
                UIManager manager = managerObject.AddComponent<UIManager>();
                UIManager.Instance = manager;
                typeof(UIManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(manager, null);
                MultiplayerConnectionFeedbackAdapter adapter = adapterObject.AddComponent<MultiplayerConnectionFeedbackAdapter>();

                int reconnectCalls = 0;
                adapter.ReconnectRequested += () => reconnectCalls++;
                adapter.ShowMessage("retry connection", true);
                if (!panel.gameObject.activeSelf)
                    throw new InvalidOperationException("Feedback adapter did not display a message through the existing LogPanel.");
                panel.Confirm();
                if (reconnectCalls != 1 || panel.gameObject.activeSelf)
                    throw new InvalidOperationException("LogPanel confirmation did not invoke the feedback adapter reconnect callback exactly once.");

                adapter.ShowMessage("no reconnect", false);
                panel.Confirm();
                if (reconnectCalls != 1)
                    throw new InvalidOperationException("A non-reconnect LogPanel message unexpectedly raised ReconnectRequested.");

                adapter.ShowMessage("confirm through adapter", false);
                adapter.Confirm();
                if (panel.gameObject.activeSelf || reconnectCalls != 1)
                    throw new InvalidOperationException("Feedback adapter Confirm did not close the existing LogPanel safely.");
            }
            finally
            {
                UIManager.Instance = previousUiManager;
                LogPanelPresentationRegistry.Unregister(LogPanelPresentationRegistry.Current);
                if (previousLogPanelPresentation != null)
                    LogPanelPresentationRegistry.Register(previousLogPanelPresentation);
                if (adapterObject != null)
                    UnityEngine.Object.DestroyImmediate(adapterObject);
                if (logObject != null)
                    UnityEngine.Object.DestroyImmediate(logObject);
                if (managerObject != null)
                    UnityEngine.Object.DestroyImmediate(managerObject);
                if (previewScene.IsValid())
                    EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        private static void VerifyMultiplayerUiIntegrationPreview()
        {
            Scene previewScene = EditorSceneManager.NewPreviewScene();
            GameObject uiObject = null;
            MultiplayerSessionServiceTestDouble fake = null;
            try
            {
                uiObject = new GameObject("MultiplayerUIIntegrationPreview", typeof(RectTransform));
                uiObject.SetActive(false);
                FormBindingsPreview previewForms = CreatePreviewForms(uiObject.transform);
                // Match level0: there is no designed status TMP under RelayJoin.
                // Errors must use the existing LogPanel feedback route instead.
                UnityEngine.Object.DestroyImmediate(previewForms.RelayStatus.gameObject);
                previewForms.RelayStatus = null;
                SceneManager.MoveGameObjectToScene(uiObject, previewScene);
                MultiplayerConnectionFormsAdapter forms = uiObject.AddComponent<MultiplayerConnectionFormsAdapter>();
                AssignPreviewForms(forms, previewForms);
                uiObject.AddComponent<MultiplayerCodePresentationAdapter>();
                MultiplayerSessionService actualSessionService = uiObject.AddComponent<MultiplayerSessionService>();
                MultiplayerConnectionFeedbackAdapter actualFeedback = uiObject.AddComponent<MultiplayerConnectionFeedbackAdapter>();
                bool invalidAddressAccepted = actualSessionService.TryJoinLocal(
                    "not-an-ip", 7777, "", out string invalidAddressError);
                if (invalidAddressAccepted || string.IsNullOrWhiteSpace(invalidAddressError))
                    throw new InvalidOperationException("Session service invalid LAN address check failed. accepted=" +
                        invalidAddressAccepted + ", error='" + invalidAddressError + "'.");
                bool invalidPortAccepted = actualSessionService.TryJoinLocal(
                    "127.0.0.1", 0, "", out string invalidPortError);
                if (invalidPortAccepted || string.IsNullOrWhiteSpace(invalidPortError))
                    throw new InvalidOperationException("Session service invalid LAN port check failed. accepted=" +
                        invalidPortAccepted + ", error='" + invalidPortError + "'.");
                MultiplayerUI ui = uiObject.AddComponent<MultiplayerUI>();
                SerializedObject uiSerialized = new SerializedObject(ui);
                Assign(uiSerialized, "connectionFormsComponent", forms);
                Assign(uiSerialized, "sessionServiceComponent", actualSessionService);
                Assign(uiSerialized, "connectionFeedbackComponent", actualFeedback);
                uiSerialized.ApplyModifiedPropertiesWithoutUndo();
                fake = new MultiplayerSessionServiceTestDouble();
                SetSessionServiceOverride(ui, fake);
                MultiplayerConnectionFeedbackTestDouble fakeFeedback = new MultiplayerConnectionFeedbackTestDouble();
                SetConnectionFeedbackOverride(ui, fakeFeedback);
                MultiplayerCodePresentationTestDouble fakePresentation = new MultiplayerCodePresentationTestDouble();
                SetCodePresentationOverride(ui, fakePresentation);
                uiObject.SetActive(true);
                MethodInfo onEnable = typeof(MultiplayerUI).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic);
                if (onEnable == null)
                    throw new InvalidOperationException("MultiplayerUI has no connection event subscription lifecycle handler.");
                onEnable.Invoke(ui, null);
                onEnable.Invoke(ui, null);

                fake.RaiseConnectionMessage("simulated connection lost", true);
                fake.RaiseConnectionConfirm();
                if (fakeFeedback.LastMessage != "simulated connection lost" || !fakeFeedback.LastReconnectOnConfirm ||
                    fakeFeedback.MessageCalls != 1 || fakeFeedback.ConfirmCalls != 1)
                    throw new InvalidOperationException("Network client feedback events were not forwarded exactly once through the UI feedback contract.");
                fakeFeedback.RequestReconnect();
                if (!previewForms.LocalJoin.activeSelf)
                    throw new InvalidOperationException("Reconnect feedback did not route back to the local join form.");
                fake.RaiseConnectionEstablished();
                if (previewForms.LocalJoin.activeSelf || previewForms.RelayJoin.activeSelf)
                    throw new InvalidOperationException("Connection-established event did not close the connection forms.");

                fake.RelayHostCompletion = new System.Threading.Tasks.TaskCompletionSource<MultiplayerSessionResult>();
                ui.OpenRelayHostCanvas();
                ui.CreateRelayGame();
                ui.CreateRelayGame();
                if (fake.StartRelayHostCalls != 1)
                    throw new InvalidOperationException("Duplicate Relay host clicks were not serialized by MultiplayerUI.");
                previewForms.HostAddress.text = "127.0.0.1";
                ui.OpenJoinCanvas();
                if (fake.CancelRelayHostCalls != 1)
                    throw new InvalidOperationException("Navigating away did not cancel the pending Relay host operation.");
                fake.RelayHostCompletion.TrySetResult(MultiplayerSessionResult.Failed("cancelled"));

                fake.RelayJoinCompletion = new System.Threading.Tasks.TaskCompletionSource<MultiplayerSessionResult>();
                ui.OpenRelayJoinCanvas();
                previewForms.RelayCode.text = "TESTCODE";
                ui.JoinRelayGame();
                ui.JoinRelayGame();
                if (fake.JoinRelayCalls != 1)
                    throw new InvalidOperationException("Duplicate Relay join clicks were not serialized by MultiplayerUI.");
                ui.OpenHostCanvas();
                if (fake.CancelPendingClientJoinCalls != 1)
                    throw new InvalidOperationException("Navigating away did not cancel the pending Relay join operation.");
                fake.RelayJoinCompletion.TrySetResult(MultiplayerSessionResult.Failed("cancelled"));

                // A LAN StartClient call returns synchronously before NGO has
                // accepted the connection. It must remain cancellable too.
                fake.JoinLocalResult = true;
                ui.OpenJoinCanvas();
                previewForms.JoinAddress.text = "127.0.0.1";
                ui.JoinGame();
                FieldInfo localJoiningField = typeof(MultiplayerUI).GetField("isJoiningLocalGame", BindingFlags.Instance | BindingFlags.NonPublic);
                if (localJoiningField == null || !(bool)localJoiningField.GetValue(ui) || fake.JoinLocalCalls != 1 ||
                    previewForms.LocalJoin.activeSelf)
                    throw new InvalidOperationException("A successful LAN client start was not retained as a pending connection.");
                ui.JoinGame();
                if (fake.JoinLocalCalls != 1)
                    throw new InvalidOperationException("Duplicate LAN join clicks were not serialized by MultiplayerUI.");
                int localCancelCount = fake.CancelPendingClientJoinCalls;
                ui.OpenRelayHostCanvas();
                if (fake.CancelPendingClientJoinCalls != localCancelCount + 1 || (bool)localJoiningField.GetValue(ui))
                    throw new InvalidOperationException("Navigation did not cancel a LAN client waiting for connection acceptance.");

                ui.OpenJoinCanvas();
                previewForms.JoinAddress.text = "127.0.0.1";
                ui.JoinGame();
                if (!(bool)localJoiningField.GetValue(ui))
                    throw new InvalidOperationException("LAN join state was not retained until ConnectionEstablished.");
                fake.RaiseConnectionEstablished();
                if ((bool)localJoiningField.GetValue(ui))
                    throw new InvalidOperationException("ConnectionEstablished did not release the pending LAN join state.");

                // NGO StartClient may succeed before the actual connection is
                // established. Navigation during that handshake must still
                // cancel the pending client rather than merely hiding the form.
                fake.RelayJoinCompletion = null;
                fake.RelayJoinResult = MultiplayerSessionResult.Succeeded();
                ui.OpenRelayJoinCanvas();
                previewForms.RelayCode.text = "TESTCODE";
                ui.JoinRelayGame();
                FieldInfo joiningField = typeof(MultiplayerUI).GetField("isJoiningRelayGame", BindingFlags.Instance | BindingFlags.NonPublic);
                if (joiningField == null || !(bool)joiningField.GetValue(ui))
                    throw new InvalidOperationException("A successful NGO client start was incorrectly treated as a completed Relay connection.");
                int cancellationsAfterClientStart = fake.CancelPendingClientJoinCalls;
                ui.OpenHostCanvas();
                if (fake.CancelPendingClientJoinCalls != cancellationsAfterClientStart + 1)
                    throw new InvalidOperationException("Navigation did not cancel a Relay client still waiting for connection acceptance.");

                // A terminal connection event releases the pending state so a
                // later navigation does not cancel an already-connected client.
                ui.OpenRelayJoinCanvas();
                previewForms.RelayCode.text = "TESTCODE";
                ui.JoinRelayGame();
                if (!(bool)joiningField.GetValue(ui))
                    throw new InvalidOperationException("Relay join state was not retained until ConnectionEstablished.");
                fake.RaiseConnectionEstablished();
                if ((bool)joiningField.GetValue(ui))
                    throw new InvalidOperationException("ConnectionEstablished did not release the pending Relay join state.");

                fake.RelayHostCompletion = null;
                fake.RelayHostResult = MultiplayerSessionResult.Succeeded("UNRENDERABLE");
                ui.OpenRelayHostCanvas();
                ui.CreateRelayGame();
                if (fake.LeaveCalls != 1 || fakePresentation.ShowCalls != 1)
                    throw new InvalidOperationException("A failed join-code presentation did not close the newly created session.");

                fake.RelayJoinCompletion = null;
                fake.RelayJoinResult = MultiplayerSessionResult.Failed("simulated relay service failure");
                ui.OpenRelayJoinCanvas();
                previewForms.RelayCode.text = "TESTCODE";
                ui.JoinRelayGame();
                if (previewForms.RelayStatus != null || fakeFeedback.LastMessage != "simulated relay service failure" ||
                    fakeFeedback.MessageCalls < 2)
                    throw new InvalidOperationException("Relay service failure was not routed to the existing feedback adapter when no status TMP is assigned.");

                fake.RelayJoinCompletion = new System.Threading.Tasks.TaskCompletionSource<MultiplayerSessionResult>();
                ui.JoinRelayGame();
                if (joiningField == null || !(bool)joiningField.GetValue(ui))
                    throw new InvalidOperationException("Relay join smoke test did not leave a pending UI operation before destruction.");
                int cancellationsBeforeDestroy = fake.CancelPendingClientJoinCalls;
                MethodInfo onDisable = typeof(MultiplayerUI).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic);
                if (onDisable == null)
                    throw new InvalidOperationException("MultiplayerUI has no disable lifecycle cancellation handler.");
                onDisable.Invoke(ui, null);
                if (fake.CancelPendingClientJoinCalls != cancellationsBeforeDestroy + 1)
                    throw new InvalidOperationException("MultiplayerUI disable lifecycle did not cancel its pending Relay join.");
                int feedbackCallsBeforeDisableEvent = fakeFeedback.MessageCalls;
                fake.RaiseConnectionMessage("must not reach disabled UI", false);
                fakeFeedback.RequestReconnect();
                if (fakeFeedback.MessageCalls != feedbackCallsBeforeDisableEvent || previewForms.LocalJoin.activeSelf)
                    throw new InvalidOperationException("Disabled MultiplayerUI retained a stale connection-event listener.");
                UnityEngine.Object.DestroyImmediate(ui);
                UnityEngine.Object.DestroyImmediate(uiObject);
                uiObject = null;
                fake.RelayJoinCompletion.TrySetResult(MultiplayerSessionResult.Failed("destroyed"));
            }
            finally
            {
                if (uiObject != null)
                    UnityEngine.Object.DestroyImmediate(uiObject);
                if (previewScene.IsValid())
                    EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        private static void SetSessionServiceOverride(MultiplayerUI multiplayerUI, IMultiplayerSessionService service)
        {
            FieldInfo field = typeof(MultiplayerUI).GetField("sessionServiceOverride",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
                throw new InvalidOperationException("MultiplayerUI editor service-injection seam is missing.");
            field.SetValue(multiplayerUI, service);
        }

        private static void SetConnectionFeedbackOverride(MultiplayerUI multiplayerUI, IMultiplayerConnectionFeedback feedback)
        {
            FieldInfo field = typeof(MultiplayerUI).GetField("connectionFeedbackOverride",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
                throw new InvalidOperationException("MultiplayerUI editor feedback-injection seam is missing.");
            field.SetValue(multiplayerUI, feedback);
        }

        private static void SetCodePresentationOverride(MultiplayerUI multiplayerUI, IMultiplayerCodePresentation presentation)
        {
            FieldInfo field = typeof(MultiplayerUI).GetField("codePresentationOverride",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
                throw new InvalidOperationException("MultiplayerUI editor presentation-injection seam is missing.");
            field.SetValue(multiplayerUI, presentation);
        }

        private sealed class FormBindingsPreview
        {
            public GameObject LocalHost;
            public GameObject LocalJoin;
            public GameObject RelayHost;
            public GameObject RelayJoin;
            public TMP_InputField HostAddress;
            public TMP_InputField HostPort;
            public TMP_InputField HostPassword;
            public TMP_InputField JoinAddress;
            public TMP_InputField JoinPort;
            public TMP_InputField JoinPassword;
            public TMP_InputField RelayHostPassword;
            public TMP_InputField RelayCode;
            public TMP_InputField RelayPassword;
            public TMP_Text RelayStatus;
        }

        private static FormBindingsPreview CreatePreviewForms(Transform parent)
        {
            FormBindingsPreview result = new FormBindingsPreview
            {
                LocalHost = CreateFormRoot("LocalHost", parent),
                LocalJoin = CreateFormRoot("LocalJoin", parent),
                RelayHost = CreateFormRoot("RelayHost", parent),
                RelayJoin = CreateFormRoot("RelayJoin", parent)
            };
            result.HostAddress = CreateInput("HostAddress", result.LocalHost.transform);
            result.HostPort = CreateInput("HostPort", result.LocalHost.transform);
            result.HostPassword = CreateInput("HostPassword", result.LocalHost.transform);
            result.JoinAddress = CreateInput("JoinAddress", result.LocalJoin.transform);
            result.JoinPort = CreateInput("JoinPort", result.LocalJoin.transform);
            result.JoinPassword = CreateInput("JoinPassword", result.LocalJoin.transform);
            result.RelayHostPassword = CreateInput("RelayHostPassword", result.RelayHost.transform);
            result.RelayCode = CreateInput("RelayCode", result.RelayJoin.transform);
            result.RelayPassword = CreateInput("RelayPassword", result.RelayJoin.transform);
            result.RelayStatus = CreateText("RelayStatus", result.RelayJoin.transform);
            return result;
        }

        private static void AssignPreviewForms(MultiplayerConnectionFormsAdapter adapter, FormBindingsPreview preview)
        {
            LocalHostConnectionFormPresenter localHost = adapter.gameObject.AddComponent<LocalHostConnectionFormPresenter>();
            SerializedObject localHostSerialized = new SerializedObject(localHost);
            Assign(localHostSerialized, "root", preview.LocalHost);
            Assign(localHostSerialized, "addressInput", preview.HostAddress);
            Assign(localHostSerialized, "portInput", preview.HostPort);
            Assign(localHostSerialized, "passwordInput", preview.HostPassword);
            Assign(localHostSerialized, "statusText", null);
            localHostSerialized.ApplyModifiedPropertiesWithoutUndo();

            LocalJoinConnectionFormPresenter localJoin = adapter.gameObject.AddComponent<LocalJoinConnectionFormPresenter>();
            SerializedObject localJoinSerialized = new SerializedObject(localJoin);
            Assign(localJoinSerialized, "root", preview.LocalJoin);
            Assign(localJoinSerialized, "addressInput", preview.JoinAddress);
            Assign(localJoinSerialized, "portInput", preview.JoinPort);
            Assign(localJoinSerialized, "passwordInput", preview.JoinPassword);
            Assign(localJoinSerialized, "statusText", null);
            localJoinSerialized.ApplyModifiedPropertiesWithoutUndo();

            RelayHostConnectionFormPresenter relayHost = adapter.gameObject.AddComponent<RelayHostConnectionFormPresenter>();
            SerializedObject relayHostSerialized = new SerializedObject(relayHost);
            Assign(relayHostSerialized, "root", preview.RelayHost);
            Assign(relayHostSerialized, "passwordInput", preview.RelayHostPassword);
            Assign(relayHostSerialized, "statusText", null);
            relayHostSerialized.ApplyModifiedPropertiesWithoutUndo();

            RelayJoinConnectionFormPresenter relayJoin = adapter.gameObject.AddComponent<RelayJoinConnectionFormPresenter>();
            SerializedObject relayJoinSerialized = new SerializedObject(relayJoin);
            Assign(relayJoinSerialized, "root", preview.RelayJoin);
            Assign(relayJoinSerialized, "codeInput", preview.RelayCode);
            Assign(relayJoinSerialized, "passwordInput", preview.RelayPassword);
            Assign(relayJoinSerialized, "statusText", preview.RelayStatus);
            relayJoinSerialized.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject serialized = new SerializedObject(adapter);
            Assign(serialized, "localHostPresenter", localHost);
            Assign(serialized, "localJoinPresenter", localJoin);
            Assign(serialized, "relayHostPresenter", relayHost);
            Assign(serialized, "relayJoinPresenter", relayJoin);
            AssignInt(serialized, "defaultPort", 7777);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateFormRoot(string name, Transform parent)
        {
            GameObject root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            return root;
        }

        private static TMP_InputField CreateInput(string name, Transform parent)
        {
            GameObject inputObject = new GameObject(name, typeof(RectTransform));
            inputObject.transform.SetParent(parent, false);
            return inputObject.AddComponent<TMP_InputField>();
        }

        private static TMP_Text CreateText(string name, Transform parent)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            textObject.transform.SetParent(parent, false);
            return textObject.AddComponent<TextMeshProUGUI>();
        }

        private static void Assign(SerializedObject serialized, string propertyName, UnityEngine.Object value)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
                throw new InvalidOperationException("Serialized field not found: " + propertyName);
            property.objectReferenceValue = value;
        }

        private static void AssignInt(SerializedObject serialized, string propertyName, int value)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
                throw new InvalidOperationException("Serialized integer field not found: " + propertyName);
            property.intValue = value;
        }

        private static void RequireReference(SerializedObject serialized, string propertyName, UnityEngine.Object expected)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || property.objectReferenceValue != expected)
                throw new InvalidOperationException("Serialized reference mismatch: " + propertyName);
        }

        private static void RequireNull(SerializedObject serialized, string propertyName)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || property.objectReferenceValue != null)
                throw new InvalidOperationException("Expected unassigned optional TMP status target: " + propertyName);
        }

        private static T RequireSingle<T>(GameObject target, string label) where T : Component
        {
            T[] components = target.GetComponents<T>();
            if (components.Length != 1)
                throw new InvalidOperationException("Expected exactly one " + label + " on " + target.name + ".");
            return components[0];
        }

        private static T RequireAtMostOne<T>(GameObject target) where T : Component
        {
            T[] components = target.GetComponents<T>();
            if (components.Length > 1)
                throw new InvalidOperationException("Duplicate " + typeof(T).Name + " components on " + target.name + ".");
            return components.Length == 1 ? components[0] : null;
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

        private static int ReadRelayMaxConnections(byte[] sceneBytes)
        {
            string sceneText = new UTF8Encoding(false).GetString(sceneBytes);
            string managerBlock = System.Text.RegularExpressions.Regex.Match(sceneText,
                @"(?ms)^--- !u!114 &196579827\n.*?(?=^--- !u!|\Z)").Value;
            System.Text.RegularExpressions.Match legacyValue = System.Text.RegularExpressions.Regex.Match(
                managerBlock, @"(?m)^  relayMaxConnections: (\d+)$");
            if (legacyValue.Success && int.TryParse(legacyValue.Groups[1].Value, out int oldValue))
                return Mathf.Clamp(oldValue, 1, 100);

            string serviceBlock = System.Text.RegularExpressions.Regex.Match(sceneText,
                @"(?ms)^--- !u!114 &196579833\n.*?(?=^--- !u!|\Z)").Value;
            System.Text.RegularExpressions.Match currentValue = System.Text.RegularExpressions.Regex.Match(
                serviceBlock, @"(?m)^  relayMaxConnections: (\d+)$");
            return currentValue.Success && int.TryParse(currentValue.Groups[1].Value, out int value)
                ? Mathf.Clamp(value, 1, 100)
                : 3;
        }

        private static byte[] RestoreOriginalYamlWhitespace(byte[] originalBytes, byte[] serializedBytes)
        {
            string originalText = new UTF8Encoding(false).GetString(originalBytes);
            string serializedText = new UTF8Encoding(false).GetString(serializedBytes);
            string newline = originalText.Contains("\r\n") ? "\r\n" : "\n";
            HashSet<string> originalDocumentIds = System.Text.RegularExpressions.Regex.Matches(
                    originalText, @"(?m)^--- !u!\d+ &(\d+)")
                .Cast<System.Text.RegularExpressions.Match>()
                .Select(match => match.Groups[1].Value)
                .ToHashSet(StringComparer.Ordinal);
            string[] originalLines = originalText.Replace("\r\n", "\n").Split('\n');
            string[] serializedLines = serializedText.Replace("\r\n", "\n").Split('\n');
            Dictionary<string, Queue<string>> suffixes = new Dictionary<string, Queue<string>>(StringComparer.Ordinal);

            foreach (string originalLineWithEnding in originalLines)
            {
                string originalLine = originalLineWithEnding.TrimEnd('\r');
                string normalized = originalLine.TrimEnd(' ', '\t');
                string suffix = originalLine.Substring(normalized.Length);
                if (!suffixes.TryGetValue(normalized, out Queue<string> values))
                {
                    values = new Queue<string>();
                    suffixes.Add(normalized, values);
                }
                values.Enqueue(suffix);
            }

            bool insideNewDocument = false;
            for (int index = 0; index < serializedLines.Length; index++)
            {
                string serializedLine = serializedLines[index].TrimEnd('\r');
                if (serializedLine.StartsWith("--- !u!", StringComparison.Ordinal))
                {
                    System.Text.RegularExpressions.Match documentId = System.Text.RegularExpressions.Regex.Match(
                        serializedLine, @"^--- !u!\d+ &(\d+)");
                    insideNewDocument = documentId.Success && !originalDocumentIds.Contains(documentId.Groups[1].Value);
                }

                string normalized = serializedLine.TrimEnd(' ', '\t');
                string suffix = "";
                if (!insideNewDocument && suffixes.TryGetValue(normalized, out Queue<string> values) && values.Count > 0)
                    suffix = values.Dequeue();
                serializedLines[index] = normalized + suffix;
            }

            return new UTF8Encoding(false).GetBytes(string.Join(newline, serializedLines));
        }

        private static byte[] RemoveLegacyRelayCapacityFromManager(byte[] serializedBytes)
        {
            string serializedText = new UTF8Encoding(false).GetString(serializedBytes);
            string pattern = @"(?ms)(^--- !u!114 &196579827\r?\n.*?)(^  relayMaxConnections: \d+\r?\n)";
            string migratedText = new System.Text.RegularExpressions.Regex(pattern).Replace(serializedText, "$1", 1);
            string managerBlock = System.Text.RegularExpressions.Regex.Match(migratedText,
                @"(?ms)^--- !u!114 &196579827\r?\n.*?(?=^--- !u!|\Z)").Value;
            if (System.Text.RegularExpressions.Regex.IsMatch(managerBlock, @"(?m)^  relayMaxConnections:"))
                throw new InvalidOperationException("Could not remove the legacy relayMaxConnections field from MultiplayerUI YAML.");
            return new UTF8Encoding(false).GetBytes(migratedText);
        }

        private static void WriteReports(Scene scene, string canvasId, string managerId, string formsId,
            string serviceId, string feedbackId, string codeAdapterId)
        {
            GameObject canvas = FindRoot(scene, "Canvas");
            FormBindings bindings = ResolveFormBindings(canvas);
            LocalHostConnectionFormPresenter localHostPresenter = RequireSingle<LocalHostConnectionFormPresenter>(canvas, "LocalHostConnectionFormPresenter");
            LocalJoinConnectionFormPresenter localJoinPresenter = RequireSingle<LocalJoinConnectionFormPresenter>(canvas, "LocalJoinConnectionFormPresenter");
            RelayHostConnectionFormPresenter relayHostPresenter = RequireSingle<RelayHostConnectionFormPresenter>(canvas, "RelayHostConnectionFormPresenter");
            RelayJoinConnectionFormPresenter relayJoinPresenter = RequireSingle<RelayJoinConnectionFormPresenter>(canvas, "RelayJoinConnectionFormPresenter");
            string localHostPresenterId = GlobalObjectId.GetGlobalObjectIdSlow(localHostPresenter).ToString();
            string localJoinPresenterId = GlobalObjectId.GetGlobalObjectIdSlow(localJoinPresenter).ToString();
            string relayHostPresenterId = GlobalObjectId.GetGlobalObjectIdSlow(relayHostPresenter).ToString();
            string relayJoinPresenterId = GlobalObjectId.GetGlobalObjectIdSlow(relayJoinPresenter).ToString();
            StringBuilder map = new StringBuilder();
            map.AppendLine("old_owner,old_field,old_target_global_object_id,new_owner,new_owner_global_object_id,new_field,port_contract");
            AddMap(map, "MultiplayerUI", managerId, "hostCanvas", bindings.LocalHostRoot, "LocalHostConnectionFormPresenter", localHostPresenterId, "root", "IMultiplayerConnectionForms via coordinator");
            AddMap(map, "MultiplayerUI", managerId, "hostIPInput", bindings.LocalHostAddress, "LocalHostConnectionFormPresenter", localHostPresenterId, "addressInput", "IMultiplayerConnectionForms via coordinator");
            AddMap(map, "MultiplayerUI", managerId, "hostPortInput", bindings.LocalHostPort, "LocalHostConnectionFormPresenter", localHostPresenterId, "portInput", "IMultiplayerConnectionForms via coordinator");
            AddMap(map, "MultiplayerUI", managerId, "hostPasswordInput", bindings.LocalHostPassword, "LocalHostConnectionFormPresenter", localHostPresenterId, "passwordInput", "IMultiplayerConnectionForms via coordinator");
            AddMap(map, "MultiplayerUI", managerId, "joinCanvas", bindings.LocalJoinRoot, "LocalJoinConnectionFormPresenter", localJoinPresenterId, "root", "IMultiplayerConnectionForms via coordinator");
            AddMap(map, "MultiplayerUI", managerId, "joinIPInput", bindings.LocalJoinAddress, "LocalJoinConnectionFormPresenter", localJoinPresenterId, "addressInput", "IMultiplayerConnectionForms via coordinator");
            AddMap(map, "MultiplayerUI", managerId, "joinPortInput", bindings.LocalJoinPort, "LocalJoinConnectionFormPresenter", localJoinPresenterId, "portInput", "IMultiplayerConnectionForms via coordinator");
            AddMap(map, "MultiplayerUI", managerId, "joinPasswordInput", bindings.LocalJoinPassword, "LocalJoinConnectionFormPresenter", localJoinPresenterId, "passwordInput", "IMultiplayerConnectionForms via coordinator");
            AddMap(map, "MultiplayerUI", managerId, "relayHostCanvas", bindings.RelayHostRoot, "RelayHostConnectionFormPresenter", relayHostPresenterId, "root", "IMultiplayerConnectionForms via coordinator");
            AddMap(map, "MultiplayerUI", managerId, "relayHostPasswordInput", bindings.RelayHostPassword, "RelayHostConnectionFormPresenter", relayHostPresenterId, "passwordInput", "IMultiplayerConnectionForms via coordinator");
            AddMap(map, "MultiplayerUI", managerId, "relayJoinCanvas", bindings.RelayJoinRoot, "RelayJoinConnectionFormPresenter", relayJoinPresenterId, "root", "IMultiplayerConnectionForms via coordinator");
            AddMap(map, "MultiplayerUI", managerId, "relayJoinCodeInput", bindings.RelayJoinCode, "RelayJoinConnectionFormPresenter", relayJoinPresenterId, "codeInput", "IMultiplayerConnectionForms via coordinator");
            AddMap(map, "MultiplayerUI", managerId, "relayJoinPasswordInput", bindings.RelayJoinPassword, "RelayJoinConnectionFormPresenter", relayJoinPresenterId, "passwordInput", "IMultiplayerConnectionForms via coordinator");
            LogPanel logPanel = canvas.GetComponentsInChildren<LogPanel>(true).SingleOrDefault();
            if (logPanel == null)
                throw new InvalidOperationException("Expected exactly one LogPanel view in the Canvas hierarchy.");
            MultiplayerConnectionFeedbackAdapter feedbackAdapter = RequireSingle<MultiplayerConnectionFeedbackAdapter>(canvas, "MultiplayerConnectionFeedbackAdapter");
            if (feedbackId != GlobalObjectId.GetGlobalObjectIdSlow(feedbackAdapter).ToString())
                throw new InvalidOperationException("Connection feedback adapter identity changed while writing reports.");
            string[] logPanelIds = ValidateLogPanelFeedbackBinding(scene);
            AddMap(map, "UIManager", logPanelIds[0], "LogPanelProvider", logPanel, "MultiplayerConnectionFeedbackAdapter", feedbackId, "UIManager.Instance.LogPanel", "ILogPanelPresentation via registry");
            LogPanelPresentationAdapter logPanelView = logPanel.GetComponent<LogPanelPresentationAdapter>();
            AddMap(map, "LogPanelPresentationAdapter", logPanelIds[2], "logText", logPanelView.LogText, "MultiplayerConnectionFeedbackAdapter", feedbackId, "DisplayLog(message)", "existing error text");
            AddMap(map, "LogPanelPresentationAdapter", logPanelIds[2], "buttonText", logPanelView.ButtonText, "MultiplayerConnectionFeedbackAdapter", feedbackId, "DisplayLog(message)", "existing confirmation label");
            AddMap(map, "LogPanelPresentationAdapter", logPanelIds[2], "button", logPanelView.Button, "MultiplayerConnectionFeedbackAdapter", feedbackId, "Confirm()", "existing LogPanel close action");
            Directory.CreateDirectory("AuditReports/UnityEditor");
            int dedicatedStatusTextCount = WriteConnectionStatusTextInventory(bindings);
            if (dedicatedStatusTextCount != 0)
                throw new InvalidOperationException("A dedicated status-labelled TMP_Text exists under a connection form but is not assigned to its status binding.");
            File.WriteAllText(MapPath, map.ToString(), new UTF8Encoding(false));

            string[] events = CapturePersistentEvents(scene, canvas.GetComponent<MultiplayerUI>());
            SerializedObject sessionSerialized = new SerializedObject(canvas.GetComponent<MultiplayerSessionService>());
            int relayMaxConnections = sessionSerialized.FindProperty("relayMaxConnections")?.intValue ?? 0;
            string summary =
                "# Multiplayer connection architecture migration\n\n" +
                "- Canvas identity preserved: `" + canvasId + "`\n" +
                "- MultiplayerUI identity preserved as the UnityEvent compatibility facade: `" + managerId + "`\n" +
                "- New connection forms adapter identity: `" + formsId + "`\n" +
                "- Four passive connection-form presenter identities on the same active Canvas: LocalHost `" + localHostPresenterId + "`, LocalJoin `" + localJoinPresenterId + "`, RelayHost `" + relayHostPresenterId + "`, RelayJoin `" + relayJoinPresenterId + "`.\n" +
                "- New session service identity: `" + serviceId + "`\n" +
                "- New connection feedback adapter identity: `" + feedbackId + "`\n" +
                "- Existing code presentation adapter identity preserved: `" + codeAdapterId + "`\n" +
                "- Before/after migration, form and CodeButton GameObjects, component GlobalObjectIds, activeSelf, serialized RectTransform, Button, Image, TMP, sprite references and nested persistent UnityEvent data are compared exactly.\n" +
                "- The four passive presenters own the original thirteen root/input references: LocalHost 4, LocalJoin 4, RelayHost 2, RelayJoin 3. All nine TMP_InputField component IDs and four root GameObject IDs remain unchanged and distinct in their original hierarchies; no GameObject or Transform was added.\n" +
                "- All four presenter statusText references remain explicitly null because level0 contains no dedicated status text objects. Errors fall back to the existing LogPanel through the feedback adapter; no visual elements or layout were invented.\n" +
                "- MultiplayerConnectionFormsAdapter remains the IMultiplayerConnectionForms compatibility facade and navigation coordinator only; it serializes four presenter references plus defaultPort 7777 and preserves Initialize/Show/Hide order. Presenters are enabled on Canvas 914 and declare no lifecycle callbacks.\n" +
                "- A TMP_Text inventory of all four connection form roots found no dedicated status/error/message text object; input labels/placeholders are recorded in `MultiplayerConnectionStatus-TMP-inventory.csv`.\n" +
                "- Existing error display chain is preserved and validated through ILogPanelPresentation composition: UIManager registry owner `" + logPanelIds[0] + "` -> inactive LogPanel view `" + logPanelIds[1] + "` -> Text `" + logPanelIds[2] + "` and Confirm Button `" + logPanelIds[3] + "`; the button still targets LogPanel.Confirm.\n" +
                "- The default port remains 7777 and all existing form reset/default behaviors are covered by the Preview Scene test.\n" +
                "- MultiplayerUI now consumes IMultiplayerConnectionForms, IMultiplayerSessionService, IMultiplayerConnectionFeedback and IMultiplayerCodePresentation; it no longer references GameManager, OnlineNetworkServer, OnlineNetworkClient, NetworkManager, TMP or UnityWebRequest.\n" +
                "- UIManager resolves and caches IMultiplayerCodePresentation from the active Canvas hierarchy; MultiplayerUI consumes the cached provider without a serialized field or static registry. The adapter retains OnEnable Hide behavior for CodeButton but has no registry lifecycle callback.\n" +
                "- MultiplayerSessionService owns LAN/Relay start/join/leave and cancellation access to existing network services.\n" +
                "- Disabling/destroying the session service aborts pending public-IP HTTP, Relay host allocation and client-only join handshakes before releasing event subscriptions; post-await guards close a host or cancel a client if the service became inactive before completion. Established sessions are not shut down by this lifecycle cleanup.\n" +
                "- Public-IP HTTP lookup is owned by MultiplayerSessionService, with request-generation invalidation and UnityWebRequest.Abort on navigation or service disable; MultiplayerUI no longer owns HTTP/network access.\n" +
                "- Relay max-connections configuration moved from MultiplayerUI to MultiplayerSessionService without changing its effective value: " + relayMaxConnections + ".\n" +
                "- Port defaults/range parsing live in the LocalHost/LocalJoin presenters; the compatibility adapter delegates through IMultiplayerConnectionForms. IP parsing and local connection validation live in the session service.\n" +
                "- OnlineNetworkClient raises connection/message/confirm events; the session service forwards them and MultiplayerConnectionFeedbackAdapter presents them through the existing ILogPanelPresentation registry. The client no longer references UIManager or MultiplayerUI.\n" +
                "- OnlineNetworkClient Relay allocation awaits are generation-guarded; navigation/destruction cancellation prevents a stale allocation from starting a client.\n" +
                "- OnlineNetworkClient destruction cancels pending client-only joins or closes a connected client-only session without shutting down a host/server role.\n" +
                "- Eight persistent Button UnityEvents remain on the original MultiplayerUI component; each source Button fileID, owning form root, listener index, target and method are validated exactly: " + string.Join(", ", events.Select(value => value.Substring(value.LastIndexOf('|') + 1))) + ".\n" +
                "- Preview Scene tests cover form data/reset/visibility, duplicate LAN/Relay join clicks, LAN/Relay handshake cancellation on navigation, public-IP cancellation state, UI disable/destroy cancellation handler, service errors and failed code presentation.\n" +
                "- Preview Scene integration verifies OnlineNetworkClient-to-session event forwarding exactly once, duplicate-subscription prevention, client-instance replacement, disabled/destroyed-client cleanup, and the actual connection-established, server-rejection and timeout event producers.\n" +
                "- Feedback Preview Scene verifies actual LogPanel display/confirmation and reconnect gating; MultiplayerUI integration verifies feedback routing and form closure on connection-established events.\n" +
                "- Scene identity and persistent UnityEvent before/after migration comparison: PASS\n" +
                "- Migration rollback restores the exact original scene bytes and reloads the asset if any post-save validation fails.\n" +
                "- Unity YAML whitespace suffixes are restored from the pre-migration byte snapshot; newly inserted adapter and four presenter component blocks remain whitespace-clean.\n" +
                "- No live Relay service or Play Mode connection was executed by this Editor audit.\n";
            File.WriteAllText(SummaryPath, summary, new UTF8Encoding(false));
        }

        private static int WriteConnectionStatusTextInventory(FormBindings bindings)
        {
            StringBuilder csv = new StringBuilder();
            csv.AppendLine("form_root,relative_path,text_object,global_object_id,input_field_owner,input_field_global_object_id");
            GameObject[] roots = { bindings.LocalHostRoot, bindings.LocalJoinRoot, bindings.RelayHostRoot, bindings.RelayJoinRoot };
            int dedicatedStatusTextCount = 0;
            foreach (GameObject root in roots)
            {
                foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    TMP_InputField inputOwner = text.GetComponentInParent<TMP_InputField>(true);
                    bool statusNamed = System.Text.RegularExpressions.Regex.IsMatch(text.gameObject.name,
                        "status|error|message|feedback", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    if (statusNamed && inputOwner == null)
                        dedicatedStatusTextCount++;

                    csv.Append(Csv(root.name)).Append(',')
                        .Append(Csv(GetRelativeHierarchyPath(root.transform, text.transform))).Append(',')
                        .Append(Csv(text.gameObject.name)).Append(',')
                        .Append(Csv(GlobalObjectId.GetGlobalObjectIdSlow(text).ToString())).Append(',')
                        .Append(Csv(inputOwner != null ? inputOwner.gameObject.name : "")).Append(',')
                        .Append(Csv(inputOwner != null ? GlobalObjectId.GetGlobalObjectIdSlow(inputOwner).ToString() : ""))
                        .AppendLine();
                }
            }

            File.WriteAllText("AuditReports/UnityEditor/MultiplayerConnectionStatus-TMP-inventory.csv",
                csv.ToString(), new UTF8Encoding(false));
            return dedicatedStatusTextCount;
        }

        private static string GetRelativeHierarchyPath(Transform root, Transform target)
        {
            List<string> segments = new List<string>();
            Transform current = target;
            while (current != null && current != root)
            {
                segments.Add(current.name);
                current = current.parent;
            }
            segments.Reverse();
            return string.Join("/", segments);
        }

        private static void AddMap(StringBuilder map, string oldOwner, string oldOwnerId, string oldField,
            UnityEngine.Object target, string newOwner, string newOwnerId, string newField, string contract)
        {
            map.Append(Csv(oldOwner)).Append(',').Append(Csv(oldField)).Append(',')
                .Append(Csv(GlobalObjectId.GetGlobalObjectIdSlow(target).ToString())).Append(',')
                .Append(Csv(newOwner)).Append(',').Append(Csv(newOwnerId)).Append(',')
                .Append(Csv(newField)).Append(',').Append(Csv(contract)).AppendLine();
        }

        private static string Csv(string value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
    }
}
