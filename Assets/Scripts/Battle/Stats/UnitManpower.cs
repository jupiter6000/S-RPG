
using System;

// Manpower of one unit (Project Context 4.2, 6). Runtime state (17.3).
//
//   MaxHP = Healthy + Wounded + Casualty   (always)
//   CurrentHP = Healthy
//
// Damage moves soldiers from Healthy to Wounded and Casualty. Nothing
// moves back in Phase 1 (no healing). Plain C# class, testable on its own.
public class UnitManpower
{
    public int Max { get; }
    public int Healthy { get; private set; }
    public int Wounded { get; private set; }
    public int Casualty { get; private set; }

    public UnitManpower(int maxHP)
    {
        if (maxHP < 0)
            throw new ArgumentOutOfRangeException(nameof(maxHP));

        Max = maxHP;
        Healthy = maxHP;
    }

    // Applies damage that was already rounded (6.2 step 1). Damage cannot
    // take Healthy below 0 (6.3). Returns the split that was applied.
    public void ApplyDamage(
        int damage,
        float woundedRatio,
        out int appliedDamage,
        out int woundedGain,
        out int casualtyGain)
    {
        appliedDamage = Math.Max(0, Math.Min(damage, Healthy));

        CombatFormulas.SplitDamage(appliedDamage, woundedRatio, out woundedGain, out casualtyGain);

        Healthy -= appliedDamage;
        Wounded += woundedGain;
        Casualty += casualtyGain;
    }
}
