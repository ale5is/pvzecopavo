using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class PlantCardCooldownPartialMigration
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly string[] CooldownMethods = { "CDEnter", "CalCD", "CheckState", "CDTo" };

    public static void ValidateCurrentProject()
    {
        string uiPath = Path.Combine(Application.dataPath, "Scripts/05_UI");
        string mainSource = File.ReadAllText(Path.Combine(uiPath, "PlantCard.cs"));
        string cooldownSource = File.ReadAllText(Path.Combine(uiPath, "PlantCard.Cooldown.cs"));

        Require(mainSource.Contains("public partial class PlantCard : MonoBehaviour") &&
            cooldownSource.Contains("public partial class PlantCard"),
            "PlantCard cooldown partial must retain the original MonoBehaviour identity.");
        Require(mainSource.Contains("private Coroutine CdCoroutine") &&
            mainSource.Contains("private bool canPlace") &&
            mainSource.Contains("public float currTimeForCd") &&
            mainSource.Contains("public float CDTime"),
            "Cooldown state must remain on the original PlantCard component.");

        MethodInfo[] compiled = typeof(PlantCard).GetMethods(Flags);
        for (int i = 0; i < CooldownMethods.Length; i++)
        {
            string pattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(CooldownMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, pattern),
                "PlantCard.cs still declares cooldown method " + CooldownMethods[i] + ".");
            Require(Regex.Matches(cooldownSource, pattern).Count == 1,
                "PlantCard.Cooldown.cs must contain one " + CooldownMethods[i] + " declaration.");
            int count = 0;
            for (int j = 0; j < compiled.Length; j++)
                if (compiled[j].Name == CooldownMethods[i])
                    count++;
            Require(count == 1,
                "Compiled PlantCard must expose exactly one " + CooldownMethods[i] + " declaration.");
        }

        Require(typeof(PlantCard).GetMethod("CDTo", Flags, null, new[] { typeof(float) }, null) != null &&
            typeof(PlantCard).GetMethod("CalCD", Flags, null, Type.EmptyTypes, null)?.ReturnType == typeof(IEnumerator),
            "PlantCard cooldown API or coroutine signature changed.");

        InterfaceMapping cooldownMap = typeof(PlantCard).GetInterfaceMap(typeof(ISeedBankCooldownCard));
        for (int i = 0; i < cooldownMap.TargetMethods.Length; i++)
            Require(cooldownMap.TargetMethods[i] != null && cooldownMap.TargetMethods[i].DeclaringType == typeof(PlantCard),
                "PlantCard no longer implements the cooldown-card adapter on the original component.");

        Require(cooldownSource.Contains("StartCoroutine(CalCD())") &&
            cooldownSource.Contains("seedBankContext.IsCooldownDown") &&
            cooldownSource.Contains("LVManager.Instance.IsRestTime") &&
            cooldownSource.Contains("PlayerManager.Instance.GetSunNum(") &&
            cooldownSource.Contains("CardState = CardState.CanPlace") &&
            cooldownSource.Contains("StopCoroutine(CdCoroutine)") &&
            cooldownSource.Contains("currTimeForCd = cd"),
            "Cooldown partial must preserve timer, rest-time acceleration, resource-state and reset behavior.");

        Debug.Log("[PlantCardCooldownPartialMigration] PASS: cooldown timer, coroutine, state transitions and cooldown-card interface remain on the same PlantCard type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
