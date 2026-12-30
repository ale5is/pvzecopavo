using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    public static class LevelDisplayPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private static readonly long[] GameObjectIds = { 1296, 1789396817, 937330540, 744667142 };
        private static readonly long[] ControllerIds = { 6122, 1789396819, 937330542, 744667144 };
        private static readonly long[] AdapterIds = { 196579846, 196579847, 196579848, 196579849 };
        private static readonly long[][] TargetIds =
        {
            new long[] { 1202689332, 1466777412, 1202689332, 3866, 3878 },
            new long[] { 414755175, 1537126559, 414755175, 53438939, 999894893 },
            new long[] { 296298499, 674367371, 296298499, 350426400, 11852965 },
            new long[] { 780291576, 563522232, 780291576, 837006135, 519275059 },
        };
        private static readonly string[] Names = { "Level1", "Level2", "Level3", "Level4" };

        public static void ValidateCurrentProject()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (string field in new[] { "MapImage", "LevelText", "REnderer", "LvCard", "LockImg" })
                if (typeof(LevelDisPlay).GetField(field, flags) != null)
                    throw new InvalidOperationException("LevelDisPlay still serializes presentation field " + field + ".");
            if (typeof(LevelDisPlay).GetField("presentation", flags)?.FieldType != typeof(ILevelDisplayPresentation))
                throw new InvalidOperationException("LevelDisPlay does not use the narrow presentation contract.");
            if (!typeof(ILevelDisplayPresentation).IsAssignableFrom(typeof(LevelDisplayPresentationAdapter)))
                throw new InvalidOperationException("LevelDisplayPresentationAdapter does not implement the contract.");
            if (typeof(IChooserPresentation).GetMethod("GetPlantCardInfo") == null ||
                typeof(ChooserPresentationAdapter).GetMethod("GetPlantCardInfo") == null ||
                typeof(IChooserPresentation).GetMethod("UnlockPlantCard") == null ||
                typeof(ChooserPresentationAdapter).GetMethod("UnlockPlantCard") == null)
                throw new InvalidOperationException("Chooser presentation must expose reward plant lookup and live unlock refresh without relying on SeedChooser singleton activation.");
            string chooserSource = File.ReadAllText("Assets/Scripts/05_UI/ChooserPresentationAdapter.cs");
            if (!chooserSource.Contains("GetComponentsInChildren<UIPlantCardNC>(true)"))
                throw new InvalidOperationException("Chooser reward lookup must fall back to inactive serialized plant cards before SeedChooser Awake initializes its cache.");
            string plantCardSource = File.ReadAllText("Assets/Scripts/05_UI/UIPlantCardNC.cs");
            if (!plantCardSource.Contains("public Sprite EnsureOwnerSprite()") ||
                !plantCardSource.Contains("Sprite ownerSprite = EnsureOwnerSprite()"))
                throw new InvalidOperationException("Inactive plant-card lookup must capture the original sprite before unlock or next-level preview presentation.");
            string levelDisplaySource = File.ReadAllText("Assets/Scripts/05_UI/LevelDisPlay.cs");
            if (!levelDisplaySource.Contains("UIManager.Instance.ChooserPresentation") ||
                levelDisplaySource.Contains("SeedChooser.Instance.GetCardInfo(lv.BootyPlant)"))
                throw new InvalidOperationException("LevelDisPlay must resolve reward cards through the active chooser presentation owner.");
            string gameManagerSource = File.ReadAllText("Assets/Scripts/00_Core/GameManager.cs") +
                File.ReadAllText("Assets/Scripts/00_Core/GameManager.Progress.cs");
            if (!gameManagerSource.Contains("UIManager.Instance.ChooserPresentation.UnlockPlantCard(plantType)"))
                throw new InvalidOperationException("GameManager.AddNewPlant must immediately refresh the newly unlocked plant card.");

            Scene previous = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previous == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved changes; refusing to close it for LevelDisplay validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            Scene anchor = default(Scene);
            try
            {
                ValidateScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("LevelDisplayPresentationMigration validation dirtied GameplayUI; refusing to serialize unrelated scene data during a read-only audit.");
                if (SceneManager.sceneCount <= 1)
                    anchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before LevelDisplay disk-reopen validation.");
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                ValidateScene(scene);
            }
            finally
            {
                if (!wasLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
                if (anchor.IsValid() && anchor.isLoaded)
                    EditorSceneManager.CloseScene(anchor, true);
                if (wasLoaded && wasActive && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.SetActiveScene(scene);
                else if (previous.IsValid() && previous.isLoaded)
                    EditorSceneManager.SetActiveScene(previous);
            }
            Debug.Log("[LevelDisplayPresentationMigration] PASS: four LevelDisPlay cards retain their original five view targets through same-object adapters and scene reopen.");
        }

        private static void ValidateScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for LevelDisplay validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(item => item.name == "Canvas");
            Transform root = canvas != null ? canvas.transform.Find("LevelSelect") : null;
            if (root == null)
                throw new InvalidOperationException("Canvas/LevelSelect is missing.");

            ChooserPresentationAdapter[] chooserAdapters = canvas.GetComponentsInChildren<ChooserPresentationAdapter>(true);
            if (chooserAdapters.Length != 1)
                throw new InvalidOperationException("GameplayUI must contain exactly one chooser presentation adapter for level reward previews.");
            UIPlantCardNC firstRewardCard = chooserAdapters[0].GetPlantCardInfo(PlantType.WallNut);
            if (firstRewardCard == null || firstRewardCard.OwnerSprite == null)
                throw new InvalidOperationException("The first Adventure plant reward (WallNut) must resolve its original card sprite even before SeedChooser Awake initializes its cache.");

            for (int i = 0; i < Names.Length; i++)
            {
                Transform card = root.Find(Names[i]);
                LevelDisPlay controller = card != null ? card.GetComponent<LevelDisPlay>() : null;
                LevelDisplayPresentationAdapter[] adapters = card != null
                    ? card.GetComponents<LevelDisplayPresentationAdapter>() : Array.Empty<LevelDisplayPresentationAdapter>();
                ILevelDisplayPresentation[] providers = card != null
                    ? card.GetComponents<MonoBehaviour>().OfType<ILevelDisplayPresentation>().ToArray() : Array.Empty<ILevelDisplayPresentation>();
                if (card == null || controller == null || adapters.Length != 1 || providers.Length != 1 ||
                    LocalId(card.gameObject) != GameObjectIds[i] || LocalId(controller) != ControllerIds[i] ||
                    LocalId(adapters[0]) != AdapterIds[i] || !ReferenceEquals(providers[0], adapters[0]))
                    throw new InvalidOperationException(Names[i] + " does not have exactly one same-object adapter with preserved scene identities.");

                SerializedObject serialized = new SerializedObject(adapters[0]);
                string[] fields = { "mapImage", "levelText", "selectionRenderer", "levelCard", "lockImage" };
                for (int field = 0; field < fields.Length; field++)
                {
                    SerializedProperty property = serialized.FindProperty(fields[field]);
                    if (property == null || property.objectReferenceValue == null || LocalId(property.objectReferenceValue) != TargetIds[i][field])
                        throw new InvalidOperationException(Names[i] + "." + fields[field] + " no longer targets its original component.");
                }
            }
        }

        private static long LocalId(UnityEngine.Object target)
        {
            string[] parts = GlobalObjectId.GetGlobalObjectIdSlow(target).ToString().Split('-');
            if (parts.Length < 3 || !long.TryParse(parts[parts.Length - 2], out long id))
                throw new InvalidOperationException("Could not resolve stable scene fileID for " + target.name + ".");
            return id;
        }
    }
}
