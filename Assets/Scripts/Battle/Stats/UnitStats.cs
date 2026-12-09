
using System;
using System.Collections.Generic;
using UnityEngine;

// Runtime stats of one unit in battle.
//
// Starts from the UnitDefinition's base values (never modified) and
// applies every active modifier:
//
//     final = (base + sum of flat) x (1 + sum of percent), never below 0
//
// Level, skill and buff/debuff effects all go through AddModifier and
// are removed by source. Plain C# class, so it can be tested on its own.
public class UnitStats
{
    private readonly UnitDefinition definition;
    private readonly List<StatModifier> modifiers = new();

    // Raised with the stat that changed when modifiers are added or removed.
    public event Action<StatType> StatChanged;

    public UnitDefinition Definition => definition;
    public IReadOnlyList<StatModifier> Modifiers => modifiers;

    public UnitStats(UnitDefinition definition)
    {
        if (definition == null)
            throw new ArgumentNullException(nameof(definition));

        this.definition = definition;
    }

    public float GetBase(StatType stat)
    {
        return definition.GetBaseStat(stat);
    }

    public float Get(StatType stat)
    {
        float flat = 0f;
        float percent = 0f;

        foreach (StatModifier modifier in modifiers)
        {
            if (modifier.Stat != stat)
                continue;

            flat += modifier.Flat;
            percent += modifier.Percent;
        }

        float value = (GetBase(stat) + flat) * (1f + percent);
        return Mathf.Max(0f, value);
    }

    public int GetInt(StatType stat)
    {
        return Mathf.RoundToInt(Get(stat));
    }

    public void AddModifier(StatModifier modifier)
    {
        modifiers.Add(modifier);
        StatChanged?.Invoke(modifier.Stat);
    }

    // Removes every modifier applied by this source. Returns how many were removed.
    public int RemoveModifiersFromSource(object source)
    {
        int removed = 0;

        for (int i = modifiers.Count - 1; i >= 0; i--)
        {
            if (!Equals(modifiers[i].Source, source))
                continue;

            StatType stat = modifiers[i].Stat;
            modifiers.RemoveAt(i);
            removed++;

            StatChanged?.Invoke(stat);
        }

        return removed;
    }

    public bool HasModifierFrom(object source)
    {
        foreach (StatModifier modifier in modifiers)
        {
            if (Equals(modifier.Source, source))
                return true;
        }

        return false;
    }
}
