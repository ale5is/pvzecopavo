using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Validates that PlayerShow keeps multiplayer state while its three visual bindings
    /// are owned by a same-object Canvas view adapter.
    /// </summary>
    public static class PlayerShowPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";

        private struct Binding
        {
            public readonly string Path;
            public readonly long GameObjectId;
            public readonly long PlayerShowId;
            public readonly long AdapterId;
            public readonly long StateId;
            public readonly long MapSpriteId;
            public readonly long NameTextId;
            public readonly long SeedBankId;

            public Binding(string path, long gameObjectId, long playerShowId, long adapterId,
                long stateId, long mapSpriteId, long nameTextId, long seedBankId)
            {
                Path = path;
                GameObjectId = gameObjectId;
                PlayerShowId = playerShowId;
                AdapterId = adapterId;
                StateId = stateId;
                MapSpriteId = mapSpriteId;
                NameTextId = nameTextId;
                SeedBankId = seedBankId;
            }
        }

        private static readonly Binding[] Bindings =
        {
            new Binding("Canvas/Battle/PlayerList/PlayerShow", 1556, 6339, 196579868,
                329622703, 927588019, 2093904594, 5841),
            new Binding("Canvas/Battle/PlayerList/PlayerShow2", 475705161, 475705163, 196579869,
                1437482179, 1202553517, 1606813771, 71418995),
            new Binding("Canvas/Battle/PlayerList/PlayerShow3", 1549315573, 1549315575, 196579870,
                1324607855, 2067683584, 1482706695, 953539086),
            new Binding("Canvas/Battle/PlayerList/PlayerShow4", 968704165, 968704167, 196579871,
                939135169, 1063993273, 769108209, 1341827512)
        };

        [MenuItem("Tools/PvZ/Validate PlayerShow presentation view port")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
            Debug.Log("[PlayerShowPresentationMigration] PASS: all four PlayerShow instances retain gameplay state while State, MapSprite and nameText are owned by same-object adapters; exact targets and saved-scene reopen verified.");
        }

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();

            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene temporaryAnchor = default(Scene);

            try
            {
                if (!wasLoaded)
                    scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("PlayerShow presentation validation must not modify GameplayUI.");

                if (SceneManager.sceneCount <= 1)
                    temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before the saved-YAML reopen validation.");

                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                ValidateLoadedScene(scene);
                ValidateSavedYaml();
            }
            finally
            {
                if (!wasLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);

                if (temporaryAnchor.IsValid() && temporaryAnchor.isLoaded)
                    EditorSceneManager.CloseScene(temporaryAnchor, true);

                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                    EditorSceneManager.SetActiveScene(previousActiveScene);
                else if (wasLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.SetActiveScene(scene);
            }
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            ValidateCompatibilityProperty("State", typeof(Image));
            ValidateCompatibilityProperty("MapSprite", typeof(Image));
            ValidateCompatibilityProperty("nameText", typeof(Text));

            if (typeof(PlayerShow).GetField("State", flags) != null ||
                typeof(PlayerShow).GetField("MapSprite", flags) != null ||
                typeof(PlayerShow).GetField("nameText", flags) != null ||
                typeof(PlayerShow).GetField("SeedBank", flags)?.FieldType != typeof(OnlineSeedBank) ||
                typeof(PlayerShow).GetField("plantInGrid", flags)?.FieldType != typeof(PlantBase) ||
                typeof(PlayerShow).GetField("zombieInGrid", flags)?.FieldType != typeof(ZombieBase) ||
                !typeof(IPlayerShowView).IsAssignableFrom(typeof(PlayerShowViewAdapter)) ||
                !typeof(IPointerEnterHandler).IsAssignableFrom(typeof(PlayerShow)) ||
                !typeof(IPointerExitHandler).IsAssignableFrom(typeof(PlayerShow)))
                throw new InvalidOperationException("PlayerShow must retain gameplay state and pointer handlers while moving only its three visual fields.");

            if (typeof(PlayerShowViewAdapter).GetMethod("Awake", flags) != null ||
                typeof(PlayerShowViewAdapter).GetMethod("OnEnable", flags) != null ||
                typeof(PlayerShowViewAdapter).GetMethod("OnDisable", flags) != null)
                throw new InvalidOperationException("PlayerShowViewAdapter must not add a lifecycle callback to the inactive Battle hierarchy.");

            string playerShowSource = File.ReadAllText("Assets/Scripts/03_Multiplayer/PlayerShow.cs");
            string adapterSource = File.ReadAllText("Assets/Scripts/05_UI/PlayerShowViewAdapter.cs");
            if (!playerShowSource.Contains("GetComponents<MonoBehaviour>()") ||
                !playerShowSource.Contains("View.State") ||
                !playerShowSource.Contains("View.MapSprite") ||
                !playerShowSource.Contains("View.NameText") ||
                !adapterSource.Contains("IPlayerShowView") ||
                !adapterSource.Contains("[SerializeField] private Image state") ||
                !adapterSource.Contains("[SerializeField] private Image mapSprite") ||
                !adapterSource.Contains("[SerializeField] private Text nameText"))
                throw new InvalidOperationException("PlayerShow compatibility properties or adapter-owned serialized fields are incomplete.");
        }

        private static void ValidateCompatibilityProperty(string name, Type propertyType)
        {
            PropertyInfo property = typeof(PlayerShow).GetProperty(name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (property == null || property.PropertyType != propertyType ||
                !property.CanRead || !property.CanWrite)
                throw new InvalidOperationException("PlayerShow compatibility property " + name + " must preserve its original writable type.");
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not opened for PlayerShow presentation validation.");

            GameObject canvas = FindRoot(scene, "Canvas");
            if (LocalFileId(canvas) != 914 || !canvas.activeSelf)
                throw new InvalidOperationException("The original active Canvas root identity changed.");

            BattlePlayerList playerList = FindSingle<BattlePlayerList>(canvas);
            if (playerList == null || LocalFileId(playerList) != 5914 || LocalFileId(playerList.gameObject) != 1069)
                throw new InvalidOperationException("The original BattlePlayerList owner changed.");

            PlayerShow[] shows = new PlayerShow[Bindings.Length];
            for (int i = 0; i < Bindings.Length; i++)
            {
                Binding binding = Bindings[i];
                Transform target = FindPath(canvas.transform, binding.Path.Substring("Canvas/".Length));
                if (target == null || LocalFileId(target.gameObject) != binding.GameObjectId ||
                    !target.gameObject.activeSelf || target.gameObject.activeInHierarchy)
                    throw new InvalidOperationException("PlayerShow hierarchy/active state changed: " + binding.Path);

                PlayerShow show = target.GetComponent<PlayerShow>();
                PlayerShowViewAdapter adapter = target.GetComponent<PlayerShowViewAdapter>();
                if (show == null || LocalFileId(show) != binding.PlayerShowId ||
                    adapter == null || LocalFileId(adapter) != binding.AdapterId ||
                    !adapter.enabled || adapter.gameObject != show.gameObject)
                    throw new InvalidOperationException("PlayerShow/controller/adapter identity changed: " + binding.Path);

                if (adapter.State == null || LocalFileId(adapter.State) != binding.StateId ||
                    adapter.MapSprite == null || LocalFileId(adapter.MapSprite) != binding.MapSpriteId ||
                    adapter.NameText == null || LocalFileId(adapter.NameText) != binding.NameTextId ||
                    show.State != adapter.State || show.MapSprite != adapter.MapSprite || show.nameText != adapter.NameText)
                    throw new InvalidOperationException("PlayerShow visual binding changed: " + binding.Path);

                if (show.SeedBank == null || LocalFileId(show.SeedBank) != binding.SeedBankId ||
                    show.plantInGrid != null || show.zombieInGrid != null)
                    throw new InvalidOperationException("PlayerShow gameplay/card state must remain on its original controller: " + binding.Path);

                shows[i] = show;
            }

            if (playerList.HostShow != shows[0] || playerList.Player2Show != shows[1] ||
                playerList.Player3Show != shows[2] || playerList.Player4Show != shows[3])
                throw new InvalidOperationException("BattlePlayerList must retain the same four PlayerShow controller references.");

            if (canvas.GetComponentsInChildren<PlayerShow>(true).Length != 4 ||
                canvas.GetComponentsInChildren<PlayerShowViewAdapter>(true).Length != 4)
                throw new InvalidOperationException("GameplayUI must contain exactly four PlayerShow controllers and four view adapters.");
        }

        private static void ValidateSavedYaml()
        {
            string yaml = File.ReadAllText(ScenePath);
            for (int i = 0; i < Bindings.Length; i++)
            {
                Binding binding = Bindings[i];
                string controller = FindYamlBlock(yaml, 114, binding.PlayerShowId);
                string adapter = FindYamlBlock(yaml, 114, binding.AdapterId);
                if (Regex.IsMatch(controller, @"(?m)^  (State|MapSprite|nameText):") ||
                    !Regex.IsMatch(controller, @"(?m)^  SeedBank: \{fileID: " + binding.SeedBankId + @"\}$") ||
                    !Regex.IsMatch(controller, @"(?m)^  plantInGrid: \{fileID: 0\}$") ||
                    !Regex.IsMatch(controller, @"(?m)^  zombieInGrid: \{fileID: 0\}$") ||
                    !Regex.IsMatch(adapter, @"(?m)^  state: \{fileID: " + binding.StateId + @"\}$") ||
                    !Regex.IsMatch(adapter, @"(?m)^  mapSprite: \{fileID: " + binding.MapSpriteId + @"\}$") ||
                    !Regex.IsMatch(adapter, @"(?m)^  nameText: \{fileID: " + binding.NameTextId + @"\}$"))
                    throw new InvalidOperationException("Saved GameplayUI does not preserve the exact PlayerShow adapter/gameplay bindings for " + binding.Path + ".");
            }
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            GameObject[] matches = Array.FindAll(scene.GetRootGameObjects(), root => root.name == name);
            if (matches.Length != 1)
                throw new InvalidOperationException("Expected exactly one " + name + " root in " + ScenePath + ".");
            return matches[0];
        }

        private static T FindSingle<T>(GameObject root) where T : Component
        {
            T[] matches = root.GetComponentsInChildren<T>(true);
            return matches.Length == 1 ? matches[0] : null;
        }

        private static Transform FindPath(Transform root, string relativePath)
        {
            return root.Find(relativePath);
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
