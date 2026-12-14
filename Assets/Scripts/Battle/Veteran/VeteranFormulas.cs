
using UnityEngine;

// Veteran math (Project Context 12.3). Pure functions.
public static class VeteranFormulas
{
    // Small tolerance so float noise (e.g. 15.0000001) does not round up.
    private const float RoundingTolerance = 0.0001f;

    // TotalBattleExp = (ParticipationEXP + TotalDamageEXP) x ResultModifier,
    // rounded up to an integer. Only surviving units call this.
    public static int BattleExp(
        VeteranConfig config,
        int woundedInflicted,
        int casualtiesInflicted,
        bool victory)
    {
        float damageExp = woundedInflicted * config.ExpPerWounded
                          + casualtiesInflicted * config.ExpPerCasualty;

        float modifier = victory ? config.VictoryModifier : config.DefeatModifier;
        float total = (config.ParticipationExp + damageExp) * modifier;

        return Mathf.Max(0, Mathf.CeilToInt(total - RoundingTolerance));
    }
}
