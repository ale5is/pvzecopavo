using System;
using System.IO;
using UnityEngine;

public static class ZombieMovementPolicyMigration
{
    public static void ValidateCurrentProject()
    {
        string path = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/Zombies/ZombieBase.cs"));
        string source = File.ReadAllText(path) + File.ReadAllText(
            Path.Combine(Path.GetDirectoryName(path), "ZombieBase.Presentation.cs"));
        Require(source.Contains("ZombieMovementPolicy.CalculateSpeedRate("),
            "ZombieBase.ResetSpeedRate must delegate to ZombieMovementPolicy.");
        Require(source.Contains("ResetAnimationSpeed();"),
            "ZombieBase must continue to synchronize animation speed after calculating the rate.");

        int[] frozenLevels = { -4, 0, 1, 3, 20 };
        float[] addSpeeds = { -2f, 0f, 0.25f };
        float[] bodyScales = { 0.4f, 1f, 1.3f };
        float[] customSpeeds = { -1f, 0.5f, 1.25f };
        for (int i = 0; i < frozenLevels.Length; i++)
        for (int j = 0; j < addSpeeds.Length; j++)
        for (int mask = 0; mask < 8; mask++)
        for (int k = 0; k < bodyScales.Length; k++)
        for (int n = 0; n < customSpeeds.Length; n++)
        {
            bool rainCool = (mask & 1) != 0;
            bool quickZombie = (mask & 2) != 0;
            bool smallZombie = (mask & 4) != 0;
            float expected = LegacySpeedRate(
                frozenLevels[i], addSpeeds[j], rainCool, quickZombie,
                smallZombie, bodyScales[k], customSpeeds[n]);
            float actual = ZombieMovementPolicy.CalculateSpeedRate(
                frozenLevels[i], addSpeeds[j], rainCool, quickZombie,
                smallZombie, bodyScales[k], customSpeeds[n]);
            Require(Mathf.Approximately(expected, actual),
                "Zombie movement speed changed for fixture " + i + "/" + j + "/" + mask + "/" + k + "/" + n + ".");
        }

        Debug.Log("[ZombieMovementPolicyMigration] PASS: 1080 frozen/rain/quick/small/body/custom speed combinations.");
    }

    private static float LegacySpeedRate(
        int frozenLevel, float addSpeed, bool rainCool, bool quickZombie,
        bool smallZombie, float bodyScale, float customSpeed)
    {
        float num = (float)(-frozenLevel) * 0.05f;
        float num2 = rainCool ? 0.1f : 0f;
        float num3 = 1f + num + addSpeed + num2;
        if (num3 <= 0f)
            num3 = 0.1f;
        if (quickZombie)
            num3 *= 2f;
        if (smallZombie)
        {
            float num4 = -1f * bodyScale + 1f;
            num3 *= 1f + num4;
        }
        return num3 * customSpeed;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
