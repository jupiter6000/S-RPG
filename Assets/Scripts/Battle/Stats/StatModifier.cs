
// One change to one stat, e.g. "Movement -30% from Engaged".
//
// flat is added to the base value; percent is a fraction (0.3 = +30%,
// -0.3 = -30%). source is whatever applied the modifier (a skill,
// a level-up, a buff), so it can be removed again later.
public readonly struct StatModifier
{
    public readonly StatType Stat;
    public readonly float Flat;
    public readonly float Percent;
    public readonly object Source;

    public StatModifier(StatType stat, float flat, float percent, object source)
    {
        Stat = stat;
        Flat = flat;
        Percent = percent;
        Source = source;
    }

    public static StatModifier AddFlat(StatType stat, float amount, object source)
    {
        return new StatModifier(stat, amount, 0f, source);
    }

    public static StatModifier AddPercent(StatType stat, float fraction, object source)
    {
        return new StatModifier(stat, 0f, fraction, source);
    }
}
