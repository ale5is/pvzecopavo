using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    public static class NormalSpriteCatalogMigration
    {
        private const string ScenePath = "Assets/Scenes/level0.unity";
        private const string CatalogDirectory = "Assets/Data";
        private const string CatalogPath = CatalogDirectory + "/NormalSpriteCatalog.asset";
        private const string ReportDirectory = "AuditReports/UnityEditor";
        private const string MapPath = ReportDirectory + "/NormalSpriteCatalog-migration-map.csv";
        private const string SummaryPath = ReportDirectory + "/NormalSpriteCatalog-migration-summary.md";
        private const long ExpectedComponentFileId = 5457;

        private static readonly string[] FieldNames =
        {
            "SpriteDisplay", "CheckBox", "CheckBox2", "CheckBoxYes", "CheckBoxYes2", "CheckBoxNo",
            "YardDay", "YardNight", "SwampDay", "SwampNight", "CustomYard", "YardMiniGame",
            "Almanac", "Store", "Shovel", "MoneyBag", "Trophy", "ZombieNote", "Taco",
            "NoWeather", "Clear", "SmallRain", "MidRain", "BigRain", "ThunderRain", "SmallSnow",
            "MidSnow", "BigSnow", "SmallHail", "MidHail", "BigHail", "Wind", "RainCool",
            "SunTypeIncrease", "MoonTypeIncrease", "ZombieHotRestless", "PlantButter", "SeaweedSprites"
        };

        private sealed class ReferenceRecord
        {
            public string PropertyPath;
            public string TargetName;
            public string TargetType;
            public string TargetGuid;
            public string TargetLocalFileId;
            public string TargetAssetPath;
        }

        [MenuItem("Tools/PvZ/Migrate NormalSprite to ScriptableObject Catalog")]
        public static void RunFromMenu()
        {
            Run();
        }

        public static void RunBatch()
        {
            try
            {
                Run();
                Debug.Log("NormalSpriteCatalogMigration: PASS");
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
                throw new FileNotFoundException("NormalSprite source scene is missing.", ScenePath);

            Directory.CreateDirectory(CatalogDirectory);
            Directory.CreateDirectory(ReportDirectory);
            AssetDatabase.Refresh();

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            NormalSprite source = FindSource(scene);
            string sourceGlobalId = GlobalObjectId.GetGlobalObjectIdSlow(source).ToString();
            string sourceLocalFileId = GetLocalFileId(sourceGlobalId);
            if (sourceLocalFileId != ExpectedComponentFileId.ToString())
                throw new InvalidOperationException("NormalSprite component identity changed: " + sourceGlobalId);

            NormalSpriteCatalog catalog = AssetDatabase.LoadAssetAtPath<NormalSpriteCatalog>(CatalogPath);
            List<ReferenceRecord> expected;

            if (catalog == null)
            {
                if (source.Catalog != null)
                    throw new InvalidOperationException("NormalSprite already references a catalog at a different path.");

                expected = CaptureReferences(new SerializedObject(source), "source");
                if (expected.Count != 75)
                    throw new InvalidOperationException("Expected 75 non-null legacy references, found " + expected.Count + ".");

                catalog = ScriptableObject.CreateInstance<NormalSpriteCatalog>();
                CopyFields(source, catalog);
                AssetDatabase.CreateAsset(catalog, CatalogPath);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();

                SerializedObject sourceObject = new SerializedObject(source);
                SerializedProperty catalogProperty = sourceObject.FindProperty("catalog");
                if (catalogProperty == null || catalogProperty.propertyType != SerializedPropertyType.ObjectReference)
                    throw new InvalidOperationException("NormalSprite.catalog serialized field was not found.");
                catalogProperty.objectReferenceValue = catalog;
                sourceObject.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(source);

                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException("Unity could not save level0 after assigning NormalSpriteCatalog.");
                AssetDatabase.SaveAssets();
            }
            else
            {
                if (source.Catalog != catalog)
                    throw new InvalidOperationException("Catalog asset exists but the source component is not assigned to it; refusing to overwrite either side.");
                expected = CaptureReferences(new SerializedObject(catalog), "catalog");
            }

            string catalogGuid = AssetDatabase.AssetPathToGUID(CatalogPath);
            if (string.IsNullOrEmpty(catalogGuid))
                throw new InvalidOperationException("Catalog asset has no GUID after save.");

            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            NormalSprite reloadedSource = FindSource(SceneManager.GetActiveScene());
            if (reloadedSource.Catalog == null || AssetDatabase.GetAssetPath(reloadedSource.Catalog) != CatalogPath)
                throw new InvalidOperationException("Catalog reference did not survive scene disk reload.");

            NormalSpriteCatalog reloadedCatalog = AssetDatabase.LoadAssetAtPath<NormalSpriteCatalog>(CatalogPath);
            List<ReferenceRecord> actual = CaptureReferences(new SerializedObject(reloadedCatalog), "catalog");
            VerifyReferenceRecords(expected, actual);
            VerifyFacadeValues(reloadedSource, reloadedCatalog);

            string reloadedGlobalId = GlobalObjectId.GetGlobalObjectIdSlow(reloadedSource).ToString();
            if (reloadedGlobalId != sourceGlobalId)
                throw new InvalidOperationException("NormalSprite component GlobalObjectId changed across catalog migration.");

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene()))
                throw new IOException("Unity could not save the facade-only NormalSprite component serialization.");
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            reloadedSource = FindSource(SceneManager.GetActiveScene());
            reloadedCatalog = AssetDatabase.LoadAssetAtPath<NormalSpriteCatalog>(CatalogPath);
            if (reloadedSource.Catalog != reloadedCatalog)
                throw new InvalidOperationException("Catalog reference did not survive the facade-only scene save/reload.");
            VerifyFacadeValues(reloadedSource, reloadedCatalog);
            VerifyLegacyFieldsRemoved(reloadedSource);
            if (GlobalObjectId.GetGlobalObjectIdSlow(reloadedSource).ToString() != sourceGlobalId)
                throw new InvalidOperationException("NormalSprite component GlobalObjectId changed after facade-only scene save.");

            string catalogLocalFileId;
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(reloadedCatalog, out string actualCatalogGuid, out long catalogLocalId))
                throw new InvalidOperationException("Could not obtain catalog GUID/local fileID.");
            catalogLocalFileId = catalogLocalId.ToString();
            if (actualCatalogGuid != catalogGuid)
                throw new InvalidOperationException("Catalog GUID changed during disk reload.");

            WriteMap(expected, sourceGlobalId, catalogGuid, catalogLocalFileId);
            WriteSummary(expected, sourceGlobalId, catalogGuid, catalogLocalFileId);
            Debug.Log("NormalSpriteCatalogMigration verified " + actual.Count + " references; component=" + sourceGlobalId + "; catalog=" + catalogGuid + "/" + catalogLocalFileId);
        }

        private static void VerifyFacadeValues(NormalSprite source, NormalSpriteCatalog catalog)
        {
            foreach (string fieldName in FieldNames)
            {
                PropertyInfo property = typeof(NormalSprite).GetProperty(fieldName, BindingFlags.Instance | BindingFlags.Public);
                FieldInfo field = typeof(NormalSpriteCatalog).GetField(fieldName, BindingFlags.Instance | BindingFlags.Public);
                if (property == null || property.CanWrite || field == null)
                    throw new InvalidOperationException("Expected read-only facade property and catalog field: " + fieldName);
                object facadeValue = property.GetValue(source, null);
                object catalogValue = field.GetValue(catalog);
                if (!ReferenceEquals(facadeValue, catalogValue))
                    throw new InvalidOperationException("Facade does not expose the assigned catalog value: " + fieldName);
            }
        }

        private static void VerifyLegacyFieldsRemoved(NormalSprite source)
        {
            SerializedObject serializedSource = new SerializedObject(source);
            foreach (string fieldName in FieldNames)
            {
                if (serializedSource.FindProperty(fieldName) != null)
                    throw new InvalidOperationException("Legacy duplicate serialized field remains on NormalSprite: " + fieldName);
            }
            if (serializedSource.FindProperty("catalog") == null)
                throw new InvalidOperationException("NormalSprite.catalog is not serialized after migration.");
        }

        private static NormalSprite FindSource(Scene scene)
        {
            if (!scene.IsValid() || scene.path != ScenePath)
                throw new InvalidOperationException("Expected active scene " + ScenePath + ".");

            GameObject managers = GameObject.Find("Managers");
            if (managers == null || managers.scene != scene)
                throw new InvalidOperationException("Managers root was not found in level0.");

            NormalSprite[] components = managers.GetComponents<NormalSprite>();
            if (components.Length != 1)
                throw new InvalidOperationException("Expected exactly one NormalSprite component on Managers.");
            return components[0];
        }

        private static void CopyFields(NormalSprite source, NormalSpriteCatalog destination)
        {
            SerializedObject sourceObject = new SerializedObject(source);
            SerializedObject destinationObject = new SerializedObject(destination);
            sourceObject.Update();
            destinationObject.Update();

            foreach (string fieldName in FieldNames)
            {
                SerializedProperty sourceProperty = sourceObject.FindProperty(fieldName);
                SerializedProperty destinationProperty = destinationObject.FindProperty(fieldName);
                if (sourceProperty == null || destinationProperty == null)
                    throw new InvalidOperationException("Serialized catalog field missing: " + fieldName);

                if (sourceProperty.isArray)
                {
                    if (!destinationProperty.isArray)
                        throw new InvalidOperationException("Array field type mismatch: " + fieldName);
                    destinationProperty.arraySize = sourceProperty.arraySize;
                    for (int index = 0; index < sourceProperty.arraySize; index++)
                    {
                        UnityEngine.Object reference = sourceProperty.GetArrayElementAtIndex(index).objectReferenceValue;
                        if (reference == null)
                            throw new InvalidOperationException(fieldName + " contains a null element at index " + index);
                        destinationProperty.GetArrayElementAtIndex(index).objectReferenceValue = reference;
                    }
                }
                else
                {
                    if (sourceProperty.propertyType != SerializedPropertyType.ObjectReference ||
                        destinationProperty.propertyType != SerializedPropertyType.ObjectReference)
                        throw new InvalidOperationException("Expected object reference field: " + fieldName);
                    if (sourceProperty.objectReferenceValue == null)
                        throw new InvalidOperationException(fieldName + " is null on the legacy component.");
                    destinationProperty.objectReferenceValue = sourceProperty.objectReferenceValue;
                }
            }

            destinationObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static List<ReferenceRecord> CaptureReferences(SerializedObject serializedObject, string owner)
        {
            serializedObject.Update();
            List<ReferenceRecord> records = new List<ReferenceRecord>();
            foreach (string fieldName in FieldNames)
            {
                SerializedProperty property = serializedObject.FindProperty(fieldName);
                if (property == null)
                    throw new InvalidOperationException(owner + " is missing serialized field " + fieldName);

                if (property.isArray)
                {
                    for (int index = 0; index < property.arraySize; index++)
                        records.Add(CreateRecord(property.GetArrayElementAtIndex(index), fieldName + ".Array.data[" + index + "]"));
                }
                else
                {
                    records.Add(CreateRecord(property, fieldName));
                }
            }
            return records;
        }

        private static ReferenceRecord CreateRecord(SerializedProperty property, string propertyPath)
        {
            UnityEngine.Object reference = property.objectReferenceValue;
            if (reference == null)
                throw new InvalidOperationException("Null asset reference at " + propertyPath);
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(reference, out string guid, out long localId))
                throw new InvalidOperationException("Could not resolve GUID/local fileID at " + propertyPath);

            return new ReferenceRecord
            {
                PropertyPath = propertyPath,
                TargetName = reference.name,
                TargetType = reference.GetType().FullName,
                TargetGuid = guid,
                TargetLocalFileId = localId.ToString(),
                TargetAssetPath = AssetDatabase.GetAssetPath(reference)
            };
        }

        private static void VerifyReferenceRecords(List<ReferenceRecord> expected, List<ReferenceRecord> actual)
        {
            if (expected.Count != 75 || actual.Count != expected.Count)
                throw new InvalidOperationException("Expected 75 catalog references before and after reload; found " + expected.Count + "/" + actual.Count + ".");

            Dictionary<string, ReferenceRecord> actualByPath = new Dictionary<string, ReferenceRecord>();
            foreach (ReferenceRecord record in actual)
                actualByPath.Add(record.PropertyPath, record);

            foreach (ReferenceRecord before in expected)
            {
                if (!actualByPath.TryGetValue(before.PropertyPath, out ReferenceRecord after) ||
                    before.TargetGuid != after.TargetGuid ||
                    before.TargetLocalFileId != after.TargetLocalFileId ||
                    before.TargetType != after.TargetType)
                {
                    throw new InvalidOperationException("Asset GUID/local fileID changed at " + before.PropertyPath);
                }
            }
        }

        private static string GetLocalFileId(string globalObjectId)
        {
            string[] parts = globalObjectId.Split('-');
            if (parts.Length < 3)
                return string.Empty;
            return parts[parts.Length - 2];
        }

        private static void WriteMap(List<ReferenceRecord> records, string sourceGlobalId, string catalogGuid, string catalogLocalFileId)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("source_component_global_id,source_component_local_file_id,source_property_path,catalog_asset_path,catalog_asset_guid,catalog_asset_local_file_id,catalog_property_path,target_name,target_type,target_asset_path,target_asset_guid,target_local_file_id");
            foreach (ReferenceRecord record in records)
            {
                AppendCsv(builder, sourceGlobalId);
                AppendCsv(builder, GetLocalFileId(sourceGlobalId));
                AppendCsv(builder, record.PropertyPath);
                AppendCsv(builder, CatalogPath);
                AppendCsv(builder, catalogGuid);
                AppendCsv(builder, catalogLocalFileId);
                AppendCsv(builder, record.PropertyPath);
                AppendCsv(builder, record.TargetName);
                AppendCsv(builder, record.TargetType);
                AppendCsv(builder, record.TargetAssetPath);
                AppendCsv(builder, record.TargetGuid);
                builder.Append(EscapeCsv(record.TargetLocalFileId)).AppendLine();
            }
            File.WriteAllText(MapPath, builder.ToString(), new UTF8Encoding(false));
        }

        private static void AppendCsv(StringBuilder builder, string value)
        {
            builder.Append(EscapeCsv(value)).Append(',');
        }

        private static string EscapeCsv(string value)
        {
            value = value ?? string.Empty;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static void WriteSummary(List<ReferenceRecord> records, string sourceGlobalId, string catalogGuid, string catalogLocalFileId)
        {
            int sprites = 0;
            int prefabs = 0;
            foreach (ReferenceRecord record in records)
            {
                if (record.TargetType == typeof(Sprite).FullName)
                    sprites++;
                else if (record.TargetType == typeof(GameObject).FullName)
                    prefabs++;
            }

            string summary =
                "# NormalSprite catalog migration\n\n" +
                "- Source scene: `" + ScenePath + "`\n" +
                "- Source component GlobalObjectId: `" + sourceGlobalId + "`\n" +
                "- Source component local fileID preserved: `" + GetLocalFileId(sourceGlobalId) + "`\n" +
                "- Catalog asset: `" + CatalogPath + "`\n" +
                "- Catalog GUID/local fileID: `" + catalogGuid + "` / `" + catalogLocalFileId + "`\n" +
                "- Serialized references copied and verified after scene disk reload: **" + records.Count + "**\n" +
                "- Sprite references: **" + sprites + "**; prefab references: **" + prefabs + "**\n" +
                "- ScriptableObject field count: **" + FieldNames.Length + "**\n" +
                "- Asset GUID/local fileID pairs changed: **0**\n" +
                "- Existing `NormalSprite` MonoBehaviour script GUID and component fileID preserved.\n" +
                "- Compatibility: `NormalSprite` retains its singleton and exposes read-only properties backed by the assigned catalog.\n" +
                "- Duplicate serialized asset fields removed from the scene component; only the catalog asset reference remains.\n" +
                "- Scene/component GlobalObjectId preserved after facade-only save and disk reload.\n";
            File.WriteAllText(SummaryPath, summary, new UTF8Encoding(false));
        }
    }
}
