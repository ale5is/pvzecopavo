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
    /// Validates the Canvas-owned chooser presentation boundary and the original chooser bindings.
    /// </summary>
    public static class ChooserPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const long CanvasId = 914;
        private const long UIManagerId = 5764;
        private const long AdapterId = 196579837;
        private const long SeedChooserId = 5330;
        private const long ZombieChooserId = 4972;
        private const string AdapterGuid = "2d7e9a4c1b6f4380a5c2e8d1f7093b64";

        [MenuItem("Tools/PvZ/Validate chooser presentation port")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
            Debug.Log("[ChooserPresentationMigration] PASS: UIManager and Almanac use IChooserPresentation; Canvas adapter retains chooser IDs 5330/4972 and both ChangeChooser events.");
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
                throw new InvalidOperationException("GameplayUI has unsaved in-memory changes; refusing to close it for chooser save/reopen validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            Scene temporaryAnchor = default(Scene);
            try
            {
                ValidateLoadedScene(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException("Could not save GameplayUI during chooser presentation validation.");

                if (SceneManager.sceneCount <= 1)
                    temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before chooser disk-reopen validation.");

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

            Debug.Log("[ChooserPresentationMigration] PASS: exact Canvas provider, chooser IDs 5330/4972, Almanac card/page behavior and both persistent ChangeChooser events verified after scene reopen.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type contract = typeof(IChooserPresentation);
            Type[] signatureTypes = contract.GetMethods().SelectMany(method =>
                method.GetParameters().Select(parameter => parameter.ParameterType)
                    .Concat(new[] { method.ReturnType })).ToArray();
            if (signatureTypes.Contains(typeof(SeedChooser)) || signatureTypes.Contains(typeof(ZombieChooser)) ||
                !contract.IsAssignableFrom(typeof(ChooserPresentationAdapter)) ||
                typeof(ChooserPresentationAdapter).GetField("seedChooser", flags)?.FieldType != typeof(SeedChooser) ||
                typeof(ChooserPresentationAdapter).GetField("zombieChooser", flags)?.FieldType != typeof(ZombieChooser) ||
                typeof(UIManager).GetField("seedChooser", flags) != null ||
                typeof(UIManager).GetField("zombieChooser", flags) != null ||
                typeof(UIManager).GetField("chooserPresentationOwner", flags)?.FieldType != contract ||
                typeof(UIManager).GetProperty("ChooserPresentation", flags)?.PropertyType != contract ||
                typeof(UIManager).GetMethod("SetChooserType", flags) == null ||
                typeof(UIManager).GetMethod("ChangeChooser", flags)?.IsPublic != true ||
                typeof(UIManager).GetMethod("OnDestroy", flags) == null)
                throw new InvalidOperationException("UIManager and IChooserPresentation source contract is incomplete or exposes a concrete chooser type.");

            string managerSource = File.ReadAllText("Assets/Scripts/00_Core/UIManager.cs");
            string almanacSource = File.ReadAllText("Assets/Scripts/02_StartScene/AlmanacScence.cs");
            string adapterSource = File.ReadAllText("Assets/Scripts/05_UI/ChooserPresentationAdapter.cs");
            if (!managerSource.Contains("OfType<IChooserPresentation>()") ||
                !managerSource.Contains("if (chooserPresentations.Length > 1)") ||
                !managerSource.Contains("else if (chooserPresentations.Length == 1)") ||
                !managerSource.Contains("chooserPresentationOwner = null;") ||
                !managerSource.Contains("chooserPresentationOwner?.SetChooserType(type)") ||
                !managerSource.Contains("chooserPresentationOwner?.ChangeChooser()") ||
                almanacSource.Contains("UIManager.Instance.seedChooser") ||
                almanacSource.Contains("UIManager.Instance.zombieChooser") ||
                !almanacSource.Contains("GetPlantPageCount()") ||
                !almanacSource.Contains("GetZombiePageCount()") ||
                !almanacSource.Contains("GetPlantCardInfos(PageNum)") ||
                !almanacSource.Contains("GetZombieCardInfos(PageNum)") ||
                !adapterSource.Contains("public UIPlantCardNC[] GetPlantCardInfos(int page)") ||
                !adapterSource.Contains("public UIPlantCardNC[] GetZombieCardInfos(int page)"))
                throw new InvalidOperationException("UIManager/Almanac consumers are not fully routed through the chooser contract.");
        }

        private static void ValidateSavedSceneYaml()
        {
            // Git's checkout of this legacy scene uses bare CR line endings;
            // normalize before applying line-oriented YAML regexes.
            string yaml = File.ReadAllText(ScenePath).Replace("\r\n", "\n").Replace('\r', '\n');
            string canvasBlock = FindYamlBlock(yaml, 1, CanvasId);
            string managerBlock = FindYamlBlock(yaml, 114, UIManagerId);
            string adapterBlock = FindYamlBlock(yaml, 114, AdapterId);
            string seedBlock = FindYamlBlock(yaml, 114, SeedChooserId);
            string zombieBlock = FindYamlBlock(yaml, 114, ZombieChooserId);

            if (!canvasBlock.Contains("- component: {fileID: " + AdapterId + "}") ||
                Regex.IsMatch(managerBlock, @"(?m)^  (seedChooser|zombieChooser):") ||
                !adapterBlock.Contains("guid: " + AdapterGuid) ||
                !Regex.IsMatch(adapterBlock, @"(?m)^  seedChooser: \{fileID: " + SeedChooserId + @"\}$") ||
                !Regex.IsMatch(adapterBlock, @"(?m)^  zombieChooser: \{fileID: " + ZombieChooserId + @"\}$") ||
                !seedBlock.Contains("guid: 8466c52d214e82d276afb185ab57640e") ||
                !zombieBlock.Contains("guid: e4fb64d36261b57f914fb92f9b35391c"))
                throw new InvalidOperationException("Saved GameplayUI must preserve chooser component identities and move only the two exact references onto the Canvas adapter.");

            MatchCollection events = Regex.Matches(yaml,
                @"(?ms)^      - m_Target: \{fileID: 5764\}\r?\n        m_TargetAssemblyTypeName: UIManager, Assembly-CSharp\r?\n        m_MethodName: ChangeChooser\r?\n        m_Mode: 1\r?\n        m_Arguments:.*?\r?\n        m_CallState: 2$");
            if (events.Count != 2 || Regex.Matches(yaml, @"(?m)^        m_MethodName: ChangeChooser$").Count != 2)
                throw new InvalidOperationException("GameplayUI must retain exactly two persistent ChangeChooser events targeting UIManager component 5764.");
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for chooser presentation validation.");
            GameObject[] canvases = scene.GetRootGameObjects().Where(root => root.name == "Canvas").ToArray();
            if (canvases.Length != 1 || LocalFileId(canvases[0]) != CanvasId)
                throw new InvalidOperationException("GameplayUI Canvas root identity changed.");

            GameObject canvas = canvases[0];
            UIManager manager = canvas.GetComponent<UIManager>();
            ChooserPresentationAdapter adapter = canvas.GetComponent<ChooserPresentationAdapter>();
            SeedChooser seedChooser = canvas.GetComponentsInChildren<SeedChooser>(true).SingleOrDefault();
            ZombieChooser zombieChooser = canvas.GetComponentsInChildren<ZombieChooser>(true).SingleOrDefault();
            IChooserPresentation[] providers = canvas.GetComponentsInChildren<MonoBehaviour>(true)
                .OfType<IChooserPresentation>().ToArray();
            SerializedObject adapterObject = adapter != null ? new SerializedObject(adapter) : null;
            if (manager == null || LocalFileId(manager) != UIManagerId ||
                adapter == null || LocalFileId(adapter) != AdapterId ||
                seedChooser == null || LocalFileId(seedChooser) != SeedChooserId ||
                zombieChooser == null || LocalFileId(zombieChooser) != ZombieChooserId ||
                providers.Length != 1 || !ReferenceEquals(providers[0], adapter) ||
                adapterObject.FindProperty("seedChooser")?.objectReferenceValue != seedChooser ||
                adapterObject.FindProperty("zombieChooser")?.objectReferenceValue != zombieChooser)
                throw new InvalidOperationException("Reopened Canvas chooser provider, exact component identities or serialized targets changed.");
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
