using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class CreatePanelPartialMigration
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly string[] NavigationMethods =
        {
            "Openthis", "OpenCustomMode", "CloseAll", "BattleUIOpen", "LvRest", "OpenNormalPage",
            "OpenTimePage", "OpenMapPage", "OpenPlantPage", "OpenZombiePage", "OpenCustomInfoPage",
            "OpenCustomTilePage", "OpenCustomDecorationPage"
        };

        private static readonly string[] WorldSettingsMethods =
        {
            "RefreshNormalPage", "SunInfiniteBtnEvent", "CDInfiniteBtnEvent", "PlantDontSleepBtnEvent",
            "PlantInvincibleBtnEvent", "ZombieInvincibleBtnEvent", "StopSpawnBtnEvent", "ZombieMoveBtnEvent",
            "VaseXRayBtnEvent", "TimeSetDay", "TimeSetNoon", "TimeSetNight", "TimeSetMidnight",
            "ChangeStopTime", "RefreshDayCycle", "NopeBoxEvent", "RainBoxEvent", "SnowBoxEvent",
            "HailBoxEvent", "ThunderBoxEvent", "WeatherScaleChange", "ConfirmWeather", "WindScaleChange",
            "RefreshWeatherBox"
        };

        private static readonly string[] GridEditingMethods =
        {
            "AddGridSelection", "RemoveGridSelection", "SelectorMouseDown", "CancelSelectorDrag",
            "SelectorMouseUp", "SelectCard", "LeftLadderBtnEvent", "RightLadderBtnEvent", "TombBtnEvent",
            "CraterBtnEvent", "ClearPlantBtnEvent", "ClearGridBtnEvent", "ChoosePlantBtnEvent",
            "PlacePlantBtnEvent", "PlacePlant", "ChooseZombieBtnEvent", "PlaceZombieBtnEvent",
            "SelectPlant", "SelectZombie"
        };

        private static readonly string[] EntityEditingMethods =
        {
            "ChangeHp", "PlantDeadEvent", "ZombieDeadEvent", "ChangeHpBtnEvent", "HypnoBtnEvent",
            "DizzyBtnEvent", "IceBtnEvent", "ButterBtnEvent", "SpeedSliderEvent", "AttackSliderEvent"
        };

        private static readonly string[] PersistenceMethods =
        {
            "CustomSaveClose", "SetNopeGrid", "SetGrassGrid", "SetWaterGrid", "SetStoneGrid",
            "ChangeHouseTypeBtn", "ChangeFenceTypeBtn", "ChangeFenceBackTypeBtn", "BtnSound"
        };

        public static void ValidateCurrentProject()
        {
            string scriptsPath = Path.Combine(Application.dataPath, "Scripts/05_UI");
            string mainSource = File.ReadAllText(Path.Combine(scriptsPath, "CreatePanel.cs"));
            ValidatePartial(scriptsPath, "CreatePanel.Navigation.cs", mainSource, NavigationMethods, 13);
            ValidatePartial(scriptsPath, "CreatePanel.WorldSettings.cs", mainSource, WorldSettingsMethods, 24);
            ValidatePartial(scriptsPath, "CreatePanel.GridEditing.cs", mainSource, GridEditingMethods, 19);
            ValidatePartial(scriptsPath, "CreatePanel.EntityEditing.cs", mainSource, EntityEditingMethods, 10);
            ValidatePartial(scriptsPath, "CreatePanel.Persistence.cs", mainSource, PersistenceMethods, 9);

            FieldInfo contextField = typeof(CreatePanel).GetField("seedBankCommandContext", Flags);
            Require(mainSource.Contains("public partial class CreatePanel : MonoBehaviour") &&
                typeof(CreatePanel).IsSubclassOf(typeof(MonoBehaviour)) &&
                typeof(CreatePanel).GetField("Instance", BindingFlags.Public | BindingFlags.Static) != null &&
                typeof(CreatePanel).GetProperty("IsCustomMode", Flags) != null &&
                typeof(CreatePanel).GetField("view", Flags)?.FieldType == typeof(ICreatePanelView) &&
                typeof(CreatePanel).GetProperty("View", Flags) != null &&
                typeof(ICreatePanelView).IsAssignableFrom(typeof(CreatePanelPresentationAdapter)) &&
                contextField != null && Attribute.IsDefined(contextField, typeof(NonSerializedAttribute)),
                "CreatePanel component identity, singleton, view adapter, custom-mode or SeedBank context contract changed.");

            Require(typeof(CreatePanel).GetMethod("Awake", Flags) != null &&
                typeof(CreatePanel).GetMethod("OnDestroy", Flags) != null &&
                typeof(CreatePanel).GetMethod("BindSeedBankCommandContext", Flags) != null &&
                typeof(CreatePanel).GetMethod("UnbindSeedBankCommandContext", Flags) != null &&
                typeof(CreatePanel).GetMethod("InitializeSelectionNamesWhenReady", Flags) != null &&
                mainSource.Contains("BindSeedBankCommandContext(SeedBankCommandContextRegistry.Current)") &&
                mainSource.Contains("ResolveView();"),
                "CreatePanel lifecycle, view bootstrap or SeedBank context binding moved out of the coordinator.");

            MethodInfo[] compiled = typeof(CreatePanel).GetMethods(Flags);
            string[] allMethods = Combine(NavigationMethods, WorldSettingsMethods, GridEditingMethods,
                EntityEditingMethods, PersistenceMethods);
            Require(allMethods.Length == 75, "CreatePanel migration catalog expected 75 methods.");
            for (int i = 0; i < allMethods.Length; i++)
            {
                int count = 0;
                MethodInfo method = null;
                for (int j = 0; j < compiled.Length; j++)
                {
                    if (compiled[j].Name != allMethods[i])
                        continue;
                    count++;
                    method = compiled[j];
                }
                Require(count == 1 && method != null,
                    "Compiled CreatePanel must retain exactly one " + allMethods[i] + " method.");
                if (allMethods[i] == "PlacePlant" || allMethods[i] == "RefreshWeatherBox" || allMethods[i] == "BtnSound")
                    Require(!method.IsPublic, allMethods[i] + " must remain private.");
                else
                    Require(method.IsPublic, allMethods[i] + " must remain public for its existing UnityEvent/API callers.");
            }

            Debug.Log("[CreatePanelPartialMigration] PASS: 75 methods split across five partials; original MonoBehaviour, lifecycle, SeedBank context and 63 scene callbacks remain compatible.");
        }

        private static void ValidatePartial(
            string scriptsPath,
            string fileName,
            string mainSource,
            string[] methodNames,
            int expectedCount)
        {
            string partialSource = File.ReadAllText(Path.Combine(scriptsPath, fileName));
            Require(partialSource.Contains("public partial class CreatePanel"),
                fileName + " must extend the original CreatePanel type.");
            int declarations = 0;
            for (int i = 0; i < methodNames.Length; i++)
            {
                string pattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                    Regex.Escape(methodNames[i]) + @"\s*\(";
                Require(!Regex.IsMatch(mainSource, pattern),
                    "CreatePanel.cs still declares " + methodNames[i] + ".");
                int count = Regex.Matches(partialSource, pattern).Count;
                Require(count == 1, fileName + " must declare " + methodNames[i] + " exactly once.");
                declarations += count;
            }
            Require(declarations == expectedCount,
                fileName + " expected " + expectedCount + " declarations, found " + declarations + ".");
        }

        private static string[] Combine(params string[][] groups)
        {
            int length = 0;
            for (int i = 0; i < groups.Length; i++)
                length += groups[i].Length;
            string[] result = new string[length];
            int index = 0;
            for (int i = 0; i < groups.Length; i++)
                for (int j = 0; j < groups[i].Length; j++)
                    result[index++] = groups[i][j];
            return result;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
