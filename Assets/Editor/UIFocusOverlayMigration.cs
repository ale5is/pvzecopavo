using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pavo.EditorAudit
{
    public static class UIFocusOverlayMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string MapPath = "AuditReports/UnityEditor/UIFocusOverlay-migration-map.csv";
        private const string SummaryPath = "AuditReports/UnityEditor/UIFocusOverlay-migration-summary.md";
        private const string BlockSpriteGuid = "46eff2bfa5ff457479bd977946ae1287";

        [MenuItem("Tools/PvZ/Migrate UI Focus Overlay")]
        public static void RunFromMenu()
        {
            Run();
        }

        public static void RunBatch()
        {
            try
            {
                Run();
                Debug.Log("UIFocusOverlayMigration: PASS");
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

            Directory.CreateDirectory("AuditReports/UnityEditor");
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject canvas = FindRoot(scene, "Canvas");
            UIManager uiManager = canvas.GetComponent<UIManager>();
            if (uiManager == null || canvas.GetComponents<UIManager>().Length != 1)
                throw new InvalidOperationException("Expected exactly one UIManager on Canvas.");

            string canvasId = GlobalObjectId.GetGlobalObjectIdSlow(canvas).ToString();
            string uiManagerId = GlobalObjectId.GetGlobalObjectIdSlow(uiManager).ToString();
            RequireLocalFileId(canvasId, 914, "Canvas");
            RequireLocalFileId(uiManagerId, 5764, "UIManager");

            SerializedObject managerSerialized = new SerializedObject(uiManager);
            SerializedProperty portProperty = managerSerialized.FindProperty("focusOverlayComponent");
            SerializedProperty legacyRootProperty = managerSerialized.FindProperty("UIBackground");
            SerializedProperty legacyImageProperty = managerSerialized.FindProperty("UIBackgroundImage");
            if (portProperty == null)
                throw new InvalidOperationException("UIManager focusOverlayComponent was not serialized.");

            UIFocusOverlayAdapter[] existingAdapters = canvas.GetComponents<UIFocusOverlayAdapter>();
            if (existingAdapters.Length > 1)
                throw new InvalidOperationException("Canvas has duplicate UIFocusOverlayAdapter components.");
            UIFocusOverlayAdapter adapter = existingAdapters.Length == 1
                ? existingAdapters[0]
                : canvas.AddComponent<UIFocusOverlayAdapter>();

            SerializedObject adapterSerialized = new SerializedObject(adapter);
            SerializedProperty rootProperty = adapterSerialized.FindProperty("overlayRoot");
            SerializedProperty imageProperty = adapterSerialized.FindProperty("overlayImage");
            if (rootProperty == null || imageProperty == null)
                throw new InvalidOperationException("UI focus overlay adapter fields were not serialized.");

            GameObject backPanel = legacyRootProperty != null
                ? legacyRootProperty.objectReferenceValue as GameObject
                : null;
            if (backPanel == null)
                backPanel = rootProperty.objectReferenceValue as GameObject;
            if (backPanel == null)
                throw new InvalidOperationException("The former UIBackground reference is missing.");

            Image backgroundImage = legacyImageProperty != null
                ? legacyImageProperty.objectReferenceValue as Image
                : null;
            if (backgroundImage == null)
                backgroundImage = imageProperty.objectReferenceValue as Image;

            if (backPanel.name != "BackPanel" || backPanel.transform.parent != canvas.transform)
                throw new InvalidOperationException("BackPanel ownership or hierarchy changed.");
            string backPanelId = GlobalObjectId.GetGlobalObjectIdSlow(backPanel).ToString();
            RequireLocalFileId(backPanelId, 1243, "BackPanel");

            RectTransform backPanelTransform = backPanel.GetComponent<RectTransform>();
            CanvasRenderer canvasRenderer = backPanel.GetComponent<CanvasRenderer>();
            Image backPanelImage = backPanel.GetComponent<Image>();
            if (backPanelTransform == null || canvasRenderer == null || backPanelImage == null)
                throw new InvalidOperationException("BackPanel RectTransform/CanvasRenderer/Image composition changed.");

            string transformId = GlobalObjectId.GetGlobalObjectIdSlow(backPanelTransform).ToString();
            string rendererId = GlobalObjectId.GetGlobalObjectIdSlow(canvasRenderer).ToString();
            string imageId = GlobalObjectId.GetGlobalObjectIdSlow(backPanelImage).ToString();
            RequireLocalFileId(transformId, 4676, "BackPanel RectTransform");
            RequireLocalFileId(rendererId, 3666, "BackPanel CanvasRenderer");
            RequireLocalFileId(imageId, 4677, "BackPanel Image");

            if (rootProperty.objectReferenceValue != null && rootProperty.objectReferenceValue != backPanel)
                throw new InvalidOperationException("Overlay adapter already owns a different BackPanel.");
            if (imageProperty.objectReferenceValue != null && imageProperty.objectReferenceValue != backgroundImage)
                throw new InvalidOperationException("Overlay adapter already owns a different Image reference.");
            if (portProperty.objectReferenceValue != null && portProperty.objectReferenceValue != adapter)
                throw new InvalidOperationException("UIManager already references a different overlay adapter.");

            rootProperty.objectReferenceValue = backPanel;
            imageProperty.objectReferenceValue = backgroundImage;
            adapterSerialized.ApplyModifiedPropertiesWithoutUndo();
            portProperty.objectReferenceValue = adapter;
            if (legacyRootProperty != null)
                legacyRootProperty.objectReferenceValue = null;
            if (legacyImageProperty != null)
                legacyImageProperty.objectReferenceValue = null;
            managerSerialized.ApplyModifiedPropertiesWithoutUndo();

            string adapterId = GlobalObjectId.GetGlobalObjectIdSlow(adapter).ToString();
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save level0 after assigning the UI focus overlay adapter.");

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            scene = SceneManager.GetActiveScene();
            canvas = FindRoot(scene, "Canvas");
            uiManager = canvas.GetComponent<UIManager>();
            adapter = canvas.GetComponent<UIFocusOverlayAdapter>();
            if (uiManager == null || adapter == null || canvas.GetComponents<UIFocusOverlayAdapter>().Length != 1)
                throw new InvalidOperationException("UI focus overlay adapter did not survive disk reload.");

            managerSerialized = new SerializedObject(uiManager);
            portProperty = managerSerialized.FindProperty("focusOverlayComponent");
            if (portProperty == null || portProperty.objectReferenceValue != adapter)
                throw new InvalidOperationException("UIManager does not reference the overlay adapter after reload.");
            if (managerSerialized.FindProperty("UIBackground") != null || managerSerialized.FindProperty("UIBackgroundImage") != null)
            {
                SerializedProperty oldRoot = managerSerialized.FindProperty("UIBackground");
                SerializedProperty oldImage = managerSerialized.FindProperty("UIBackgroundImage");
                if ((oldRoot != null && oldRoot.objectReferenceValue != null) ||
                    (oldImage != null && oldImage.objectReferenceValue != null))
                    throw new InvalidOperationException("Legacy UIManager overlay references were not cleared.");
            }

            adapterSerialized = new SerializedObject(adapter);
            rootProperty = adapterSerialized.FindProperty("overlayRoot");
            imageProperty = adapterSerialized.FindProperty("overlayImage");
            backPanel = rootProperty != null ? rootProperty.objectReferenceValue as GameObject : null;
            backgroundImage = imageProperty != null ? imageProperty.objectReferenceValue as Image : null;
            backPanelTransform = backPanel != null ? backPanel.GetComponent<RectTransform>() : null;
            canvasRenderer = backPanel != null ? backPanel.GetComponent<CanvasRenderer>() : null;
            backPanelImage = backPanel != null ? backPanel.GetComponent<Image>() : null;
            string spriteGuid = string.Empty;
            long spriteLocalId = 0;
            bool hasSpriteReference = backPanelImage != null &&
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(backPanelImage.sprite, out spriteGuid, out spriteLocalId);
            if (backPanel == null || backgroundImage != null || backPanel.activeSelf ||
                backPanel.transform.parent != canvas.transform ||
                backPanel.transform.GetSiblingIndex() != 0 ||
                backPanelTransform == null || canvasRenderer == null || backPanelImage == null ||
                backPanelTransform.localScale != new Vector3(0f, 1f, 1f) ||
                !Mathf.Approximately(backPanelImage.color.a, 0.4509804f) ||
                !backPanelImage.raycastTarget ||
                !hasSpriteReference ||
                spriteGuid != BlockSpriteGuid || spriteLocalId != 21300000L ||
                GlobalObjectId.GetGlobalObjectIdSlow(canvas).ToString() != canvasId ||
                GlobalObjectId.GetGlobalObjectIdSlow(uiManager).ToString() != uiManagerId ||
                GlobalObjectId.GetGlobalObjectIdSlow(adapter).ToString() != adapterId ||
                GlobalObjectId.GetGlobalObjectIdSlow(backPanel).ToString() != backPanelId ||
                GlobalObjectId.GetGlobalObjectIdSlow(backPanel.GetComponent<RectTransform>()).ToString() != transformId ||
                GlobalObjectId.GetGlobalObjectIdSlow(backPanel.GetComponent<CanvasRenderer>()).ToString() != rendererId ||
                GlobalObjectId.GetGlobalObjectIdSlow(backPanel.GetComponent<Image>()).ToString() != imageId)
                throw new InvalidOperationException("BackPanel state, sprite, ownership or GlobalObjectIds changed after reload.");

            WriteReports(canvasId, uiManagerId, adapterId, backPanelId, transformId, rendererId, imageId);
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

        private static void WriteReports(string canvasId, string uiManagerId, string adapterId,
            string backPanelId, string transformId, string rendererId, string imageId)
        {
            StringBuilder map = new StringBuilder();
            map.AppendLine("source_component,source_global_object_id,former_field,previous_target_global_object_id,new_owner,new_owner_global_object_id,new_field,port_contract");
            map.AppendLine(Csv("UIManager") + "," + Csv(uiManagerId) + "," + Csv("UIBackground") + "," + Csv(backPanelId) + "," + Csv("Canvas") + "," + Csv(adapterId) + "," + Csv("overlayRoot") + "," + Csv("IUIFocusOverlay"));
            map.AppendLine(Csv("UIManager") + "," + Csv(uiManagerId) + "," + Csv("UIBackgroundImage") + "," + Csv("null") + "," + Csv("Canvas") + "," + Csv(adapterId) + "," + Csv("overlayImage") + "," + Csv("IUIFocusOverlay"));
            File.WriteAllText(MapPath, map.ToString(), new UTF8Encoding(false));

            string summary =
                "# UI focus overlay migration\n\n" +
                "- Canvas identity preserved: `" + canvasId + "`\n" +
                "- UIManager identity preserved: `" + uiManagerId + "`\n" +
                "- New Canvas adapter identity: `" + adapterId + "`\n" +
                "- BackPanel GameObject identity preserved: `" + backPanelId + "`\n" +
                "- BackPanel RectTransform identity preserved: `" + transformId + "`\n" +
                "- BackPanel CanvasRenderer identity preserved: `" + rendererId + "`\n" +
                "- BackPanel Image identity preserved: `" + imageId + "`\n" +
                "- The former `UIBackgroundImage` binding was null and remains null on the adapter.\n" +
                "- BackPanel remains inactive, first in Canvas sibling order, with its original transform, sprite, alpha and raycast state.\n" +
                "- Scene save/reopen and all GlobalObjectId checks: PASS\n";
            File.WriteAllText(SummaryPath, summary, new UTF8Encoding(false));
        }

        private static string Csv(string value)
        {
            return "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
        }
    }
}
