using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Verifies that profile-selection UI is owned by Canvas rather than the
    /// persistent GameManager object, while preserving component and listener IDs.
    /// </summary>
    public static class GameManagerChooseSavePresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string BootScenePath = "Assets/Scenes/Boot.unity";

        public static void ValidateCurrentProject()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool closeAfterValidation = false;
            if (!scene.IsValid() || !scene.isLoaded)
            {
                bool hasOtherLoadedScene = false;
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    Scene loaded = SceneManager.GetSceneAt(i);
                    if (loaded.IsValid() && loaded.isLoaded && loaded.path != ScenePath)
                    {
                        hasOtherLoadedScene = true;
                        break;
                    }
                }

                scene = EditorSceneManager.OpenScene(
                    ScenePath,
                    hasOtherLoadedScene ? OpenSceneMode.Additive : OpenSceneMode.Single);
                closeAfterValidation = hasOtherLoadedScene;
            }
            Scene bootScene = SceneManager.GetSceneByPath(BootScenePath);
            bool closeBootAfterValidation = false;
            if (!bootScene.IsValid() || !bootScene.isLoaded)
            {
                bootScene = EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Additive);
                closeBootAfterValidation = true;
            }
            try
            {
                GameObject gameManagerRoot = FindRoot(bootScene, "GameManager");
                GameObject canvasRoot = FindRoot(scene, "Canvas");
                GameObject chooseSavePanel = FindRootChild(canvasRoot, "ChooseSaveUI");
                GameManager gameManager = gameManagerRoot.GetComponent<GameManager>();
                ChooseSave chooseSave = canvasRoot.GetComponent<ChooseSave>();
                ChooseSavePresentationAdapter chooseSavePresentation = canvasRoot.GetComponent<ChooseSavePresentationAdapter>();

                if (gameManager == null || chooseSave == null || chooseSavePresentation == null ||
                    gameManagerRoot.GetComponents<ChooseSave>().Length != 0 ||
                    scene.GetRootGameObjects().Any(root => root.name == "GameManager") ||
                    canvasRoot.GetComponents<ChooseSave>().Length != 1 ||
                    scene.GetRootGameObjects()
                        .SelectMany(root => root.GetComponentsInChildren<ChooseSave>(true))
                        .Count() != 1)
                {
                    throw new InvalidOperationException("ChooseSave must exist exactly once on the always-active Canvas root, not on GameManager.");
                }

                SerializedObject chooseSerialized = new SerializedObject(chooseSavePresentation);
                RequireReference(chooseSerialized, "content", 1075, "ChooseSavePresentation.Content");
                RequireReference(chooseSerialized, "addUser", 5290, "ChooseSavePresentation.AddUser");
                RequireReference(chooseSerialized, "editUser", 5904, "ChooseSavePresentation.EditUser");
                RequireReference(chooseSerialized, "showCanvas", 383, "ChooseSavePresentation.ShowCanvas");

                SerializedProperty saveOption = chooseSerialized.FindProperty("saveOptionPrefab");
                if (saveOption == null || saveOption.objectReferenceValue == null ||
                    AssetDatabase.GetAssetPath(saveOption.objectReferenceValue) != "Assets/GameObject/SaveOption.prefab")
                {
                    throw new InvalidOperationException("ChooseSave.SaveOption prefab reference changed.");
                }

                if (chooseSavePresentation.gameObject != canvasRoot ||
                    chooseSerialized.FindProperty("showCanvas").objectReferenceValue != chooseSavePanel ||
                    !chooseSavePanel.transform.IsChildOf(canvasRoot.transform) ||
                    !canvasRoot.activeSelf || !chooseSave.gameObject.activeSelf ||
                    !(chooseSave is IProfileSelectionPresentation))
                {
                    throw new InvalidOperationException("ChooseSave presentation ownership, visibility bootstrap or interface contract is invalid.");
                }

                RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(gameManager).ToString(), 1776070181, "GameManager");
                RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(chooseSave).ToString(), 1776070183, "ChooseSave");
                RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(canvasRoot).ToString(), 914, "Canvas");
                RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(chooseSavePanel).ToString(), 383, "ChooseSaveUI");

                Dictionary<string, int> expectedListeners = new Dictionary<string, int>
                {
                    { "ShowAddUser", 1 },
                    { "ShowEditUser", 1 },
                    { "Confirm", 1 },
                    { "Cancel", 1 },
                };
                Button[] buttons = canvasRoot.GetComponentsInChildren<Button>(true);
                for (int buttonIndex = 0; buttonIndex < buttons.Length; buttonIndex++)
                {
                    Button button = buttons[buttonIndex];
                    for (int callIndex = 0; callIndex < button.onClick.GetPersistentEventCount(); callIndex++)
                    {
                        if (button.onClick.GetPersistentTarget(callIndex) != chooseSave)
                            continue;

                        string method = button.onClick.GetPersistentMethodName(callIndex);
                        if (!expectedListeners.ContainsKey(method))
                            throw new InvalidOperationException("Unexpected persistent ChooseSave listener: " + method);

                        expectedListeners[method]--;
                    }
                }

                foreach (KeyValuePair<string, int> listener in expectedListeners)
                {
                    if (listener.Value != 0)
                        throw new InvalidOperationException("ChooseSave persistent listener count changed for " + listener.Key + ".");
                }

                if (expectedListeners.Values.Sum() != 0)
                    throw new InvalidOperationException("ChooseSave persistent UnityEvent listeners are incomplete.");

                Debug.Log("GameManager ChooseSave presentation ownership: PASS");
            }
            finally
            {
                if (closeAfterValidation && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
                if (closeBootAfterValidation && bootScene.IsValid() && bootScene.isLoaded)
                    EditorSceneManager.CloseScene(bootScene, true);
            }
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == name)
                    return roots[i];
            }

            throw new InvalidOperationException("Missing scene root: " + name);
        }

        private static GameObject FindRootChild(GameObject root, string name)
        {
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].name == name)
                    return children[i].gameObject;
            }

            throw new InvalidOperationException("Missing Canvas child: " + name);
        }

        private static void RequireReference(SerializedObject serializedObject, string propertyName, long localFileId, string label)
        {
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property == null || property.objectReferenceValue == null)
                throw new InvalidOperationException(label + " reference is missing.");

            RequireLocalFileId(
                GlobalObjectId.GetGlobalObjectIdSlow(property.objectReferenceValue).ToString(),
                localFileId,
                label);
        }

        private static void RequireLocalFileId(string globalObjectId, long expected, string label)
        {
            string suffix = "-" + expected + "-0";
            if (string.IsNullOrEmpty(globalObjectId) || !globalObjectId.EndsWith(suffix, StringComparison.Ordinal))
                throw new InvalidOperationException(label + " GlobalObjectId changed: " + globalObjectId);
        }
    }
}
