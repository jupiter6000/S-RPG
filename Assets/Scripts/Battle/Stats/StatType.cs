
// Unit stats that can be changed by modifiers (level, skill, buff/debuff).
public enum StatType
{
    MaxHP,
    Attack,
    Defense,
    Speed,
    Movement,
    Morale,
    Range,
    SearchRange,

    // Multiplies this unit's morale loss (10.4 ClassMoraleLossMultiplier).
    MoraleLossMultiplier,

    // Facing modifiers: damage taken multiplier by attack side (1 = 100%).
    FrontDamageTaken,
    FlankDamageTaken,
    RearDamageTaken
}
