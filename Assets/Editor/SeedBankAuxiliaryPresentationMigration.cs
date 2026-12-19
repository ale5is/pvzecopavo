using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Replaces SeedBank's direct singleton calls to ConveyorBelt/SlotMachine
    /// with an Inspector-wired presentation contract. Existing scene objects
    /// are not moved, recreated or visually modified.
    /// </summary>
    public static class SeedBankAuxiliaryPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/CameraPresentation.unity";
        private static readonly string SummaryPath = Path.GetFullPath(Path.Combine(
            Application.dataPath, "..", "AuditReports", "UnityEditor", "SeedBankAuxiliaryPresentation-migration-summary.md"));

        private sealed class TransformSnapshot
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public Vector3 Scale;
            public int SiblingIndex;
            public bool ActiveSelf;
        }

        public static void RunBatch()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = false;
            if (!scene.IsValid() || !scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                opened = true;
            }

            try
            {
                if (scene.isDirty)
                    throw new InvalidOperationException("level0 has unsaved changes; refusing to overwrite them during the migration.");

                GameObject mainCamera = FindRoot(scene, "Main Camera");
                GameObject seedBankObject = FindDirectChild(mainCamera.transform, "SeedBankOffline");
                GameObject conveyorObject = FindDirectChild(mainCamera.transform, "ConveyorBelt");
                GameObject slotMachineObject = FindDirectChild(mainCamera.transform, "SlotMachine");
                SeedBank seedBank = seedBankObject.GetComponent<SeedBank>();
                ConveyorBelt conveyorBelt = conveyorObject.GetComponent<ConveyorBelt>();
                SlotMachine slotMachine = slotMachineObject.GetComponent<SlotMachine>();
                if (seedBank == null || conveyorBelt == null || slotMachine == null)
                    throw new InvalidOperationException("Expected the existing SeedBankOffline, ConveyorBelt and SlotMachine components under Main Camera.");

                string mainCameraId = Id(mainCamera);
                string seedBankObjectId = Id(seedBankObject);
                string conveyorObjectId = Id(conveyorObject);
                string slotMachineObjectId = Id(slotMachineObject);
                string seedBankId = Id(seedBank);
                string conveyorId = Id(conveyorBelt);
                string slotMachineId = Id(slotMachine);
                TextMesh sunAmountText = FindTextMesh(seedBankObject.transform, "SunNumText");
                TextMesh moonAmountText = FindTextMesh(seedBankObject.transform, "zombieHalfSunBank/MoonNumText");
                string sunAmountTextId = Id(sunAmountText);
                string moonAmountTextId = Id(moonAmountText);
                TransformSnapshot seedBankTransform = Capture(seedBankObject.transform);
                TransformSnapshot conveyorTransform = Capture(conveyorObject.transform);
                TransformSnapshot slotTransform = Capture(slotMachineObject.transform);
                int objectCount = CountGameObjects(scene);
                int componentCount = CountComponents(scene);

                SeedBankAuxiliaryPresentationAdapter adapter = seedBankObject.GetComponent<SeedBankAuxiliaryPresentationAdapter>();
                bool addedAdapter = adapter == null;
                if (adapter == null)
                    adapter = Undo.AddComponent<SeedBankAuxiliaryPresentationAdapter>(seedBankObject);
                if (seedBankObject.GetComponents<SeedBankAuxiliaryPresentationAdapter>().Length != 1)
                    throw new InvalidOperationException("SeedBankOffline must have exactly one auxiliary presentation adapter.");
                string adapterId = Id(adapter);

                AssignReference(new SerializedObject(adapter), "conveyorBelt", conveyorBelt);
                AssignReference(new SerializedObject(adapter), "slotMachine", slotMachine);
                AssignReference(new SerializedObject(adapter), "sunNumText", sunAmountText);
                AssignReference(new SerializedObject(adapter), "moonNumText", moonAmountText);
                AssignReference(new SerializedObject(seedBank), "auxiliaryPresentationComponent", adapter);
                AssignReference(new SerializedObject(conveyorBelt), "seedBank", seedBank);
                AssignReference(new SerializedObject(slotMachine), "seedBank", seedBank);

                EditorUtility.SetDirty(adapter);
                EditorUtility.SetDirty(seedBank);
                EditorUtility.SetDirty(conveyorBelt);
                EditorUtility.SetDirty(slotMachine);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Could not save level0 after assigning the explicit presentation bindings.");

                if (opened)
                {
                    EditorSceneManager.CloseScene(scene, true);
                    scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                }

                ValidateSceneBindings(scene, mainCameraId, seedBankObjectId, conveyorObjectId, slotMachineObjectId,
                    seedBankId, conveyorId, slotMachineId, adapterId, sunAmountTextId, moonAmountTextId,
                    seedBankTransform, conveyorTransform, slotTransform,
                    objectCount, componentCount + (addedAdapter ? 1 : 0));
                ValidatePreviewDispatch();
                GameObject reloadedSeedBankObject = FindDirectChild(FindRoot(scene, "Main Camera").transform, "SeedBankOffline");
                WriteSummary(scene, reloadedSeedBankObject.GetComponent<SeedBankAuxiliaryPresentationAdapter>());
                Debug.Log("SeedBankAuxiliaryPresentationMigration: PASS (existing identities/transforms preserved; conveyor, slot-machine and resource-counter presentation bindings validated).");
            }
            finally
            {
                if (opened && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        public static void ValidateCurrentProject()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = false;
            if (!scene.IsValid() || !scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                opened = true;
            }

            try
            {
                ValidateSceneBindings(scene, null, null, null, null, null, null, null, null, null, null, null, null, null, -1, -1);
                ValidatePreviewDispatch();
                GameObject seedBankObject = FindDirectChild(FindRoot(scene, "Main Camera").transform, "SeedBankOffline");
                WriteSummary(scene, seedBankObject.GetComponent<SeedBankAuxiliaryPresentationAdapter>());
                Debug.Log("SeedBankAuxiliaryPresentation validation: PASS (scene ownership, serialized bindings and preview dispatch).");
            }
            finally
            {
                if (opened && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void ValidateSceneBindings(
            Scene scene,
            string expectedMainCameraId,
            string expectedSeedBankObjectId,
            string expectedConveyorObjectId,
            string expectedSlotObjectId,
            string expectedSeedBankId,
            string expectedConveyorId,
            string expectedSlotId,
            string expectedAdapterId,
            string expectedSunAmountTextId,
            string expectedMoonAmountTextId,
            TransformSnapshot expectedSeedBankTransform,
            TransformSnapshot expectedConveyorTransform,
            TransformSnapshot expectedSlotTransform,
            int expectedObjectCount,
            int expectedComponentCount)
        {
            GameObject mainCamera = FindRoot(scene, "Main Camera");
            GameObject seedBankObject = FindDirectChild(mainCamera.transform, "SeedBankOffline");
            GameObject conveyorObject = FindDirectChild(mainCamera.transform, "ConveyorBelt");
            GameObject slotObject = FindDirectChild(mainCamera.transform, "SlotMachine");
            SeedBank seedBank = seedBankObject.GetComponent<SeedBank>();
            ConveyorBelt conveyor = conveyorObject.GetComponent<ConveyorBelt>();
            SlotMachine slot = slotObject.GetComponent<SlotMachine>();
            SeedBankAuxiliaryPresentationAdapter adapter = seedBankObject.GetComponent<SeedBankAuxiliaryPresentationAdapter>();

            if (seedBank == null || conveyor == null || slot == null || adapter == null ||
                seedBankObject.GetComponents<SeedBankAuxiliaryPresentationAdapter>().Length != 1)
                throw new InvalidOperationException("The Main Camera battle-card subtree is missing a unique adapter or one of its existing components.");
            if (!(adapter is ISeedBankCardSelectionPresentation))
                throw new InvalidOperationException("The existing SeedBank adapter does not expose card-selection animation presentation.");
            if (seedBank.transform.parent != mainCamera.transform || conveyor.transform.parent != mainCamera.transform || slot.transform.parent != mainCamera.transform)
                throw new InvalidOperationException("The migration must not reparent the existing camera-owned card systems.");

            RequireReference(new SerializedObject(seedBank), "auxiliaryPresentationComponent", adapter);
            RequireReference(new SerializedObject(adapter), "conveyorBelt", conveyor);
            RequireReference(new SerializedObject(adapter), "slotMachine", slot);
            TextMesh sunAmountText = FindTextMesh(seedBankObject.transform, "SunNumText");
            TextMesh moonAmountText = FindTextMesh(seedBankObject.transform, "zombieHalfSunBank/MoonNumText");
            RequireReference(new SerializedObject(adapter), "sunNumText", sunAmountText);
            RequireReference(new SerializedObject(adapter), "moonNumText", moonAmountText);
            if (new SerializedObject(seedBank).FindProperty("sunNumText") != null ||
                new SerializedObject(seedBank).FindProperty("moonNumText") != null)
                throw new InvalidOperationException("SeedBank still owns serialized resource-counter presentation fields.");
            RequireReference(new SerializedObject(conveyor), "seedBank", seedBank);
            RequireReference(new SerializedObject(slot), "seedBank", seedBank);

            if (expectedMainCameraId != null && Id(mainCamera) != expectedMainCameraId) throw new InvalidOperationException("Main Camera identity changed.");
            if (expectedSeedBankObjectId != null && Id(seedBankObject) != expectedSeedBankObjectId) throw new InvalidOperationException("SeedBankOffline GameObject identity changed.");
            if (expectedConveyorObjectId != null && Id(conveyorObject) != expectedConveyorObjectId) throw new InvalidOperationException("ConveyorBelt GameObject identity changed.");
            if (expectedSlotObjectId != null && Id(slotObject) != expectedSlotObjectId) throw new InvalidOperationException("SlotMachine GameObject identity changed.");
            if (expectedSeedBankId != null && Id(seedBank) != expectedSeedBankId) throw new InvalidOperationException("SeedBank component identity changed.");
            if (expectedConveyorId != null && Id(conveyor) != expectedConveyorId) throw new InvalidOperationException("ConveyorBelt component identity changed.");
            if (expectedSlotId != null && Id(slot) != expectedSlotId) throw new InvalidOperationException("SlotMachine component identity changed.");
            if (expectedAdapterId != null && Id(adapter) != expectedAdapterId) throw new InvalidOperationException("SeedBank auxiliary adapter identity changed after save/reopen.");
            if (expectedSunAmountTextId != null && Id(sunAmountText) != expectedSunAmountTextId) throw new InvalidOperationException("Sun counter TextMesh identity changed after save/reopen.");
            if (expectedMoonAmountTextId != null && Id(moonAmountText) != expectedMoonAmountTextId) throw new InvalidOperationException("Moon counter TextMesh identity changed after save/reopen.");

            if (expectedSeedBankTransform != null) ValidateTransform(seedBankObject.transform, expectedSeedBankTransform, "SeedBankOffline");
            if (expectedConveyorTransform != null) ValidateTransform(conveyorObject.transform, expectedConveyorTransform, "ConveyorBelt");
            if (expectedSlotTransform != null) ValidateTransform(slotObject.transform, expectedSlotTransform, "SlotMachine");
            if (expectedObjectCount >= 0 && CountGameObjects(scene) != expectedObjectCount)
                throw new InvalidOperationException("GameObject count changed during the adapter migration.");
            if (expectedComponentCount >= 0 && CountComponents(scene) != expectedComponentCount)
                throw new InvalidOperationException("Component count changed by more than the one intended adapter.");
        }

        private static void ValidatePreviewDispatch()
        {
            Scene preview = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject conveyorObject = new GameObject("Conveyor Preview");
                GameObject slotObject = new GameObject("SlotMachine Preview");
                GameObject adapterObject = new GameObject("SeedBank Auxiliary Presentation Preview");
                GameObject cardObject = new GameObject("Belt Card Preview");
                GameObject sunTextObject = new GameObject("Sun Counter Preview");
                GameObject moonTextObject = new GameObject("Moon Counter Preview");
                SceneManager.MoveGameObjectToScene(conveyorObject, preview);
                SceneManager.MoveGameObjectToScene(slotObject, preview);
                SceneManager.MoveGameObjectToScene(adapterObject, preview);
                SceneManager.MoveGameObjectToScene(cardObject, preview);
                SceneManager.MoveGameObjectToScene(sunTextObject, preview);
                SceneManager.MoveGameObjectToScene(moonTextObject, preview);

                ConveyorBelt conveyor = conveyorObject.AddComponent<ConveyorBelt>();
                SlotMachine slot = slotObject.AddComponent<SlotMachine>();
                PlantCard card = cardObject.AddComponent<PlantCard>();
                SeedBankAuxiliaryPresentationAdapter adapter = adapterObject.AddComponent<SeedBankAuxiliaryPresentationAdapter>();
                TextMesh sunText = sunTextObject.AddComponent<TextMesh>();
                TextMesh moonText = moonTextObject.AddComponent<TextMesh>();
                SerializedObject serialized = new SerializedObject(adapter);
                serialized.FindProperty("conveyorBelt").objectReferenceValue = conveyor;
                serialized.FindProperty("slotMachine").objectReferenceValue = slot;
                serialized.FindProperty("sunNumText").objectReferenceValue = sunText;
                serialized.FindProperty("moonNumText").objectReferenceValue = moonText;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                if (!adapter.HasConveyorBelt || !adapter.HasSlotMachine || !adapter.AddConveyorCard(card))
                    throw new InvalidOperationException("Preview adapter did not expose its wired presentation components.");
                if (conveyor.BeltCards.Count != 1 || card.transform.parent != conveyor.transform)
                    throw new InvalidOperationException("Preview adapter did not route card insertion to the existing conveyor behavior.");
                adapter.RemoveConveyorCard(card);
                if (conveyor.BeltCards.Count != 0)
                    throw new InvalidOperationException("Preview adapter did not route card removal to the conveyor.");
                conveyor.BeltCards.Add(card.transform);
                adapter.ClearConveyorCards();
                if (conveyor.BeltCards.Count != 0)
                    throw new InvalidOperationException("Preview adapter did not clear the conveyor's existing card collection.");
                adapter.StartConveyorMove();
                adapter.StartConveyorMoveBack(false);
                ISeedBankResourcePresentation resourcePresentation = adapter;
                resourcePresentation.SetSunAmount("125");
                resourcePresentation.SetMoonAmount("75");
                if (sunText.text != "125" || moonText.text != "75")
                    throw new InvalidOperationException("Preview adapter did not route resource updates to the original TextMesh presentation contract.");

                ISeedBankCardSelectionPresentation selectionPresentation = adapter;
                selectionPresentation.PlayChooseAnimation(null, null, false);
                selectionPresentation.PlayClearChooseAnimation(null, null, false);
                ValidateRemoteCardAnimationInitialization(preview);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        private static void ValidateRemoteCardAnimationInitialization(Scene preview)
        {
            SeedBank previousSeedBank = SeedBank.Instance;
            SeedChooser previousSeedChooser = SeedChooser.Instance;
            GameObject bankObject = null;
            GameObject chooserObject = null;
            GameObject cardInfoObject = null;
            GameObject animationObject = null;

            try
            {
                bankObject = new GameObject("Remote Card Animation SeedBank Preview");
                chooserObject = new GameObject("Remote Card Animation SeedChooser Preview");
                cardInfoObject = new GameObject("Remote Card Animation Card Info Preview");
                animationObject = new GameObject("Remote Card Animation Preview", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                SceneManager.MoveGameObjectToScene(bankObject, preview);
                SceneManager.MoveGameObjectToScene(chooserObject, preview);
                SceneManager.MoveGameObjectToScene(cardInfoObject, preview);
                SceneManager.MoveGameObjectToScene(animationObject, preview);

                SeedBank bank = bankObject.AddComponent<SeedBank>();
                SeedBankAuxiliaryPresentationAdapter bankAdapter =
                    bankObject.AddComponent<SeedBankAuxiliaryPresentationAdapter>();
                chooserObject.AddComponent<ChooserPanelViewAdapter>();
                SeedChooser chooser = chooserObject.AddComponent<SeedChooser>();
                cardInfoObject.AddComponent<UIPlantCardNCViewAdapter>();
                UIPlantCardNC cardInfo = cardInfoObject.AddComponent<UIPlantCardNC>();
                UIPlantCardAnimation animation = animationObject.AddComponent<UIPlantCardAnimation>();
                animation.image = animationObject.GetComponent<Image>();
                FieldInfo activeAnimationsField = typeof(SeedBankAuxiliaryPresentationAdapter).GetField(
                    "activeCardAnimations", BindingFlags.Instance | BindingFlags.NonPublic);
                IList<UIPlantCardAnimation> activeAnimations = activeAnimationsField != null
                    ? activeAnimationsField.GetValue(bankAdapter) as IList<UIPlantCardAnimation>
                    : null;
                if (activeAnimations == null)
                    throw new InvalidOperationException("Card animation adapter registry is missing.");
                cardInfo.NeedNum = 42;
                chooser.ForGetSizeNc = cardInfo;
                SeedBank.Instance = bank;
                SeedChooser.Instance = chooser;
                SerializedObject serializedBank = new SerializedObject(bank);
                serializedBank.FindProperty("auxiliaryPresentationComponent").objectReferenceValue = bankAdapter;
                serializedBank.ApplyModifiedPropertiesWithoutUndo();

                // OnlineSeedBank deliberately supplies no local PlantCard target.
                animation.CreateInit(Vector2.one, cardInfo, null, bankAdapter);
                if (!activeAnimations.Contains(animation) || animation.NeedSun != 42)
                    throw new InvalidOperationException("Remote card animation initialization rejected a null local PlantCard target.");

                bank.RegisterCardAnimation(animation);
                if (bank.uICardAnims.Count != 1)
                    throw new InvalidOperationException("Card animation registration was not idempotent.");

                bank.UnregisterCardAnimation(animation);
                if (bank.uICardAnims.Count != 0)
                    throw new InvalidOperationException("Card animation unregistration did not update the compatibility list.");

                bank.uICardAnims.Add(null);
                bank.ClearCardAnimations();
                if (bank.uICardAnims.Count != 0 || activeAnimations.Count != 0)
                    throw new InvalidOperationException("Card animation teardown did not remove active and null/stale registry entries.");
            }
            finally
            {
                if (bankObject != null)
                {
                    SeedBank bank = bankObject.GetComponent<SeedBank>();
                    UIPlantCardAnimation animation = animationObject != null
                        ? animationObject.GetComponent<UIPlantCardAnimation>()
                        : null;
                    if (bank != null && bank.uICardAnims != null && animation != null)
                        bank.uICardAnims.Remove(animation);
                }

                SeedBank.Instance = previousSeedBank;
                SeedChooser.Instance = previousSeedChooser;
                if (animationObject != null) UnityEngine.Object.DestroyImmediate(animationObject);
                if (cardInfoObject != null) UnityEngine.Object.DestroyImmediate(cardInfoObject);
                if (chooserObject != null) UnityEngine.Object.DestroyImmediate(chooserObject);
                if (bankObject != null) UnityEngine.Object.DestroyImmediate(bankObject);
            }
        }

        private static void WriteSummary(Scene scene, SeedBankAuxiliaryPresentationAdapter adapter)
        {
            if (adapter == null)
                throw new InvalidOperationException("Cannot write the battle-card migration report without the scene adapter.");

            Directory.CreateDirectory(Path.GetDirectoryName(SummaryPath));
            StringBuilder summary = new StringBuilder();
            summary.AppendLine("# SeedBank auxiliary presentation extraction");
            summary.AppendLine();
            summary.AppendLine("- `SeedBank` now depends on `ISeedBankAuxiliaryPresentation` instead of calling `ConveyorBelt.Instance` or `SlotMachine.Instance`.");
            summary.AppendLine("- `SeedBankAuxiliaryPresentationAdapter` is attached to the existing `Main Camera/SeedBankOffline` object and serializes the existing ConveyorBelt and SlotMachine components.");
            summary.AppendLine("- ConveyorBelt and SlotMachine now serialize their existing SeedBank dependency instead of looking it up through `SeedBank.Instance`.");
            summary.AppendLine("- No GameObjects were created, deleted or reparented. Existing Transform values, sibling indices and GlobalObjectIds were checked across the migration.");
            summary.AppendLine("- Preview integration exercised conveyor card add/remove/clear and safe move dispatch.");
            summary.AppendLine("- Sun/Moon counter TextMesh components retain their original GlobalObjectIds and are now owned by the adapter through `ISeedBankResourcePresentation`; SeedBank keeps compatible `UpdateSunNum`/`UpdateMoonNum` facades.");
            summary.AppendLine("- Scene: `" + ScenePath + "`; adapter GlobalObjectId: `" + Id(adapter) + "`.");
            File.WriteAllText(SummaryPath, summary.ToString(), new UTF8Encoding(false));
        }

        private static void AssignReference(SerializedObject serialized, string propertyName, UnityEngine.Object target)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
                throw new InvalidOperationException("Serialized binding is missing: " + propertyName);
            if (property.objectReferenceValue != null && property.objectReferenceValue != target)
                throw new InvalidOperationException("Refusing to overwrite an existing " + propertyName + " binding.");
            if (property.objectReferenceValue == target)
                return;
            property.objectReferenceValue = target;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(serialized.targetObject);
        }

        private static void RequireReference(SerializedObject serialized, string propertyName, UnityEngine.Object expected)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || property.objectReferenceValue != expected)
                throw new InvalidOperationException("Serialized binding mismatch: " + serialized.targetObject.GetType().Name + "." + propertyName);
        }

        private static TransformSnapshot Capture(Transform transform)
        {
            return new TransformSnapshot
            {
                Position = transform.localPosition,
                Rotation = transform.localRotation,
                Scale = transform.localScale,
                SiblingIndex = transform.GetSiblingIndex(),
                ActiveSelf = transform.gameObject.activeSelf
            };
        }

        private static void ValidateTransform(Transform transform, TransformSnapshot expected, string name)
        {
            if (Vector3.Distance(transform.localPosition, expected.Position) > 0.00001f ||
                Quaternion.Angle(transform.localRotation, expected.Rotation) > 0.0001f ||
                Vector3.Distance(transform.localScale, expected.Scale) > 0.00001f ||
                transform.GetSiblingIndex() != expected.SiblingIndex ||
                transform.gameObject.activeSelf != expected.ActiveSelf)
                throw new InvalidOperationException(name + " Transform, sibling order or active state changed.");
        }

        private static int CountGameObjects(Scene scene)
        {
            int count = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                count += roots[i].GetComponentsInChildren<Transform>(true).Length;
            return count;
        }

        private static int CountComponents(Scene scene)
        {
            int count = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                count += roots[i].GetComponentsInChildren<Component>(true).Length;
            return count;
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                if (roots[i].name == name)
                    return roots[i];
            throw new InvalidOperationException("Scene root not found: " + name);
        }

        private static GameObject FindDirectChild(Transform parent, string name)
        {
            GameObject found = null;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name != name)
                    continue;
                if (found != null)
                    throw new InvalidOperationException("Duplicate direct child under " + parent.name + ": " + name);
                found = child.gameObject;
            }
            if (found == null)
                throw new InvalidOperationException("Direct child not found under " + parent.name + ": " + name);
            return found;
        }

        private static TextMesh FindTextMesh(Transform root, string relativePath)
        {
            Transform target = root.Find(relativePath);
            TextMesh textMesh = target != null ? target.GetComponent<TextMesh>() : null;
            if (textMesh == null)
                throw new InvalidOperationException("Expected existing TextMesh at SeedBank path: " + relativePath);
            return textMesh;
        }

        private static string Id(UnityEngine.Object target)
        {
            return GlobalObjectId.GetGlobalObjectIdSlow(target).ToString();
        }
    }
}
