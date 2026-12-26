using System.Collections.Generic;

/// <summary>Pure integer damage arithmetic shared by zombie combat entrypoints.</summary>
public static class ZombieDamagePolicy
{
    public static int CalculateAttack(float baseAttack, float customAttack)
    {
        return (int)(baseAttack * customAttack);
    }

    public static int ScaleDizzyDamage(int damage)
    {
        return (int)(1.5f * (float)damage);
    }

    public static int ApplyArmorAbsorption(int incomingDamage, int armorAbsorb, out int armorDamage)
    {
        armorDamage = armorAbsorb;
        int remainingDamage = incomingDamage - armorAbsorb;
        if (remainingDamage < 0)
        {
            armorDamage += remainingDamage;
            remainingDamage = 0;
        }

        return remainingDamage;
    }

    public static int CalculateHammerDamage(int currentHp, IList<int> thresholds)
    {
        int damage = 0;
        for (int i = 0; i < thresholds.Count; i++)
        {
            if (currentHp <= thresholds[i])
                damage = thresholds.Count <= i + 1 ? thresholds[i] : thresholds[i] - thresholds[i + 1];
        }

        return damage < 1 ? 500 : damage;
    }
}
