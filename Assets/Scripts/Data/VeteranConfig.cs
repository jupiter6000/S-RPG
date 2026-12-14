
using System;
using UnityEngine;

// Veteran progression data (Project Context 12, 17.2): EXP thresholds,
// EXP rewards and veteran bonuses.
[CreateAssetMenu(
    fileName = "VeteranConfig",
    menuName = "SRPG/Veteran Config"
)]
public class VeteranConfig : ScriptableObject
{
    // One stat bonus granted by a veteran level (data driven, 12.5).
    [Serializable]
    public struct StatBonus
    {
        public StatType stat;

        [Tooltip("Added to the base value.")]
        public float flat;

        [Tooltip("Fraction: 0.1 = +10%.")]
        public float percent;
    }

    [Serializable]
    public struct Level
    {
        public string rankName;

        [Tooltip("Total EXP needed to reach this level.")]
        [Min(0)] public int totalExp;

        [Tooltip("Bonuses a unit has while at this level (not added to lower levels' bonuses).")]
        public StatBonus[] bonuses;
    }

    [Header("Levels (12.2), level 1 first")]
    [SerializeField] private Level[] levels =
    {
        new Level { rankName = "Recruit", totalExp = 0 },
        new Level { rankName = "Veteran I", totalExp = 100 },
        new Level { rankName = "Veteran II", totalExp = 300 },
        new Level { rankName = "Elite I", totalExp = 700 },
        new Level { rankName = "Elite II", totalExp = 1500 },
        new Level { rankName = "Legendary", totalExp = 3000 }
    };

    [Header("EXP rewards (12.3)")]
    [Tooltip("For taking part in the battle and surviving.")]
    [SerializeField, Min(0f)] private float participationExp = 10f;

    [Tooltip("EXP per enemy soldier this unit wounded.")]
    [SerializeField, Min(0f)] private float expPerWounded = 0.2f;

    [Tooltip("EXP per enemy soldier this unit made a casualty.")]
    [SerializeField, Min(0f)] private float expPerCasualty = 0.5f;

    [SerializeField, Min(0f)] private float victoryModifier = 1.5f;
    [SerializeField, Min(0f)] private float defeatModifier = 1f;

    public int LevelCount => levels != null ? levels.Length : 0;
    public float ParticipationExp => participationExp;
    public float ExpPerWounded => expPerWounded;
    public float ExpPerCasualty => expPerCasualty;
    public float VictoryModifier => victoryModifier;
    public float DefeatModifier => defeatModifier;

    // Level number (1-based) for a total EXP.
    public int GetLevelForExp(int totalExp)
    {
        int level = 1;

        for (int i = 0; i < LevelCount; i++)
        {
            if (totalExp >= levels[i].totalExp)
                level = i + 1;
        }

        return level;
    }

    public Level GetLevel(int level)
    {
        return levels[Mathf.Clamp(level - 1, 0, LevelCount - 1)];
    }
}
