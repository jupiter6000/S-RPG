
using System.Text;

// Veteran state of one unit (Project Context 12, 17.3): EXP, level, and the
// enemy soldiers it wounded / made casualties this battle. Plain C# class.
public class UnitVeteran
{
    private readonly VeteranConfig config;

    public int Exp { get; private set; }
    public int Level { get; private set; }
    public int WoundedInflicted { get; private set; }
    public int CasualtiesInflicted { get; private set; }

    public string RankName => config.GetLevel(Level).rankName;

    public UnitVeteran(VeteranConfig config, int startingExp)
    {
        this.config = config;
        Exp = System.Math.Max(0, startingExp);
        Level = config.GetLevelForExp(Exp);
    }

    public void RecordInflicted(int wounded, int casualties)
    {
        WoundedInflicted += wounded;
        CasualtiesInflicted += casualties;
    }

    // Adds EXP; returns the level before.
    public int AddExp(int amount)
    {
        int previousLevel = Level;
        Exp += System.Math.Max(0, amount);
        Level = config.GetLevelForExp(Exp);
        return previousLevel;
    }

    // Applies the current level's bonuses to the unit's stats (source = the
    // config, so they can be removed or replaced later).
    public void ApplyLevelBonuses(UnitStats stats)
    {
        stats.RemoveModifiersFromSource(config);

        VeteranConfig.StatBonus[] bonuses = config.GetLevel(Level).bonuses;

        if (bonuses == null)
            return;

        foreach (VeteranConfig.StatBonus bonus in bonuses)
            stats.AddModifier(new StatModifier(bonus.stat, bonus.flat, bonus.percent, config));
    }

    // Human-readable bonuses of a level, e.g. "Morale +10".
    public string DescribeBonuses(int level)
    {
        VeteranConfig.StatBonus[] bonuses = config.GetLevel(level).bonuses;

        if (bonuses == null || bonuses.Length == 0)
            return string.Empty;

        StringBuilder text = new StringBuilder();

        foreach (VeteranConfig.StatBonus bonus in bonuses)
        {
            if (text.Length > 0)
                text.Append(", ");

            if (bonus.flat != 0f)
                text.Append($"{bonus.stat} {(bonus.flat > 0f ? "+" : "")}{bonus.flat:0.##}");

            if (bonus.percent != 0f)
                text.Append($"{(bonus.flat != 0f ? " " : bonus.stat + " ")}{(bonus.percent > 0f ? "+" : "")}{bonus.percent * 100f:0.##}%");
        }

        return text.ToString();
    }
}
