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
    public static class AcvmentManagerPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/FrontendCatalog.unity";
        private const string PrefabGuid = "3b2c1e68cdeb3864e84eda924ebeb83d";
        private const string EmptyIconGuid = "7600825aa557c7c408d98e2e9f0dcd51";
        private const long GameObjectId = 707;
        private const long ControllerId = 5566;
        private const long AdapterId = 196580120;
        private static readonly string[] IconGuids =
        {
            "98166e1528069e945b681823824e21c5", "409d364d2107a4545b4fcb9abfb634ea",
            "5a5989b1e9c8de34a94115438c13e019", "fbdba5c425e66314c984e616461f7a00",
            "a81e8b361cd02614db446a0f517aa81d", "e3d6aeb0e1f4436478829e83de2c8f56",
            "30a88120f8265b542806c0786d553f4a", "eccc34cb2f47e8346a7c24ccb204e8a3",
            "3ef44efe3e30f8545b8b1eaf7e854a23", "054d82fd2a183244095d405f8173b204",
            "47b5a835e70399f4a9f222d7de9b5bb8", "80790be7ef3cdf141a22a047f1d8b294",
            "349e26da14655354983693c7245e1d7c", "46e5eef1dc4d88041ac1caf40a8a7fe3",
            "2c3181d0fcfc5ae41a93004dcdd35a6c", "790383c3fa37ab842aec2374a2e6e981",
            "0e7b99a85f30dd04daa5222ffe6a8fe4"
        };

        public static void ValidateCurrentProject()
        {
            if (AchievementCatalog.DisplayOrder.Count != Enum.GetValues(typeof(Acvname)).Length ||
                AchievementCatalog.DisplayOrder.Distinct().Count() != AchievementCatalog.DisplayOrder.Count ||
                Enum.GetValues(typeof(Acvname)).Cast<Acvname>().Except(AchievementCatalog.DisplayOrder).Any())
                throw new InvalidOperationException("Achievement catalog order must contain every enum value exactly once.");

            foreach (Acvname achievement in AchievementCatalog.DisplayOrder)
            {
                if (AchievementCatalog.GetName(achievement) == "???" ||
                    AchievementCatalog.GetDescription(achievement) == "???")
                    throw new InvalidOperationException("Achievement catalog copy is incomplete for " + achievement + ".");
            }

            Type managerType = typeof(AcvmentManager);
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            if (managerType.GetField("AchivPrefab", flags) != null ||
                managerType.GetField("EmptyIcon", flags) != null ||
                managerType.GetField("AcvIcons", flags) != null ||
                managerType.GetField("CurrLvOverAcv", flags) != null ||
                managerType.GetField("GetOnlyOne", flags) != null ||
                managerType.GetMethod("GetAchivName", flags) != null ||
                managerType.GetMethod("GetAchivContent", flags) != null ||
                managerType.GetMethod("CreateAchievementUI", flags) != null ||
                managerType.GetMethod("UpdateAchievementUI", flags) != null ||
                managerType.GetMethod(nameof(AcvmentManager.InitAcvment), Type.EmptyTypes) == null ||
                typeof(IAcvmentManagerView).GetMethod(nameof(IAcvmentManagerView.ShowAchievements)) == null ||
                !typeof(IAcvmentManagerView).IsAssignableFrom(typeof(AcvmentManagerPresentationAdapter)))
                throw new InvalidOperationException("Achievement manager still owns presentation or its view contract changed.");

            Type progressType = typeof(AchievementProgressService);
            FieldInfo progressField = managerType.GetField("progress", flags);
            if (progressType.GetMethod(nameof(AchievementProgressService.EnsureCapacity)) == null ||
                progressType.GetMethod(nameof(AchievementProgressService.ResetLevel)) == null ||
                progressType.GetMethod(nameof(AchievementProgressService.TryRecord)) == null ||
                progressField == null || !progressField.FieldType.Equals(progressType))
                throw new InvalidOperationException("Achievement progress lifecycle must be owned by AchievementProgressService.");

            ValidateProgressServiceBehavior();

            Scene previous = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previous == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("FrontendCatalog has unsaved changes; refusing to close it for achievement migration validation.");

            Scene anchor = default(Scene);
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                ValidateScene(scene);
                if (SceneManager.sceneCount <= 1)
                    anchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close FrontendCatalog before achievement migration disk-reopen validation.");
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

            Debug.Log("[AcvmentManagerPresentationMigration] PASS: achievement controller, 17-entry catalog, original prefab and all 18 icon references survive scene disk reopen.");
        }

        private static void ValidateProgressServiceBehavior()
        {
            AchievementProgressService service = new AchievementProgressService();
            var counts = new System.Collections.Generic.List<int>();
            service.EnsureCapacity(counts);
            if (counts.Count != Enum.GetValues(typeof(Acvname)).Length)
                throw new InvalidOperationException("Achievement progress service did not initialize every saved counter.");

            AchievementProgressResult firstUnique = service.TryRecord(Acvname.Plant49, counts);
            AchievementProgressResult duplicateUnique = service.TryRecord(Acvname.Plant49, counts);
            if (!firstUnique.Recorded || !firstUnique.FirstCompletion || firstUnique.Count != 1 || duplicateUnique.Recorded)
                throw new InvalidOperationException("Single-completion achievement must be recorded once per level.");

            service.ResetLevel();
            AchievementProgressResult repeatedUnique = service.TryRecord(Acvname.Plant49, counts);
            if (!repeatedUnique.Recorded || repeatedUnique.FirstCompletion || repeatedUnique.Count != 1)
                throw new InvalidOperationException("Single-completion achievement must remain capped across levels.");

            service.ResetLevel();
            AchievementProgressResult firstRepeatable = service.TryRecord(Acvname.Potato5, counts);
            AchievementProgressResult duplicateRepeatable = service.TryRecord(Acvname.Potato5, counts);
            service.ResetLevel();
            AchievementProgressResult secondRepeatable = service.TryRecord(Acvname.Potato5, counts);
            if (!firstRepeatable.Recorded || !firstRepeatable.FirstCompletion || firstRepeatable.Count != 1 ||
                duplicateRepeatable.Recorded || !secondRepeatable.Recorded || secondRepeatable.FirstCompletion ||
                secondRepeatable.Count != 2)
                throw new InvalidOperationException("Repeatable achievement must increment once per level and identify first completion.");

            service.ResetLevel();
            counts[(int)Acvname.Cherry25] = int.MaxValue;
            AchievementProgressResult saturated = service.TryRecord(Acvname.Cherry25, counts);
            service.ResetLevel();
            AchievementProgressResult invalid = service.TryRecord((Acvname)(-1), counts);
            if (!saturated.Recorded || saturated.Count != int.MaxValue || invalid.Recorded)
                throw new InvalidOperationException("Achievement counters must saturate safely and reject invalid enum values.");
        }

        private static void ValidateScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("FrontendCatalog was not reopened for achievement migration validation.");

            GameObject root = scene.GetRootGameObjects().SingleOrDefault(item => item.name == "AcvmentScence");
            AcvmentManager controller = root != null ? root.GetComponent<AcvmentManager>() : null;
            AcvmentManagerPresentationAdapter[] adapters = root != null
                ? root.GetComponents<AcvmentManagerPresentationAdapter>()
                : Array.Empty<AcvmentManagerPresentationAdapter>();
            IAcvmentManagerView[] providers = root != null
                ? root.GetComponents<MonoBehaviour>().OfType<IAcvmentManagerView>().ToArray()
                : Array.Empty<IAcvmentManagerView>();
            if (root == null || controller == null || adapters.Length != 1 || providers.Length != 1 ||
                LocalId(root) != GameObjectId || LocalId(controller) != ControllerId ||
                LocalId(adapters[0]) != AdapterId || !ReferenceEquals(providers[0], adapters[0]))
                throw new InvalidOperationException("AcvmentScence must retain one controller and exactly one same-object presentation adapter with original component identities.");

            SerializedObject serialized = new SerializedObject(adapters[0]);
            SerializedProperty prefab = serialized.FindProperty("achivPrefab");
            SerializedProperty emptyIcon = serialized.FindProperty("emptyIcon");
            SerializedProperty icons = serialized.FindProperty("acvIcons");
            if (prefab == null || prefab.objectReferenceValue == null ||
                AssetDatabase.GetAssetPath(prefab.objectReferenceValue) != "Assets/GameObject/Achievement.prefab" ||
                AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(prefab.objectReferenceValue)) != PrefabGuid ||
                emptyIcon == null || emptyIcon.objectReferenceValue == null ||
                AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(emptyIcon.objectReferenceValue)) != EmptyIconGuid ||
                icons == null || !icons.isArray || icons.arraySize != IconGuids.Length)
                throw new InvalidOperationException("Achievement adapter lost its original prefab, empty icon or 17 ordered icon assets.");

            for (int i = 0; i < IconGuids.Length; i++)
            {
                UnityEngine.Object icon = icons.GetArrayElementAtIndex(i).objectReferenceValue;
                if (icon == null || AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(icon)) != IconGuids[i])
                    throw new InvalidOperationException("Achievement icon reference changed at display index " + i + ".");
            }

            SerializedObject legacy = new SerializedObject(controller);
            foreach (string field in new[] { "AchivPrefab", "EmptyIcon", "AcvIcons" })
                if (legacy.FindProperty(field) != null)
                    throw new InvalidOperationException("AcvmentManager still serializes presentation field " + field + ".");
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
