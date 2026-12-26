using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pavo.EditorAudit
{
    public static class PvPSelectorPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string AdapterGuid = "f5b7d9e1a3c54d6f8a0b2c4e6f8d1b32";
        private const long GameObjectId = 1466;
        private const long ControllerId = 6292;
        private const long AdapterId = 196579857;
        private static readonly string[] LegacyFields =
        {
            "SkySunImg", "SkyMoonImg", "LeftImg", "RightImg", "Plant", "Zombie", "PlantAndZombie",
            "StartPage", "SettingPage", "StartBtnTr", "SettingBtnTr", "TimeInput", "SunNumInput",
            "ModeTexts", "RedNameTexts", "BlueNameTexts", "CardNumText"
        };
        private static readonly string[] ButtonMethods =
        {
            "SunChangeBtn", "AddCard", "JoinBlueBtn", "MoonChangeBtn", "DownCard", "ZvZBtn", "StartBtn",
            "PvZBtn", "SettingBtn", "PvPBtn", "JoinRedBtn", "BackBtn", "PZvPZBtn"
        };
        private static readonly (string field, long id)[] ScalarTargets =
        {
            ("skySunImg", 4090), ("skyMoonImg", 345784420), ("leftImg", 771218827), ("rightImg", 447963164),
            ("startPage", 3924), ("settingPage", 4336), ("startBtnTr", 4248), ("settingBtnTr", 4132),
            ("timeInput", 1394429946), ("sunNumInput", 633980990), ("cardNumText", 1656789705)
        };
        private static readonly long[] ModeTextIds = { 33270764, 954801001, 677633068, 378636609 };
        private static readonly long[] RedNameTextIds = { 651276076, 477341612, 1273909530 };
        private static readonly long[] BlueNameTextIds = { 423918493, 1507972462, 1653418717 };
        private static readonly (string field, string path, string guid)[] SpriteAssets =
        {
            ("plant", "Assets/Sprite/PvPsunflowerHead.asset", "525c20fabeef50643b1aa6d8398a7def"),
            ("zombie", "Assets/Sprite/PvPzombieHead.asset", "45d80db21e95441419004123ff1a7cd8"),
            ("plantAndZombie", "Assets/Sprite/PvPtwoHead.asset", "3af48bdeea8903b44a37c57bf716f29b")
        };

        public static void ValidateCurrentProject()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (string field in LegacyFields)
                if (typeof(PvPSelector).GetField(field, flags) != null)
                    throw new InvalidOperationException("PvPSelector still owns serialized view field " + field + ".");
            if (typeof(PvPSelector).GetField("view", flags)?.FieldType != typeof(IPvPSelectorView) ||
                typeof(PvPSelector).GetProperty("View", flags) == null ||
                !typeof(IPvPSelectorView).IsAssignableFrom(typeof(PvPSelectorPresentationAdapter)) ||
                typeof(PvPSelector).GetField("Instance", BindingFlags.Public | BindingFlags.Static) == null ||
                typeof(PvPSelector).GetField("CurrMode", flags) == null ||
                typeof(PvPSelector).GetField("RedTeamNames", flags) == null ||
                typeof(PvPSelector).GetField("BlueTeamNames", flags) == null ||
                typeof(PvPSelector).GetField("CardNum", flags) == null)
                throw new InvalidOperationException("PvPSelector view contract or gameplay state ownership changed.");

            Scene previous = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previous == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved changes; refusing to close it for PvPSelector validation.");
            Scene anchor = default(Scene);
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                ValidateScene(scene);
                if (SceneManager.sceneCount <= 1)
                    anchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before PvPSelector disk-reopen validation.");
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
            Debug.Log("[PvPSelectorPresentationMigration] PASS: all 24 view references and 13 persistent button methods survive scene reopen.");
        }

        private static void ValidateScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for PvPSelector validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(item => item.name == "Canvas");
            Transform root = canvas != null ? canvas.transform.Find("PvPSelector") : null;
            PvPSelector controller = root != null ? root.GetComponent<PvPSelector>() : null;
            PvPSelectorPresentationAdapter[] adapters = root != null
                ? root.GetComponents<PvPSelectorPresentationAdapter>() : Array.Empty<PvPSelectorPresentationAdapter>();
            IPvPSelectorView[] providers = root != null
                ? root.GetComponents<MonoBehaviour>().OfType<IPvPSelectorView>().ToArray() : Array.Empty<IPvPSelectorView>();
            if (root == null || controller == null || adapters.Length != 1 || providers.Length != 1 ||
                LocalId(root.gameObject) != GameObjectId || LocalId(controller) != ControllerId ||
                LocalId(adapters[0]) != AdapterId || !ReferenceEquals(providers[0], adapters[0]))
                throw new InvalidOperationException("PvPSelector does not have exactly one same-object view adapter with preserved component identities.");

            SerializedObject serialized = new SerializedObject(adapters[0]);
            foreach ((string field, long id) in ScalarTargets)
                RequireTarget(serialized.FindProperty(field), id, field);
            RequireArray(serialized.FindProperty("modeTexts"), ModeTextIds, "modeTexts");
            RequireArray(serialized.FindProperty("redNameTexts"), RedNameTextIds, "redNameTexts");
            RequireArray(serialized.FindProperty("blueNameTexts"), BlueNameTextIds, "blueNameTexts");
            foreach ((string field, string path, string guid) in SpriteAssets)
            {
                SerializedProperty property = serialized.FindProperty(field);
                RequireTarget(property, 21300000, field);
                if (AssetDatabase.GetAssetPath(property.objectReferenceValue) != path || AssetDatabase.AssetPathToGUID(path) != guid)
                    throw new InvalidOperationException("PvPSelector sprite asset " + field + " changed.");
            }

            SerializedObject legacy = new SerializedObject(controller);
            foreach (string field in LegacyFields)
                if (legacy.FindProperty(field) != null)
                    throw new InvalidOperationException("PvPSelector scene still serializes legacy view field " + field + ".");
            foreach (string field in new[] { "CurrMode", "SkySun", "SkyMoon", "RedTeamNames", "BlueTeamNames", "CardNum" })
                if (legacy.FindProperty(field) == null)
                    throw new InvalidOperationException("PvPSelector gameplay state " + field + " was not retained.");

            string[] eventMethods = root.GetComponentsInChildren<Button>(true)
                .SelectMany(button => Enumerable.Range(0, button.onClick.GetPersistentEventCount())
                    .Where(index => button.onClick.GetPersistentTarget(index) == controller)
                    .Select(index => button.onClick.GetPersistentMethodName(index)))
                .OrderBy(value => value, StringComparer.Ordinal).ToArray();
            string[] expected = ButtonMethods.OrderBy(value => value, StringComparer.Ordinal).ToArray();
            if (!eventMethods.SequenceEqual(expected))
                throw new InvalidOperationException("PvPSelector persistent Button methods changed: " + string.Join(", ", eventMethods));
        }

        private static void RequireArray(SerializedProperty property, long[] ids, string field)
        {
            if (property == null || !property.isArray || property.arraySize != ids.Length)
                throw new InvalidOperationException("PvPSelector array " + field + " changed size.");
            for (int i = 0; i < ids.Length; i++)
                RequireTarget(property.GetArrayElementAtIndex(i), ids[i], field + "[" + i + "]");
        }

        private static void RequireTarget(SerializedProperty property, long id, string field)
        {
            if (property == null || property.objectReferenceValue == null || LocalId(property.objectReferenceValue) != id)
                throw new InvalidOperationException("PvPSelector adapter binding " + field + " no longer targets its original object.");
        }

        private static long LocalId(UnityEngine.Object target)
        {
            string[] parts = GlobalObjectId.GetGlobalObjectIdSlow(target).ToString().Split('-');
            if (parts.Length < 3 || !long.TryParse(parts[parts.Length - 2], out long id))
                throw new InvalidOperationException("Could not resolve stable fileID for " + target.name + ".");
            return id;
        }
    }
}
