
// Unit stats that can be changed by modifiers (level, skill, buff/debuff).
public enum StatType
{
    MaxHP,
    Defense,
    Speed,
    Movement,
    Morale,
    Range,

    // Facing modifiers: damage taken multiplier by attack side (1 = 100%).
    FrontDamageTaken,
    FlankDamageTaken,
    RearDamageTaken
}
