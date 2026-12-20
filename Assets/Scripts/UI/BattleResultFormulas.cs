using UnityEngine;

// Final status of a unit on the Battle Result screen (Phase 1.5, 7.3.2).
// "Retreated" is out of scope until Phase 2.
public enum UnitFinalStatus
{
    Survived,
    Routed,
    Eliminated
}

// Pure presentation helpers for the Battle Result screen and Veteran ranks
// (Phase 1.5, section 7). They format runtime results; they calculate nothing.
public static class BattleResultFormulas
{
    // From runtime outcomes, never from Healthy alone (7.3.2).
    // Routed covers both a unit still routing at the end and one that left the field.
    public static UnitFinalStatus GetFinalStatus(bool isEliminated, bool isRouted)
    {
        if (isEliminated)
            return UnitFinalStatus.Eliminated;

        return isRouted ? UnitFinalStatus.Routed : UnitFinalStatus.Survived;
    }

    // 7.2: Level 1 Recruit shows nothing; Level 2-6 show I-V.
    public static string RankNumeral(int veteranLevel)
    {
        return veteranLevel switch
        {
            <= 1 => "",
            2 => "I",
            3 => "II",
            4 => "III",
            5 => "IV",
            6 => "V",
            _ => ToRoman(veteranLevel - 1)
        };
    }

    // 7.2: I-II bronze, III-IV silver, V gold.
    public enum RankTier { None, Bronze, Silver, Gold }

    public static RankTier GetRankTier(int veteranLevel)
    {
        if (veteranLevel <= 1) return RankTier.None;
        if (veteranLevel <= 3) return RankTier.Bronze;
        if (veteranLevel <= 5) return RankTier.Silver;
        return RankTier.Gold;
    }

    // 7.3.2: "K: 30 / D: 20".
    public static string FormatKillDeath(int casualtiesInflicted, int casualtiesSuffered)
    {
        return $"K: {Mathf.Max(0, casualtiesInflicted)} / D: {Mathf.Max(0, casualtiesSuffered)}";
    }

    // 7.3.3 no level-up: "Archer | Lv1 | 60/100 EXP (+30 EXP)".
    // At the highest level there is no next threshold: "Archer | Lv6 | 3200 EXP (MAX) (+30 EXP)".
    public static string FormatProgress(string unitName, int level, int totalExp, int nextLevelExp, int gained)
    {
        string progress = nextLevelExp > 0 ? $"{totalExp}/{nextLevelExp} EXP" : $"{totalExp} EXP (MAX)";
        return $"{unitName} | Lv{level} | {progress} (+{gained} EXP)";
    }

    // 7.3.3 level-up: "Guard Lv1 → Lv2 | LEVEL UP! | +10 Morale" (one line even for several levels).
    // The bonus text comes from VeteranConfig.
    public static string FormatLevelUp(string unitName, int oldLevel, int newLevel, string bonuses)
    {
        string line = $"{unitName} Lv{oldLevel} → Lv{newLevel} | LEVEL UP!";
        return string.IsNullOrEmpty(bonuses) ? line : $"{line} | {bonuses}";
    }

    private static string ToRoman(int number)
    {
        if (number <= 0)
            return "";

        int[] values = { 1000, 900, 500, 400, 100, 90, 50, 40, 10, 9, 5, 4, 1 };
        string[] numerals = { "M", "CM", "D", "CD", "C", "XC", "L", "XL", "X", "IX", "V", "IV", "I" };
        System.Text.StringBuilder builder = new();

        for (int i = 0; i < values.Length; i++)
        {
            while (number >= values[i])
            {
                builder.Append(numerals[i]);
                number -= values[i];
            }
        }

        return builder.ToString();
    }
}
