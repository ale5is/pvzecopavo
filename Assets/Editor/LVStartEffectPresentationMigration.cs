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
    /// Validates the Canvas-owned LVStartEF presentation boundary without changing its visual object.
    /// </summary>
    public static class LVStartEffectPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";

        [MenuItem("Tools/PvZ/Validate LVStartEF presentation port")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
            Debug.Log("[LVStartEffectPresentationMigration] PASS: UIManager delegates all four LVStartEF commands through the Canvas adapter; the original effect and Animator remain intact.");
        }

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();

            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            Scene previousActiveScene = SceneManager.GetActiveScene();
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            ValidateLoadedScene(scene);
            if (scene.isDirty)
                    throw new InvalidOperationException("LVStartEffectPresentationMigration validation dirtied GameplayUI; refusing to serialize unrelated scene data during a read-only audit.");

            Scene temporaryAnchor = default(Scene);
            if (SceneManager.sceneCount <= 1)
                temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            if (!EditorSceneManager.CloseScene(scene, true))
                throw new IOException("Could not close GameplayUI before the LVStartEF disk-reopen validation.");
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            ValidateLoadedScene(scene);

            string yaml = File.ReadAllText(ScenePath);
            string managerBlock = FindYamlBlock(yaml, 114, 5764);
            string adapterBlock = FindYamlBlock(yaml, 114, 196579836);
            string effectObjectBlock = FindYamlBlock(yaml, 1, 911);
            string effectAnimatorBlock = FindYamlBlock(yaml, 95, 2286);
            if (Regex.IsMatch(managerBlock, @"(?m)^  LVStartEF:") ||
                !Regex.IsMatch(adapterBlock, @"(?m)^  lvStartEf: \{fileID: 5758\}$") ||
                !effectObjectBlock.Contains("- component: {fileID: 2286}") ||
                !effectObjectBlock.Contains("- component: {fileID: 5758}") ||
                !Regex.IsMatch(effectAnimatorBlock, @"(?m)^  m_Controller: \{fileID: \d+, guid: [0-9a-f]{32}, type: 2\}$") ||
                Regex.Matches(yaml, @"(?m)^  LVStartEF:").Count != 0)
                throw new InvalidOperationException("Saved/reopened GameplayUI must move only the LVStartEF binding and preserve the original effect GameObject and Animator controller.");

            if (!wasLoaded && !EditorSceneManager.CloseScene(scene, true))
                throw new IOException("Could not restore GameplayUI's original unloaded state after LVStartEF validation.");
            if (temporaryAnchor.IsValid() && temporaryAnchor.isLoaded && !EditorSceneManager.CloseScene(temporaryAnchor, true))
                throw new IOException("Could not close the temporary scene used to reopen GameplayUI.");
            if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                EditorSceneManager.SetActiveScene(previousActiveScene);
            else if (wasLoaded && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.SetActiveScene(scene);
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            if (!typeof(ILVStartEffectPresentation).IsAssignableFrom(typeof(LVStartEffectPresentationAdapter)) ||
                typeof(UIManager).GetField("LVStartEF", flags) != null)
                throw new InvalidOperationException("LVStartEF contract/adapter assignment or UIManager serialized-field removal is incomplete.");

            string managerSource = File.ReadAllText("Assets/Scripts/00_Core/UIManager.cs") + File.ReadAllText("Assets/Scripts/00_Core/UIManager.PresentationResolution.cs");
            string contractSource = File.ReadAllText("Assets/Scripts/00_Core/ILVStartEffectPresentation.cs");
            string adapterSource = File.ReadAllText("Assets/Scripts/05_UI/LVStartEffectPresentationAdapter.cs");
            string effectSource = File.ReadAllText("Assets/Scripts/01_Gameplay/CombatEffects/LVStartEF.cs");
            string[] wrapperMethods = { "ShowLVStartEF", "StopLVStartEF", "ShowBigWaveEF", "ShowFinalWaveEF" };
            string[] providerCalls = { "ShowStart", "Stop", "ShowBigWave", "ShowFinalWave" };
            for (int i = 0; i < wrapperMethods.Length; i++)
            {
                MethodInfo method = typeof(UIManager).GetMethod(wrapperMethods[i], flags);
                if (method == null || !method.IsPublic ||
                    !managerSource.Contains("lvStartEffectPresentationOwner?." + providerCalls[i] + "()"))
                    throw new InvalidOperationException("UIManager compatibility wrapper no longer delegates " + wrapperMethods[i] + " through its cached LVStartEF provider.");
            }

            if (!contractSource.Contains("void ShowStart()") || !contractSource.Contains("void Stop()") ||
                !contractSource.Contains("void ShowBigWave()") || !contractSource.Contains("void ShowFinalWave()") ||
                !managerSource.Contains("ResolveLVStartEffectPresentation();") ||
                !managerSource.Contains("GetComponentsInChildren<MonoBehaviour>(true)") ||
                !managerSource.Contains("OfType<ILVStartEffectPresentation>()") ||
                !managerSource.Contains("behaviour.enabled && behaviour.gameObject.activeInHierarchy") ||
                adapterSource.Contains("LVStartEffectPresentationRegistry") ||
                adapterSource.Contains("private void OnEnable()") ||
                adapterSource.Contains("private void OnDisable()") ||
                !effectSource.Contains("private void Awake()") ||
                !effectSource.Contains("base.gameObject.SetActive(value: false)") ||
                !adapterSource.Contains("lvStartEf.Show()") || !adapterSource.Contains("lvStartEf.StopAll()") ||
                !adapterSource.Contains("lvStartEf.ShowBigWave()") || !adapterSource.Contains("lvStartEf.ShowFinalWave()") ||
                !effectSource.Contains("animator.Play(\"LVStartEF\", 0, 0f)") ||
                !effectSource.Contains("animator.Play(\"BigWave\", 0, 0f)"))
                throw new InvalidOperationException("LVStartEF presentation contract, Canvas provider resolution, passive adapter lifetime, self-deactivating effect behavior or original animation commands are incomplete.");
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not opened for LVStartEF migration validation.");

            GameObject[] roots = scene.GetRootGameObjects();
            GameObject canvas = FindSingle(roots, "Canvas");
            if (!canvas.activeSelf || LocalFileId(canvas) != 914)
                throw new InvalidOperationException("The always-active Canvas root identity changed.");

            UIManager manager = canvas.GetComponent<UIManager>();
            LVStartEffectPresentationAdapter adapter = canvas.GetComponent<LVStartEffectPresentationAdapter>();
            LVStartEF[] effects = roots.SelectMany(root => root.GetComponentsInChildren<LVStartEF>(true)).ToArray();
            if (effects.Length != 1)
                throw new InvalidOperationException("Expected exactly one LVStartEF component in GameplayUI; found " + effects.Length + ".");
            LVStartEF effect = effects[0];
            Animator animator = effect.GetComponent<Animator>();
            if (manager == null || LocalFileId(manager) != 5764 ||
                adapter == null || LocalFileId(adapter) != 196579836 ||
                effect == null || LocalFileId(effect) != 5758 || LocalFileId(effect.gameObject) != 911 ||
                animator == null || LocalFileId(animator) != 2286 ||
                adapter.BoundLVStartEffect != effect)
                throw new InvalidOperationException(
                    "Canvas/UIManager/adapter/LVStartEF/Animator identity or adapter target changed. " +
                    "manager=" + (manager == null ? "null" : LocalFileId(manager).ToString()) +
                    ", adapter=" + (adapter == null ? "null" : LocalFileId(adapter).ToString()) +
                    ", effect=" + (effect == null ? "null" : LocalFileId(effect).ToString()) +
                    ", effectGO=" + (effect == null ? "null" : LocalFileId(effect.gameObject).ToString()) +
                    ", animator=" + (animator == null ? "null" : LocalFileId(animator).ToString()) +
                    ", bound=" + (adapter == null || adapter.BoundLVStartEffect == null ? "null" : LocalFileId(adapter.BoundLVStartEffect).ToString()));
            if (!adapter.enabled || !adapter.gameObject.activeInHierarchy)
                throw new InvalidOperationException("LVStartEF adapter must remain enabled on the active Canvas root.");
            if (animator.runtimeAnimatorController == null)
                throw new InvalidOperationException("The original LVEF Animator controller is missing.");

            SerializedObject managerObject = new SerializedObject(manager);
            if (managerObject.FindProperty("LVStartEF") != null ||
                typeof(UIManager).GetField("LVStartEF", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) != null)
                throw new InvalidOperationException("UIManager still exposes the removed LVStartEF serialized property.");
        }

        private static GameObject FindSingle(GameObject[] roots, string name)
        {
            GameObject[] matches = roots.Where(root => root.name == name).ToArray();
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
