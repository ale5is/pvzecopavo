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
    /// Validates same-object page/control adapters and the inactive Battle-root chooser port.
    /// </summary>
    public static class ChooserPanelPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const long CanvasId = 914;
        private const long BattleGameObjectId = 1153;
        private const long SeedGameObjectId = 486;
        private const long SeedControllerId = 5330;
        private const long SeedAdapterId = 196579866;
        private const long ZombieGameObjectId = 102;
        private const long ZombieControllerId = 4972;
        private const long ZombieAdapterId = 196579867;
        private const long ChooserPresentationAdapterId = 196579837;
        private const string SeedControllerGuid = "8466c52d214e82d276afb185ab57640e";
        private const string ZombieControllerGuid = "e4fb64d36261b57f914fb92f9b35391c";
        private const string ViewAdapterGuid = "e6d7106097384486be695bc1afbffb1b";
        private const string ChooserPortGuid = "2d7e9a4c1b6f4380a5c2e8d1f7093b64";

        private static readonly string[] ControllerFields =
        {
            "Pages", "ForGetSizeNc", "ChangeChooserBtn", "CallBtn", "LookGroundBtn"
        };

        private static readonly string[] AdapterFields =
        {
            "pages", "forGetSizeNc", "changeChooserButton", "callButton", "lookGroundButton"
        };

        private static readonly long[][] TargetIds =
        {
            new long[] { 4295, 4605, 4915, 4599, 4656, 4114 },
            new long[] { 4689, 5386, 3993, 4097, 4834 }
        };

        [MenuItem("Tools/PvZ/Validate chooser panel view adapters")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
            Debug.Log("[ChooserPanelPresentationMigration] PASS: plant/zombie chooser page roots, card-size refs and controls are adapter-owned; compatibility APIs and inactive lazy discovery preserved.");
        }

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();
            ValidateBindingFixture();
            ValidateSavedSceneYaml();

            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previousActiveScene == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved in-memory changes; refusing to close it for chooser view save/reopen validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            Scene temporaryAnchor = default(Scene);
            try
            {
                ValidateLoadedScene(scene);
                // The YAML has already been saved by the migration. Saving here would
                // make Unity rewrite unrelated legacy serialized components as well.
                if (SceneManager.sceneCount <= 1)
                    temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before chooser view disk-reopen validation.");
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

            Debug.Log("[ChooserPanelPresentationMigration] PASS: exact plant/zombie chooser targets, lazy pre-Awake compatibility properties, card discovery, controller dependencies and saved GameplayUI close/reopen verified.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (string field in ControllerFields)
            {
                if (typeof(SeedChooser).GetField(field, flags) != null || typeof(ZombieChooser).GetField(field, flags) != null)
                    throw new InvalidOperationException("A chooser controller still serializes a moved page/control field: " + field);
            }

            if (typeof(SeedChooser).GetProperty("Pages", flags)?.PropertyType != typeof(System.Collections.Generic.List<Transform>) ||
                typeof(ZombieChooser).GetProperty("Pages", flags)?.PropertyType != typeof(System.Collections.Generic.List<Transform>) ||
                typeof(SeedChooser).GetProperty("ForGetSizeNc", flags)?.PropertyType != typeof(UIPlantCardNC) ||
                typeof(ZombieChooser).GetProperty("ForGetSizeNc", flags)?.PropertyType != typeof(UIPlantCardNC) ||
                typeof(SeedChooser).GetProperty("ChangeChooserBtn", flags)?.PropertyType != typeof(Transform) ||
                typeof(SeedChooser).GetProperty("CallBtn", flags)?.PropertyType != typeof(Transform) ||
                typeof(SeedChooser).GetProperty("LookGroundBtn", flags)?.PropertyType != typeof(Transform) ||
                typeof(ZombieChooser).GetProperty("ChangeChooserBtn", flags)?.PropertyType != typeof(Transform) ||
                typeof(ZombieChooser).GetProperty("CallBtn", flags)?.PropertyType != typeof(Transform) ||
                typeof(ZombieChooser).GetProperty("LookGroundBtn", flags)?.PropertyType != typeof(Transform) ||
                !typeof(IChooserPanelView).IsAssignableFrom(typeof(ChooserPanelViewAdapter)))
                throw new InvalidOperationException("Chooser controllers must retain their read-only compatibility properties over IChooserPanelView.");

            foreach (string field in AdapterFields)
            {
                FieldInfo adapterField = typeof(ChooserPanelViewAdapter).GetField(field, flags);
                if (adapterField == null || !adapterField.IsDefined(typeof(SerializeField), true))
                    throw new InvalidOperationException("ChooserPanelViewAdapter is missing its serialized target: " + field);
            }

            if (typeof(ChooserPanelViewAdapter).GetMethod("Awake", flags) != null ||
                typeof(ChooserPanelViewAdapter).GetMethod("OnEnable", flags) != null)
                throw new InvalidOperationException("ChooserPanelViewAdapter must remain lifecycle-neutral for hierarchy-inactive controllers.");
            if (typeof(ChooserPresentationAdapter).GetMethod("Awake", flags) != null ||
                typeof(ChooserPresentationAdapter).GetMethod("OnEnable", flags) != null ||
                typeof(ChooserPresentationAdapter).GetMethod("OnDisable", flags) != null)
                throw new InvalidOperationException("ChooserPresentationAdapter must remain lifecycle-neutral because it is owned by the inactive Battle root.");

            string seed = File.ReadAllText("Assets/Scripts/05_UI/SeedChooser.cs");
            string zombie = File.ReadAllText("Assets/Scripts/05_UI/ZombieChooser.cs");
            string view = File.ReadAllText("Assets/Scripts/05_UI/ChooserPanelViewAdapter.cs");
            string chooserPort = File.ReadAllText("Assets/Scripts/05_UI/ChooserPresentationAdapter.cs");
            string cardAnimation = File.ReadAllText("Assets/Scripts/05_UI/UIPlantCardAnimation.cs");
            foreach (string controller in new[] { seed, zombie })
            {
                if (!controller.Contains("private IChooserPanelView View") ||
                    !controller.Contains("if (!viewResolved)") ||
                    !controller.Contains("OfType<IChooserPanelView>().ToArray()") ||
                    !controller.Contains("viewResolved = true;") ||
                    !controller.Contains("view.GetPageCards(") ||
                    !controller.Contains("view.SetPageActive(") ||
                    !controller.Contains("view.SetControlActive("))
                    throw new InvalidOperationException("Chooser controller no longer lazily dispatches its page/control operations through IChooserPanelView.");
            }

            if (!view.Contains("MonoBehaviour, IChooserPanelView") ||
                !chooserPort.Contains("seedChooser.Pages.Count") ||
                !chooserPort.Contains("zombieChooser.Pages.Count") ||
                !chooserPort.Contains("seedChooser.ChangeChooserBtn") ||
                !chooserPort.Contains("zombieChooser.ChangeChooserBtn") ||
                !cardAnimation.Contains("SeedChooser.Instance.ForGetSizeNc"))
                throw new InvalidOperationException("ChooserPresentationAdapter or UIPlantCardAnimation compatibility accessors changed.");
        }

        private static void ValidateBindingFixture()
        {
            SeedChooser previousSeed = SeedChooser.Instance;
            ZombieChooser previousZombie = ZombieChooser.Instance;
            GameObject seedRoot = null;
            GameObject zombieRoot = null;
            GameObject chooserPortRoot = null;
            try
            {
                seedRoot = CreateChooserRoot("SeedChooserFixture", 2, out UIPlantCardNC seedCard, out Transform[] seedPages, out Transform[] seedControls);
                zombieRoot = CreateChooserRoot("ZombieChooserFixture", 1, out UIPlantCardNC zombieCard, out Transform[] zombiePages, out Transform[] zombieControls);

                ChooserPanelViewAdapter seedView = seedRoot.AddComponent<ChooserPanelViewAdapter>();
                ConfigureView(seedView, seedPages, seedCard, seedControls);
                ChooserPanelViewAdapter zombieView = zombieRoot.AddComponent<ChooserPanelViewAdapter>();
                ConfigureView(zombieView, zombiePages, zombieCard, zombieControls);

                SeedChooser seed = seedRoot.AddComponent<SeedChooser>();
                ZombieChooser zombie = zombieRoot.AddComponent<ZombieChooser>();

                if (seed.Pages == null || seed.Pages.Count != 2 || seed.ForGetSizeNc != seedCard ||
                    seed.ChangeChooserBtn != seedControls[0] || seed.CallBtn != seedControls[1] || seed.LookGroundBtn != seedControls[2] ||
                    zombie.Pages == null || zombie.Pages.Count != 1 || zombie.ForGetSizeNc != zombieCard ||
                    zombie.ChangeChooserBtn != zombieControls[0] || zombie.CallBtn != zombieControls[1] || zombie.LookGroundBtn != zombieControls[2])
                    throw new InvalidOperationException("Chooser compatibility properties did not lazily resolve the same-object adapters before Awake.");

                seed.CurrPage = 1;
                if (seedPages[0].gameObject.activeSelf || !seedPages[1].gameObject.activeSelf)
                    throw new InvalidOperationException("SeedChooser CurrPage did not dispatch page activation through its view adapter.");

                InvokeLifecycle(seed, "Awake");
                if (!ReferenceEquals(SeedChooser.Instance, seed) || seed.GetCardInfos(0).Length != 1 || seed.GetCardInfos(0)[0] != seedCard)
                    throw new InvalidOperationException("SeedChooser Awake/card discovery did not use the adapter-owned page list.");
                seed.CurrPage = 0;
                if (!seedPages[0].gameObject.activeSelf || seedPages[1].gameObject.activeSelf)
                    throw new InvalidOperationException("SeedChooser page reset behavior changed after adapter discovery.");

                zombie.CurrPage = 0;
                if (!zombiePages[0].gameObject.activeSelf)
                    throw new InvalidOperationException("ZombieChooser CurrPage did not dispatch page activation through its view adapter.");
                InvokeLifecycle(zombie, "Awake");
                InvokeLifecycle(zombie, "Start");
                if (!ReferenceEquals(ZombieChooser.Instance, zombie) || zombie.GetCardInfos(0).Length != 1 || zombie.GetCardInfos(0)[0] != zombieCard)
                    throw new InvalidOperationException("ZombieChooser lifecycle/card discovery did not use the adapter-owned page list.");

                seedView.SetControlActive(ChooserPanelControl.Call, false);
                zombieView.SetControlActive(ChooserPanelControl.LookGround, false);
                if (seedControls[1].gameObject.activeSelf || zombieControls[2].gameObject.activeSelf)
                    throw new InvalidOperationException("ChooserPanelViewAdapter did not update the original control targets.");

                chooserPortRoot = new GameObject("ChooserPresentationCompatibilityFixture");
                chooserPortRoot.SetActive(false);
                ChooserPresentationAdapter chooserPort = chooserPortRoot.AddComponent<ChooserPresentationAdapter>();
                SerializedObject chooserSerialized = new SerializedObject(chooserPort);
                SetReference(chooserSerialized, "seedChooser", seed);
                SetReference(chooserSerialized, "zombieChooser", zombie);
                chooserSerialized.ApplyModifiedPropertiesWithoutUndo();
                if (chooserPort.GetPlantPageCount() != 2 || chooserPort.GetZombiePageCount() != 1)
                    throw new InvalidOperationException("ChooserPresentationAdapter page-count compatibility changed.");
            }
            finally
            {
                if (chooserPortRoot != null)
                    UnityEngine.Object.DestroyImmediate(chooserPortRoot);
                if (seedRoot != null)
                    UnityEngine.Object.DestroyImmediate(seedRoot);
                if (zombieRoot != null)
                    UnityEngine.Object.DestroyImmediate(zombieRoot);
                SeedChooser.Instance = previousSeed;
                ZombieChooser.Instance = previousZombie;
            }
        }

        private static GameObject CreateChooserRoot(string name, int pageCount, out UIPlantCardNC sizeCard, out Transform[] pages, out Transform[] controls)
        {
            GameObject root = new GameObject(name, typeof(RectTransform));
            root.SetActive(false);
            pages = new Transform[pageCount];
            sizeCard = null;
            for (int i = 0; i < pageCount; i++)
            {
                GameObject page = new GameObject("Page" + i, typeof(RectTransform));
                page.transform.SetParent(root.transform, false);
                GameObject card = new GameObject("Card" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(UIPlantCardNCViewAdapter), typeof(UIPlantCardNC));
                card.transform.SetParent(page.transform, false);
                UIPlantCardNC cardView = card.GetComponent<UIPlantCardNC>();
                cardView.CardPlantType = PlantType.SunFlower;
                pages[i] = page.transform;
                if (i == 0)
                    sizeCard = cardView;
            }

            controls = new Transform[3];
            for (int i = 0; i < controls.Length; i++)
            {
                GameObject control = new GameObject("Control" + i, typeof(RectTransform));
                control.transform.SetParent(root.transform, false);
                controls[i] = control.transform;
            }

            return root;
        }

        private static void ConfigureView(ChooserPanelViewAdapter adapter, Transform[] pages, UIPlantCardNC sizeCard, Transform[] controls)
        {
            SerializedObject serialized = new SerializedObject(adapter);
            SerializedProperty pageList = serialized.FindProperty("pages");
            if (pageList == null)
                throw new InvalidOperationException("ChooserPanelViewAdapter pages list is missing.");
            pageList.arraySize = pages.Length;
            for (int i = 0; i < pages.Length; i++)
                pageList.GetArrayElementAtIndex(i).objectReferenceValue = pages[i];
            SetReference(serialized, "forGetSizeNc", sizeCard);
            SetReference(serialized, "changeChooserButton", controls[0]);
            SetReference(serialized, "callButton", controls[1]);
            SetReference(serialized, "lookGroundButton", controls[2]);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void InvokeLifecycle(MonoBehaviour target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (method == null)
                throw new InvalidOperationException(target.GetType().Name + " is missing lifecycle method " + methodName + ".");
            method.Invoke(target, null);
        }

        private static void SetReference(SerializedObject serialized, string propertyName, UnityEngine.Object value)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
                throw new InvalidOperationException("Chooser serialized property is missing: " + propertyName);
            property.objectReferenceValue = value;
        }

        private static void ValidateSavedSceneYaml()
        {
            string yaml = File.ReadAllText(ScenePath).Replace("\r\n", "\n").Replace('\r', '\n');
            string canvasGo = FindYamlBlock(yaml, 1, CanvasId);
            string battleGo = FindYamlBlock(yaml, 1, BattleGameObjectId);
            string seedGo = FindYamlBlock(yaml, 1, SeedGameObjectId);
            string zombieGo = FindYamlBlock(yaml, 1, ZombieGameObjectId);
            string seedController = FindYamlBlock(yaml, 114, SeedControllerId);
            string zombieController = FindYamlBlock(yaml, 114, ZombieControllerId);
            string seedAdapter = FindYamlBlock(yaml, 114, SeedAdapterId);
            string zombieAdapter = FindYamlBlock(yaml, 114, ZombieAdapterId);
            string chooserPort = FindYamlBlock(yaml, 114, ChooserPresentationAdapterId);

            if (!seedGo.Contains("m_Name: SeedChooser") || !seedGo.Contains("m_IsActive: 1") ||
                !seedGo.Contains("- component: {fileID: " + SeedAdapterId + "}") ||
                !zombieGo.Contains("m_Name: ZombieChooser") || !zombieGo.Contains("m_IsActive: 1") ||
                !zombieGo.Contains("- component: {fileID: " + ZombieAdapterId + "}"))
                throw new InvalidOperationException("GameplayUI chooser GameObject identity or same-object adapter component list changed.");

            if (!seedController.Contains("guid: " + SeedControllerGuid) ||
                !seedController.Contains("m_GameObject: {fileID: " + SeedGameObjectId + "}") ||
                !seedController.Contains("battlePlayerList: {fileID: 5914}") ||
                !seedController.Contains("startButton: {fileID: 5939}") ||
                !zombieController.Contains("guid: " + ZombieControllerGuid) ||
                !zombieController.Contains("m_GameObject: {fileID: " + ZombieGameObjectId + "}") ||
                !zombieController.Contains("startButton: {fileID: 6243}"))
                throw new InvalidOperationException("Chooser controller service references or original component identity changed.");

            foreach (string field in ControllerFields)
            {
                if (Regex.IsMatch(seedController, @"(?m)^  " + Regex.Escape(field) + @":") ||
                    Regex.IsMatch(zombieController, @"(?m)^  " + Regex.Escape(field) + @":"))
                    throw new InvalidOperationException("Chooser controller still serializes moved view field " + field + ".");
            }

            if (!seedAdapter.Contains("guid: " + ViewAdapterGuid) ||
                !seedAdapter.Contains("m_GameObject: {fileID: " + SeedGameObjectId + "}") ||
                !zombieAdapter.Contains("guid: " + ViewAdapterGuid) ||
                !zombieAdapter.Contains("m_GameObject: {fileID: " + ZombieGameObjectId + "}") ||
                !chooserPort.Contains("guid: " + ChooserPortGuid) ||
                !chooserPort.Contains("m_GameObject: {fileID: " + BattleGameObjectId + "}") ||
                canvasGo.Contains("- component: {fileID: " + ChooserPresentationAdapterId + "}") ||
                !battleGo.Contains("- component: {fileID: " + ChooserPresentationAdapterId + "}") ||
                !battleGo.Contains("m_IsActive: 0") ||
                !chooserPort.Contains("seedChooser: {fileID: " + SeedControllerId + "}") ||
                !chooserPort.Contains("zombieChooser: {fileID: " + ZombieControllerId + "}"))
                throw new InvalidOperationException("Chooser view adapter script identity or existing chooser presentation controller binding changed.");

            ValidateAdapterYaml(seedAdapter, 0);
            ValidateAdapterYaml(zombieAdapter, 1);
        }

        private static void ValidateAdapterYaml(string block, int adapterIndex)
        {
            string[] fields = { "pages", "forGetSizeNc", "changeChooserButton", "callButton", "lookGroundButton" };
            if (adapterIndex == 0)
            {
                if (!block.Contains("  pages:\n  - {fileID: 4295}\n  - {fileID: 4605}"))
                    throw new InvalidOperationException("SeedChooser adapter lost its two original page roots.");
            }
            else if (!block.Contains("  pages:\n  - {fileID: 4689}"))
            {
                throw new InvalidOperationException("ZombieChooser adapter lost its original page root.");
            }

            for (int i = 1; i < fields.Length; i++)
            {
                if (!Regex.IsMatch(block, @"(?m)^  " + Regex.Escape(fields[i]) + @": \{fileID: " + TargetIds[adapterIndex][i + (adapterIndex == 0 ? 1 : 0)] + @"\}$"))
                    throw new InvalidOperationException("Chooser adapter lost exact serialized target " + fields[i] + ".");
            }
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for chooser view validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "Canvas");
            if (canvas == null || LocalFileId(canvas) != CanvasId)
                throw new InvalidOperationException("GameplayUI Canvas root identity changed.");

            SeedChooser[] seeds = canvas.GetComponentsInChildren<SeedChooser>(true);
            ZombieChooser[] zombies = canvas.GetComponentsInChildren<ZombieChooser>(true);
            if (seeds.Length != 1 || zombies.Length != 1 ||
                LocalFileId(seeds[0]) != SeedControllerId || LocalFileId(seeds[0].gameObject) != SeedGameObjectId ||
                LocalFileId(zombies[0]) != ZombieControllerId || LocalFileId(zombies[0].gameObject) != ZombieGameObjectId ||
                !seeds[0].gameObject.activeSelf || seeds[0].gameObject.activeInHierarchy ||
                !zombies[0].gameObject.activeSelf || zombies[0].gameObject.activeInHierarchy)
                throw new InvalidOperationException("Reopened GameplayUI must retain both original hierarchy-inactive chooser controllers.");

            ChooserPanelViewAdapter seedAdapter = seeds[0].GetComponent<ChooserPanelViewAdapter>();
            ChooserPanelViewAdapter zombieAdapter = zombies[0].GetComponent<ChooserPanelViewAdapter>();
            if (seedAdapter == null || zombieAdapter == null ||
                LocalFileId(seedAdapter) != SeedAdapterId || LocalFileId(zombieAdapter) != ZombieAdapterId)
                throw new InvalidOperationException("ChooserPanelViewAdapter must be attached to each original controller GameObject.");

            ValidateLoadedAdapter(seedAdapter, 0);
            ValidateLoadedAdapter(zombieAdapter, 1);

            SerializedObject seedSerialized = new SerializedObject(seeds[0]);
            SerializedObject zombieSerialized = new SerializedObject(zombies[0]);
            foreach (string field in ControllerFields)
            {
                if (seedSerialized.FindProperty(field) != null || zombieSerialized.FindProperty(field) != null)
                    throw new InvalidOperationException("Reopened chooser controller still serializes view field " + field + ".");
            }
            if (LocalFileId(seedSerialized.FindProperty("startButton").objectReferenceValue) != 5939 ||
                LocalFileId(seedSerialized.FindProperty("battlePlayerList").objectReferenceValue) != 5914 ||
                LocalFileId(zombieSerialized.FindProperty("startButton").objectReferenceValue) != 6243)
                throw new InvalidOperationException("Chooser controller service dependencies were not retained.");

            Transform battleTransform = canvas.transform.Find("Battle");
            GameObject battleRoot = battleTransform != null ? battleTransform.gameObject : null;
            ChooserPresentationAdapter chooserPort = battleRoot != null ? battleRoot.GetComponent<ChooserPresentationAdapter>() : null;
            if (battleRoot == null || LocalFileId(battleRoot) != BattleGameObjectId || battleRoot.activeSelf ||
                chooserPort == null || LocalFileId(chooserPort) != ChooserPresentationAdapterId ||
                chooserPort.gameObject != battleRoot || !chooserPort.enabled || chooserPort.isActiveAndEnabled)
                throw new InvalidOperationException("Existing ChooserPresentationAdapter component identity changed.");
            SerializedObject chooserPortSerialized = new SerializedObject(chooserPort);
            if (!ReferenceEquals(chooserPortSerialized.FindProperty("seedChooser").objectReferenceValue, seeds[0]) ||
                !ReferenceEquals(chooserPortSerialized.FindProperty("zombieChooser").objectReferenceValue, zombies[0]))
                throw new InvalidOperationException("Existing ChooserPresentationAdapter no longer targets the original chooser controllers.");

            if (CapturePersistentEvents(canvas, seeds[0]) != 0 || CapturePersistentEvents(canvas, zombies[0]) != 0 ||
                CapturePersistentEvents(canvas, seedAdapter) != 0 || CapturePersistentEvents(canvas, zombieAdapter) != 0)
                throw new InvalidOperationException("Chooser view extraction unexpectedly changed persistent Button/Slider event ownership.");
        }

        private static void ValidateLoadedAdapter(ChooserPanelViewAdapter adapter, int adapterIndex)
        {
            SerializedObject serialized = new SerializedObject(adapter);
            SerializedProperty pages = serialized.FindProperty("pages");
            int expectedPages = adapterIndex == 0 ? 2 : 1;
            if (pages == null || pages.arraySize != expectedPages)
                throw new InvalidOperationException("Chooser adapter page count changed.");

            for (int i = 0; i < expectedPages; i++)
            {
                SerializedProperty page = pages.GetArrayElementAtIndex(i);
                long targetId = adapterIndex == 0 ? TargetIds[0][i] : TargetIds[1][0];
                if (page.objectReferenceValue == null || LocalFileId(page.objectReferenceValue) != targetId)
                    throw new InvalidOperationException("Chooser adapter page root target changed.");
            }

            string[] fields = { "forGetSizeNc", "changeChooserButton", "callButton", "lookGroundButton" };
            for (int i = 0; i < fields.Length; i++)
            {
                SerializedProperty property = serialized.FindProperty(fields[i]);
                long targetId = TargetIds[adapterIndex][i + (adapterIndex == 0 ? 2 : 1)];
                if (property == null || property.objectReferenceValue == null || LocalFileId(property.objectReferenceValue) != targetId)
                    throw new InvalidOperationException("Chooser adapter target changed: " + fields[i] + ".");
            }
        }

        private static int CapturePersistentEvents(GameObject canvas, UnityEngine.Object target)
        {
            int count = 0;
            foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
                count += CountTarget(button.onClick, target);
            foreach (Slider slider in canvas.GetComponentsInChildren<Slider>(true))
                count += CountTarget(slider.onValueChanged, target);
            return count;
        }

        private static int CountTarget(UnityEventBase unityEvent, UnityEngine.Object target)
        {
            int count = 0;
            for (int i = 0; i < unityEvent.GetPersistentEventCount(); i++)
            {
                if (ReferenceEquals(unityEvent.GetPersistentTarget(i), target))
                    count++;
            }
            return count;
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
            Match match = Regex.Match(yaml, @"(?ms)^--- !u!" + classId + @" &" + fileId + @"\n.*?(?=^--- !u!|\z)");
            if (!match.Success)
                throw new InvalidOperationException("Could not find GameplayUI YAML block " + classId + "/" + fileId + ".");
            return match.Value;
        }
    }
}
