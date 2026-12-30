using System;
using System.IO;
using UnityEngine;

public static class PlayerResourceLedgerMigration
{
    public static void ValidateCurrentProject()
    {
        string playerPath = Path.Combine(Application.dataPath, "Scripts/03_Multiplayer/PlayerManager.cs");
        string playerSource = File.ReadAllText(playerPath) + File.ReadAllText(
            Path.Combine(Path.GetDirectoryName(playerPath), "PlayerManager.Resources.cs"));
        string ledgerSource = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts/00_Core/PlayerResourceLedger.cs"));

        Require(playerSource.Contains("private readonly PlayerResourceLedger resourceLedger") &&
            playerSource.Contains("get => resourceLedger.GetRawResource(true, false)") &&
            playerSource.Contains("get => resourceLedger.GetRawResource(false, false)") &&
            playerSource.Contains("get => resourceLedger.GetRawResource(true, true)") &&
            playerSource.Contains("get => resourceLedger.GetRawResource(false, true)"),
            "PlayerManager must retain its legacy private balance names as facades over the ledger.");
        Require(playerSource.Contains("get => resourceLedger.SunInfinite") &&
            playerSource.Contains("set => resourceLedger.SunInfinite = value") &&
            playerSource.Contains("get => resourceLedger.Money") &&
            playerSource.Contains("set => resourceLedger.SetMoney(value)"),
            "Infinite-resource and wallet state must be owned by PlayerResourceLedger.");
        Require(playerSource.Contains("seedBankResourcePresentation?.SetSunAmount") &&
            playerSource.Contains("seedBankResourcePresentation?.SetMoonAmount") &&
            playerSource.Contains("OnlineNetworkServer.Instance.UpdateSunNum") &&
            playerSource.Contains("StatsRecorder.AddStatsNum("),
            "HUD, multiplayer replication and statistics side effects must remain in PlayerManager.");
        Require(ledgerSource.Contains("value == 1000000f ? 1000000f : 10000f") &&
            ledgerSource.Contains("return amount < 10000f ? amount : 10000f") &&
            ledgerSource.Contains("Clamp(value, 0, 9999999)"),
            "The ledger must preserve the original resource and wallet limits.");

        PlayerResourceLedger ledger = new PlayerResourceLedger();
        Require(ledger.GetRawResource(true, false) == 0f && ledger.GetRawResource(false, false) == 0f,
            "Resource balances must start at zero.");

        ledger.SetResource(true, false, 12000f);
        ledger.SetResource(false, false, -50f);
        Require(ledger.GetRawResource(true, false) == 10000f && ledger.GetRawResource(false, false) == 0f,
            "Normal sun/moon balances must clamp to [0, 10000].");

        ledger.SetResource(true, true, 350f);
        ledger.SetResource(false, true, 725f);
        Require(ledger.GetRawResource(true, true) == 350f && ledger.GetRawResource(false, true) == 725f &&
            ledger.GetRawResource(true, false) == 10000f,
            "Blue-team balances must remain independent from the red/default balances.");

        ledger.SetResource(true, true, 1000000f);
        Require(ledger.GetRawResource(true, true) == 1000000f && ledger.GetResource(true, true) == 10000f,
            "The infinite sentinel must remain stored while the public query retains its 10000 cap.");

        ledger.SunInfinite = true;
        Require(ledger.SunInfinite, "The infinite-resource flag must be stored independently from balances.");
        ledger.SunInfinite = false;
        Require(!ledger.SunInfinite, "The infinite-resource flag must be reversible.");

        ledger.SetMoney(-1);
        Require(ledger.Money == 0, "Wallet balance must clamp negative values to zero.");
        ledger.SetMoney(10000000);
        Require(ledger.Money == 9999999, "Wallet balance must retain the 9,999,999 cap.");

        Debug.Log("[PlayerResourceLedgerMigration] PASS: default/team balances, clamping, infinite sentinel and wallet limits.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
