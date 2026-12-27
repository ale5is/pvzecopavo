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
    /// <summary>
    /// Moves the battle-entry adapter under the inactive Battle root while UIManager caches it before activation.
    /// </summary>
    public static class BattleEntryPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const long CanvasId = 914;
        private const long BattleGameObjectId = 1153;
        private const long AdapterComponentId = 1776070185;
        private const long UIManagerComponentId = 5764;
        private const long LastStandButtonId = 1022;

        [MenuItem("Tools/PvZ/Migrate battle-entry presentation ownership")]
        public static void RunBatch()
        {
            MigrateScene();
            ValidateCurrentProject();
            Debug.Log("[BattleEntryPresentationMigration] PASS: UIManager caches the inactive Battle-root adapter and exposes visibility commands without leaking GameObjects; all original scene bindings are preserved.");
        }

        private static void MigrateScene()
        {
            Scene loaded = SceneManager.GetSceneByPath(ScenePath);
            if (loaded.IsValid() && loaded.isLoaded)
                throw new InvalidOperationException("Close GameplayUI before moving the battle-entry adapter bindings in its saved YAML.");

            string original = File.ReadAllText(ScenePath);
            string newline = original.Contains("\r\n") ? "\r\n" : original.Contains('\r') ? "\r" : "\n";
            string yaml = original.Replace("\r\n", "\n").Replace('\r', '\n');
            string canvasBlock = FindYamlBlock(yaml, 1, CanvasId);
            string battleBlock = FindYamlBlock(yaml, 1, BattleGameObjectId);
            string managerBlock = FindYamlBlock(yaml, 114, UIManagerComponentId);
            string adapterBlock = FindYamlBlock(yaml, 114, AdapterComponentId);
            string componentLine = "  - component: {fileID: " + AdapterComponentId + "}";
            string canvasOwner = "  m_GameObject: {fileID: " + CanvasId + "}";
            string battleOwner = "  m_GameObject: {fileID: " + BattleGameObjectId + "}";
            string chooserLine = "  - component: {fileID: 196579837}";

            bool onCanvas = canvasBlock.Contains(componentLine) && adapterBlock.Contains(canvasOwner) && !battleBlock.Contains(componentLine);
            bool onBattle = battleBlock.Contains(componentLine) && adapterBlock.Contains(battleOwner) && !canvasBlock.Contains(componentLine);
            if ((!onCanvas && !onBattle) || !battleBlock.Contains(chooserLine) || !battleBlock.Contains("  m_IsActive: 0") ||
                !adapterBlock.Contains("shovel: {fileID: 4912}") ||
                !adapterBlock.Contains("glove: {fileID: 5019}") ||
                !adapterBlock.Contains("createPanel: {fileID: 5274}"))
                throw new InvalidOperationException("Battle-entry adapter must have one exact Canvas/Battle owner, inactive Battle root and its original Shovel/Glove/CreatePanel targets.");

            string updated = yaml;
            if (onCanvas)
            {
                string updatedCanvas = canvasBlock.Replace(componentLine + "\n", string.Empty);
                string updatedBattle = battleBlock.Replace(chooserLine + "\n", chooserLine + "\n" + componentLine + "\n");
                string updatedAdapter = adapterBlock.Replace(canvasOwner, battleOwner);
                if (updatedCanvas == canvasBlock || updatedBattle == battleBlock || updatedAdapter == adapterBlock)
                    throw new InvalidOperationException("Could not construct the exact Canvas-to-Battle battle-entry adapter move.");
                updated = ReplaceExactBlock(updated, canvasBlock, updatedCanvas);
                updated = ReplaceExactBlock(updated, battleBlock, updatedBattle);
                updated = ReplaceExactBlock(updated, adapterBlock, updatedAdapter);
            }

            managerBlock = FindYamlBlock(updated, 114, UIManagerComponentId);
            adapterBlock = FindYamlBlock(updated, 114, AdapterComponentId);
            bool managerHasBattleUIField = Regex.IsMatch(managerBlock, @"(?m)^  BattleUI:");
            bool managerHasLastStandField = Regex.IsMatch(managerBlock, @"(?m)^  LastStandBtn:");
            bool managerHasExactBattleUI = Regex.IsMatch(managerBlock, @"(?m)^  BattleUI: \{fileID: 1153\}$");
            bool managerHasExactLastStand = Regex.IsMatch(managerBlock, @"(?m)^  LastStandBtn: \{fileID: " + LastStandButtonId + @"\}$");
            bool adapterHasLastStandField = Regex.IsMatch(adapterBlock, @"(?m)^  lastStandButton:");
            bool adapterHasExactLastStand = Regex.IsMatch(adapterBlock, @"(?m)^  lastStandButton: \{fileID: " + LastStandButtonId + @"\}$");

            if (managerHasBattleUIField && managerHasLastStandField && managerHasExactBattleUI && managerHasExactLastStand && !adapterHasLastStandField)
            {
                string updatedManager = Regex.Replace(managerBlock, @"(?m)^  BattleUI: \{fileID: 1153\}\r?\n?", string.Empty);
                updatedManager = Regex.Replace(updatedManager, @"(?m)^  LastStandBtn: \{fileID: " + LastStandButtonId + @"\}\r?\n?", string.Empty);
                string updatedAdapter = adapterBlock.Replace(
                    "  createPanel: {fileID: 5274}\n",
                    "  createPanel: {fileID: 5274}\n  lastStandButton: {fileID: " + LastStandButtonId + "}\n");
                if (updatedManager == managerBlock || updatedAdapter == adapterBlock)
                    throw new InvalidOperationException("Could not move the exact UIManager BattleUI/LastStandBtn bindings to BattleEntryPresentationAdapter.");
                updated = ReplaceExactBlock(updated, managerBlock, updatedManager);
                updated = ReplaceExactBlock(updated, adapterBlock, updatedAdapter);
            }
            else if (managerHasBattleUIField || managerHasLastStandField || !adapterHasLastStandField || !adapterHasExactLastStand)
            {
                throw new InvalidOperationException("UIManager BattleUI/LastStandBtn and BattleEntryPresentationAdapter.lastStandButton are in a partial or mismatched serialized state.");
            }

            if (updated == yaml)
                return;

            string output = newline == "\n" ? updated : updated.Replace("\n", newline);
            string temporaryPath = ScenePath + ".battle-entry-move.tmp";
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
            File.WriteAllText(temporaryPath, output, new System.Text.UTF8Encoding(false));
            if (File.ReadAllText(temporaryPath) != output)
                throw new IOException("Could not verify the temporary GameplayUI battle-entry migration.");
            File.Replace(temporaryPath, ScenePath, null);
        }

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();
            ValidateInactiveProviderFixture();

            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            Scene previousActiveScene = SceneManager.GetActiveScene();
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            ValidateLoadedScene(scene);
            if (scene.isDirty)
                throw new InvalidOperationException("Battle-entry presentation validation must not dirty GameplayUI.");

            Scene temporaryAnchor = default(Scene);
            if (SceneManager.sceneCount <= 1)
                temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            if (!EditorSceneManager.CloseScene(scene, true))
                throw new IOException("Could not close GameplayUI before the battle-entry disk-reopen validation.");
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            ValidateLoadedScene(scene);

            string yaml = File.ReadAllText(ScenePath).Replace("\r\n", "\n").Replace('\r', '\n');
            string managerBlock = FindYamlBlock(yaml, 114, 5764);
            BattleEntryPresentationAdapter adapter = FindSingle<BattleEntryPresentationAdapter>(scene);
            long adapterFileId = LocalFileId(adapter);
            string adapterBlock = FindYamlBlock(yaml, 114, adapterFileId);
            string canvasObjectBlock = FindYamlBlock(yaml, 1, CanvasId);
            string battleObjectBlock = FindYamlBlock(yaml, 1, BattleGameObjectId);
            string componentLine = "- component: {fileID: " + AdapterComponentId + "}";
            bool managerHasRemovedBattleFields = Regex.IsMatch(managerBlock, @"(?m)^  (shovel|glove|createPanel|BattleUI|LastStandBtn):");
            bool adapterHasLastStandButton = Regex.IsMatch(adapterBlock, @"(?m)^  lastStandButton: \{fileID: " + LastStandButtonId + @"\}$");
            if (managerHasRemovedBattleFields ||
                !Regex.IsMatch(adapterBlock, @"(?m)^  shovel: \{fileID: 4912\}$") ||
                !Regex.IsMatch(adapterBlock, @"(?m)^  glove: \{fileID: 5019\}$") ||
                !Regex.IsMatch(adapterBlock, @"(?m)^  createPanel: \{fileID: 5274\}$") ||
                !adapterHasLastStandButton ||
                canvasObjectBlock.Contains(componentLine) ||
                !battleObjectBlock.Contains(componentLine) ||
                !battleObjectBlock.Contains("m_IsActive: 0") ||
                !adapterBlock.Contains("m_GameObject: {fileID: " + BattleGameObjectId + "}") ||
                adapterFileId != AdapterComponentId ||
                Regex.Matches(yaml, @"(?m)^  (shovel|glove|createPanel):").Count != 3 ||
                Regex.Matches(yaml, @"(?m)^  lastStandButton:").Count != 1)
                throw new InvalidOperationException("Saved/reopened GameplayUI battle-entry mismatch: adapter fileID=" + adapterFileId + ", expected=" + AdapterComponentId +
                    ", canvasHasAdapter=" + canvasObjectBlock.Contains(componentLine) + ", battleHasAdapter=" + battleObjectBlock.Contains(componentLine) +
                    ", battleInactive=" + battleObjectBlock.Contains("m_IsActive: 0") + ", ownerIsBattle=" + adapterBlock.Contains("m_GameObject: {fileID: " + BattleGameObjectId + "}") +
                    ", managerHasRemovedBattleFields=" + managerHasRemovedBattleFields + ", adapterHasLastStandButton=" + adapterHasLastStandButton +
                    ", legacyTargetFieldCount=" + Regex.Matches(yaml, @"(?m)^  (shovel|glove|createPanel):").Count +
                    ", lastStandButtonFieldCount=" + Regex.Matches(yaml, @"(?m)^  lastStandButton:").Count);

            if (!wasLoaded && !EditorSceneManager.CloseScene(scene, true))
                throw new IOException("Could not restore GameplayUI's original unloaded state after battle-entry validation.");
            if (temporaryAnchor.IsValid() && temporaryAnchor.isLoaded && !EditorSceneManager.CloseScene(temporaryAnchor, true))
                throw new IOException("Could not close the temporary scene used to reopen GameplayUI.");
            if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                EditorSceneManager.SetActiveScene(previousActiveScene);
            else if (wasLoaded && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.SetActiveScene(scene);

            Debug.Log("[BattleEntryPresentationMigration] PASS: inactive Battle provider exposes command-only visibility, retains exact Shovel/Glove/CreatePanel/LastStand bindings and disk scene identities.");
        }

        private static void ValidateInactiveProviderFixture()
        {
            GameObject root = new GameObject("BattleEntryProviderBindingFixture");
            root.SetActive(false);
            GameObject battleRoot = new GameObject("Battle");
            battleRoot.transform.SetParent(root.transform, false);
            battleRoot.SetActive(false);
            GameObject lastStandButton = new GameObject("LastStandBtn");
            lastStandButton.transform.SetParent(battleRoot.transform, false);

            FieldInfo instanceField = typeof(UIManager).GetField("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            FieldInfo lastStandField = typeof(BattleEntryPresentationAdapter).GetField("lastStandButton", BindingFlags.Instance | BindingFlags.NonPublic);
            if (instanceField == null || lastStandField == null)
                throw new InvalidOperationException("Could not snapshot UIManager.Instance or assign the LastStand button in the inactive-provider fixture.");
            UIManager previousInstance = instanceField.GetValue(null) as UIManager;
            bool previousLogEnabled = Debug.unityLogger.logEnabled;
            Debug.unityLogger.logEnabled = false;
            try
            {
                BattleEntryPresentationAdapter adapter = battleRoot.AddComponent<BattleEntryPresentationAdapter>();
                lastStandField.SetValue(adapter, lastStandButton);
                UIManager manager = root.AddComponent<UIManager>();
                MethodInfo awakeMethod = typeof(UIManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
                if (awakeMethod == null)
                    throw new InvalidOperationException("Could not invoke UIManager.Awake in the inactive-provider Editor fixture.");
                awakeMethod.Invoke(manager, null);
                FieldInfo ownerField = typeof(UIManager).GetField("battleEntryPresentationOwner", BindingFlags.Instance | BindingFlags.NonPublic);
                if (ownerField == null || !ReferenceEquals(ownerField.GetValue(manager), adapter) ||
                    !manager.HasLastStandButton ||
                    battleRoot.activeSelf || adapter.enabled == false || adapter.isActiveAndEnabled ||
                    !lastStandButton.activeSelf || lastStandButton.activeInHierarchy)
                    throw new InvalidOperationException("UIManager Awake must cache the inactive Battle provider and expose its LastStand capability before activation.");

                manager.SetLastStandButtonActive(false);
                if (lastStandButton.activeSelf)
                    throw new InvalidOperationException("UIManager did not route LastStand visibility through the inactive adapter.");
                manager.SetLastStandButtonActive(true);
                manager.SetBattleRootActive(true);
                manager.SetBattleRootScale(new Vector3(0.5f, 0.5f, 0.5f));
                if (!lastStandButton.activeSelf || !battleRoot.activeSelf)
                    throw new InvalidOperationException("UIManager visibility commands did not activate the original LastStand/Battle objects.");
                if (battleRoot.transform.localScale != new Vector3(0.5f, 0.5f, 0.5f))
                    throw new InvalidOperationException("UIManager did not route Battle root scale through the inactive adapter.");
                manager.SetBattleRootScale(Vector3.one);
                manager.SetBattleRootActive(false);
                if (battleRoot.activeSelf)
                    throw new InvalidOperationException("UIManager did not deactivate the Battle root through the adapter.");

                adapter.OpenBattleUI();
                if (battleRoot.activeSelf || !ReferenceEquals(ownerField.GetValue(manager), adapter) ||
                    !manager.HasLastStandButton)
                    throw new InvalidOperationException("An inactive cached battle-entry adapter must remain callable without exposing its GameObjects.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                instanceField.SetValue(null, previousInstance);
                Debug.unityLogger.logEnabled = previousLogEnabled;
            }
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            if (!typeof(IBattleEntryPresentation).IsAssignableFrom(typeof(BattleEntryPresentationAdapter)) ||
                typeof(BattleEntryPresentationAdapter).GetMethod("Awake", flags) != null ||
                typeof(BattleEntryPresentationAdapter).GetMethod("OnEnable", flags) != null ||
                typeof(BattleEntryPresentationAdapter).GetMethod("OnDisable", flags) != null ||
                typeof(UIManager).GetMethod("ResolveBattleEntryPresentation", flags) == null ||
                typeof(UIManager).GetField("shovel", flags) != null ||
                typeof(UIManager).GetField("glove", flags) != null ||
                typeof(UIManager).GetField("createPanel", flags) != null ||
                typeof(UIManager).GetField("BattleUI", flags) != null ||
                typeof(UIManager).GetField("LastStandBtn", flags) != null ||
                typeof(UIManager).GetProperty("BattleUI", flags) != null ||
                typeof(UIManager).GetProperty("LastStandBtn", flags) != null ||
                typeof(UIManager).GetProperty("HasLastStandButton", flags) == null ||
                typeof(UIManager).GetMethod("SetBattleRootActive", flags) == null ||
                typeof(UIManager).GetMethod("SetBattleRootScale", flags) == null ||
                typeof(UIManager).GetMethod("SetLastStandButtonActive", flags) == null ||
                typeof(IBattleEntryPresentation).GetProperty("BattleRoot", flags) != null ||
                typeof(IBattleEntryPresentation).GetProperty("LastStandButton", flags) != null ||
                typeof(IBattleEntryPresentation).GetProperty("HasLastStandButton", flags) == null ||
                typeof(IBattleEntryPresentation).GetMethod("SetBattleRootActive", flags) == null ||
                typeof(IBattleEntryPresentation).GetMethod("SetBattleRootScale", flags) == null ||
                typeof(IBattleEntryPresentation).GetMethod("SetLastStandButtonActive", flags) == null ||
                typeof(BattleEntryPresentationAdapter).GetProperty("BattleRoot", flags) != null ||
                typeof(BattleEntryPresentationAdapter).GetProperty("LastStandButton", flags) != null ||
                typeof(BattleEntryPresentationAdapter).GetField("lastStandButton", flags) == null)
                throw new InvalidOperationException("Battle-entry command contract/adapter assignment or UIManager GameObject-leak removal is incomplete.");

            string managerSource = File.ReadAllText("Assets/Scripts/00_Core/UIManager.cs") + File.ReadAllText("Assets/Scripts/00_Core/UIManager.PresentationResolution.cs");
            string adapterSource = File.ReadAllText("Assets/Scripts/05_UI/BattleEntryPresentationAdapter.cs");
            string interfaceSource = File.ReadAllText("Assets/Scripts/00_Core/IBattleEntryPresentation.cs");
            string lvManagerSource = File.ReadAllText("Assets/Scripts/01_Gameplay/World/LVManager.cs") +
                File.ReadAllText("Assets/Scripts/01_Gameplay/World/LVManager.Waves.cs") +
                File.ReadAllText("Assets/Scripts/01_Gameplay/World/LVManager.Startup.cs") +
                File.ReadAllText("Assets/Scripts/01_Gameplay/World/LVManager.GameOver.cs") +
                File.ReadAllText("Assets/Scripts/01_Gameplay/World/LVManager.Lifecycle.cs");
            string[] gameplayScripts = Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories);
            foreach (string scriptPath in gameplayScripts)
            {
                if (scriptPath.EndsWith("UIManager.cs", StringComparison.OrdinalIgnoreCase))
                    continue;
                string source = File.ReadAllText(scriptPath);
                if (source.Contains("UIManager.Instance.BattleUI") || source.Contains("UIManager.Instance.LastStandBtn"))
                    throw new InvalidOperationException("A script still consumes the raw UIManager Battle/LastStand GameObject: " + scriptPath);
            }
            if (!interfaceSource.Contains("void OpenBattleUI()") ||
                !interfaceSource.Contains("HasLastStandButton { get; }") ||
                !interfaceSource.Contains("void SetBattleRootActive(bool active)") ||
                !interfaceSource.Contains("void SetBattleRootScale(UnityEngine.Vector3 scale)") ||
                !interfaceSource.Contains("void SetLastStandButtonActive(bool active)") ||
                !managerSource.Contains("ResolveBattleEntryPresentation();") ||
                !managerSource.Contains("GetComponentsInChildren<MonoBehaviour>(true)") ||
                !managerSource.Contains("OfType<IBattleEntryPresentation>()") ||
                !managerSource.Contains("battleEntryPresentationOwner?.OpenBattleUI()") ||
                !managerSource.Contains("public bool HasLastStandButton => battleEntryPresentationOwner != null && battleEntryPresentationOwner.HasLastStandButton;") ||
                !managerSource.Contains("battleEntryPresentationOwner?.SetBattleRootActive(active)") ||
                !managerSource.Contains("battleEntryPresentationOwner?.SetBattleRootScale(scale)") ||
                !managerSource.Contains("battleEntryPresentationOwner?.SetLastStandButtonActive(active)") ||
                !adapterSource.Contains("[SerializeField] private GameObject lastStandButton;") ||
                !adapterSource.Contains("public bool HasLastStandButton => lastStandButton != null;") ||
                !adapterSource.Contains("gameObject.SetActive(active)") ||
                !adapterSource.Contains("transform.localScale = scale") ||
                !adapterSource.Contains("lastStandButton.SetActive(active)"))
                throw new InvalidOperationException("UIManager must discover one inactive-inclusive battle-entry provider and expose command-only visibility wrappers.");

            int shovelCall = adapterSource.IndexOf("shovel.LvStart()", StringComparison.Ordinal);
            int gloveCall = adapterSource.IndexOf("glove.LvStart()", StringComparison.Ordinal);
            int createCall = adapterSource.IndexOf("createPanel.BattleUIOpen()", StringComparison.Ordinal);
            if (shovelCall < 0 || gloveCall <= shovelCall || createCall <= gloveCall ||
                !adapterSource.Contains("if (shovel != null)") ||
                !adapterSource.Contains("if (glove != null)") ||
                !adapterSource.Contains("if (createPanel != null)"))
                throw new InvalidOperationException("Battle-entry adapter must preserve the original null guards and Shovel -> Glove -> CreatePanel call order.");

            int openBattleMethod = managerSource.IndexOf("public void OpenBattleUI()", StringComparison.Ordinal);
            int closeBattleMethod = managerSource.IndexOf("public void CloseBattleUI()", openBattleMethod, StringComparison.Ordinal);
            if (openBattleMethod < 0 || closeBattleMethod <= openBattleMethod)
                throw new InvalidOperationException("Could not isolate the UIManager.OpenBattleUI compatibility wrapper.");
            string openBattleBody = managerSource.Substring(openBattleMethod, closeBattleMethod - openBattleMethod);
            int delegation = openBattleBody.IndexOf("battleEntryPresentationOwner?.OpenBattleUI()", StringComparison.Ordinal);
            int quickChat = openBattleBody.IndexOf("SetPanel.SetQuickChatGroupActive(SetPanel.OpenQuickChat)", StringComparison.Ordinal);
            int battleActivation = openBattleBody.IndexOf("SetBattleRootActive(true)", StringComparison.Ordinal);
            int battleRootCalls = lvManagerSource.Split(new[] { "UIManager.Instance.SetBattleRootActive(" }, StringSplitOptions.None).Length - 1;
            int lastStandCalls = lvManagerSource.Split(new[] { "UIManager.Instance.SetLastStandButtonActive(" }, StringSplitOptions.None).Length - 1;
            int lastStandAvailabilityChecks = lvManagerSource.Split(new[] { "UIManager.Instance.HasLastStandButton" }, StringSplitOptions.None).Length - 1;
            if (delegation < 0 || quickChat <= delegation || battleActivation <= quickChat ||
                lvManagerSource.Split(new[] { "UIManager.Instance.OpenBattleUI();" }, StringSplitOptions.None).Length - 1 != 2 ||
                battleRootCalls != 3 || lastStandCalls != 3 || lastStandAvailabilityChecks != 2)
                throw new InvalidOperationException("UIManager/OpenBattleUI compatibility order changed: delegation=" + delegation +
                    ", QuickChat delegate=" + quickChat + ", Battle activation=" + battleActivation +
                    ", LVManager callsites=" + (lvManagerSource.Split(new[] { "UIManager.Instance.OpenBattleUI();" }, StringSplitOptions.None).Length - 1) +
                    ", root commands=" + battleRootCalls + ", LastStand commands=" + lastStandCalls +
                    ", LastStand availability checks=" + lastStandAvailabilityChecks +
                    ", method range=" + openBattleMethod + ".." + closeBattleMethod + ".");

            int startLastStandMethod = lvManagerSource.IndexOf("public void StartLastStand()", StringComparison.Ordinal);
            if (startLastStandMethod < 0)
                throw new InvalidOperationException("Could not find LVManager.StartLastStand.");
            int nextMethod = lvManagerSource.IndexOf("private void startRunLV()", startLastStandMethod, StringComparison.Ordinal);
            if (nextMethod <= startLastStandMethod)
                throw new InvalidOperationException("Could not isolate LVManager.StartLastStand command ordering.");
            string startLastStandBody = lvManagerSource.Substring(startLastStandMethod, nextMethod - startLastStandMethod);
            int hasButtonGuard = startLastStandBody.IndexOf("!UIManager.Instance.HasLastStandButton", StringComparison.Ordinal);
            int runLevel = startLastStandBody.IndexOf("RunLv()", StringComparison.Ordinal);
            int cooldowns = startLastStandBody.IndexOf("seedBankContext.StartAllCooldowns()", StringComparison.Ordinal);
            int hideButton = startLastStandBody.IndexOf("UIManager.Instance.SetLastStandButtonActive(false)", StringComparison.Ordinal);
            if (hasButtonGuard < 0 || runLevel <= hasButtonGuard || cooldowns <= runLevel || hideButton <= cooldowns)
                throw new InvalidOperationException("LVManager.StartLastStand must retain its missing-button guard and RunLv -> cooldown -> hide order.");

            string[] scriptPaths = Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories);
            Regex removedFieldConsumer = new Regex(@"UIManager\s*\.\s*Instance\s*\.\s*(shovel|glove|createPanel)\b");
            foreach (string scriptPath in scriptPaths)
            {
                if (scriptPath.EndsWith("UIManager.cs", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (removedFieldConsumer.IsMatch(File.ReadAllText(scriptPath)))
                    throw new InvalidOperationException("A script still accesses a removed UIManager battle-entry field: " + scriptPath);
            }
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not opened for battle-entry migration validation.");

            GameObject canvas = FindSingleRoot(scene, "Canvas");
            UIManager manager = canvas.GetComponent<UIManager>();
            Transform battleTransform = canvas.transform.Find("Battle");
            GameObject battleRoot = battleTransform != null ? battleTransform.gameObject : null;
            Transform lastStandTransform = battleTransform != null ? battleTransform.Find("LastStandBtn") : null;
            GameObject lastStandButton = lastStandTransform != null ? lastStandTransform.gameObject : null;
            BattleEntryPresentationAdapter adapter = battleRoot != null ? battleRoot.GetComponent<BattleEntryPresentationAdapter>() : null;
            Shovel shovel = FindSingle<Shovel>(scene);
            Glove glove = FindSingle<Glove>(scene);
            CreatePanel createPanel = FindSingle<CreatePanel>(scene);

            if (manager != null)
            {
                MethodInfo resolver = typeof(UIManager).GetMethod("ResolveBattleEntryPresentation", BindingFlags.Instance | BindingFlags.NonPublic);
                if (resolver == null)
                    throw new InvalidOperationException("Could not resolve UIManager's inactive Battle provider in the Editor scene fixture.");
                resolver.Invoke(manager, null);
            }

            if (!canvas.activeSelf || LocalFileId(canvas) != CanvasId ||
                battleRoot == null || LocalFileId(battleRoot) != BattleGameObjectId || battleRoot.activeSelf ||
                manager == null || LocalFileId(manager) != UIManagerComponentId ||
                adapter == null || adapter.gameObject != battleRoot || !adapter.enabled || adapter.isActiveAndEnabled ||
                LocalFileId(adapter) != AdapterComponentId ||
                lastStandButton == null || LocalFileId(lastStandButton) != LastStandButtonId ||
                !lastStandButton.activeSelf || lastStandButton.activeInHierarchy ||
                !manager.HasLastStandButton || !adapter.HasLastStandButton ||
                LocalFileId(shovel) != 4912 || LocalFileId(shovel.gameObject) != 44 ||
                LocalFileId(glove) != 5019 || LocalFileId(glove.gameObject) != 158 ||
                LocalFileId(createPanel) != 5274 || LocalFileId(createPanel.gameObject) != 430 ||
                !shovel.gameObject.activeSelf || shovel.gameObject.activeInHierarchy ||
                !glove.gameObject.activeInHierarchy || !createPanel.gameObject.activeInHierarchy ||
                adapter.BoundShovel != shovel || adapter.BoundGlove != glove || adapter.BoundCreatePanel != createPanel)
                throw new InvalidOperationException("Canvas/UIManager/inactive Battle provider, LastStand capability, original Shovel/Glove/CreatePanel identities or active-parent states changed.");

            MonoBehaviour[] providers = canvas.GetComponentsInChildren<MonoBehaviour>(true)
                .Where(component => component is IBattleEntryPresentation).ToArray();
            if (providers.Length != 1 || providers[0] != adapter)
                throw new InvalidOperationException("GameplayUI must contain exactly one battle-entry presentation provider under Canvas.");

            SerializedObject managerObject = new SerializedObject(manager);
            if (managerObject.FindProperty("shovel") != null ||
                managerObject.FindProperty("glove") != null ||
                managerObject.FindProperty("createPanel") != null ||
                managerObject.FindProperty("BattleUI") != null ||
                managerObject.FindProperty("LastStandBtn") != null)
                throw new InvalidOperationException("UIManager still exposes a removed battle-root or battle-entry serialized property.");

            SerializedObject adapterObject = new SerializedObject(adapter);
            SerializedProperty lastStandProperty = adapterObject.FindProperty("lastStandButton");
            if (lastStandProperty == null || lastStandProperty.objectReferenceValue != lastStandButton ||
                LocalFileId(lastStandProperty.objectReferenceValue) != LastStandButtonId)
                throw new InvalidOperationException("BattleEntryPresentationAdapter must own the original LastStandBtn GameObject 1022.");
        }

        private static string ReplaceExactBlock(string source, string original, string replacement)
        {
            int first = source.IndexOf(original, StringComparison.Ordinal);
            if (first < 0 || source.IndexOf(original, first + original.Length, StringComparison.Ordinal) >= 0)
                throw new InvalidOperationException("Expected one exact scene YAML block while moving BattleEntryPresentationAdapter.");
            return source.Substring(0, first) + replacement + source.Substring(first + original.Length);
        }

        private static T FindSingle<T>(Scene scene) where T : Component
        {
            T[] matches = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
            if (matches.Length != 1)
                throw new InvalidOperationException("Expected exactly one " + typeof(T).Name + " in GameplayUI; found " + matches.Length + ".");
            return matches[0];
        }

        private static GameObject FindSingleRoot(Scene scene, string name)
        {
            GameObject[] matches = scene.GetRootGameObjects().Where(root => root.name == name).ToArray();
            if (matches.Length != 1)
                throw new InvalidOperationException("Expected exactly one " + name + " root in " + ScenePath + ".");
            return matches[0];
        }

        private static long LocalFileId(UnityEngine.Object target)
        {
            string globalId = GlobalObjectId.GetGlobalObjectIdSlow(target).ToString();
            string[] parts = globalId.Split('-');
            if (parts.Length < 3 || !long.TryParse(parts[parts.Length - 2], out long fileId))
                throw new InvalidOperationException("Could not resolve a stable scene fileID for " + target.name + ": " + globalId);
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
