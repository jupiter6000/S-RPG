
using System;
using System.Collections.Generic;

// Timed stat effects on one unit (buffs / debuffs), e.g. Engaged.
//
// Each effect has a key (usually the skill definition that applied it).
// Applying an effect that is already active does NOT stack: it only
// refreshes the remaining time. When time runs out, the effect's stat
// modifiers are removed. Plain C# class, so it can be tested on its own.
public class TimedEffects
{
    private class ActiveEffect
    {
        public float Remaining;
    }

    private readonly UnitStats stats;
    private readonly Dictionary<object, ActiveEffect> active = new();
    private readonly List<object> expired = new();

    // (key, applied) - applied is true when new, false when refreshed.
    public event Action<object, bool> EffectApplied;
    public event Action<object> EffectExpired;

    public TimedEffects(UnitStats stats)
    {
        this.stats = stats ?? throw new ArgumentNullException(nameof(stats));
    }

    // Apply an effect for `duration` seconds, or refresh it if already active.
    // The modifiers are added only the first time; their Source must be `key`.
    public void Apply(object key, float duration, params StatModifier[] modifiers)
    {
        if (key == null)
            throw new ArgumentNullException(nameof(key));

        if (active.TryGetValue(key, out ActiveEffect effect))
        {
            effect.Remaining = duration;
            EffectApplied?.Invoke(key, false);
            return;
        }

        foreach (StatModifier modifier in modifiers)
            stats.AddModifier(modifier);

        active.Add(key, new ActiveEffect { Remaining = duration });
        EffectApplied?.Invoke(key, true);
    }

    public bool IsActive(object key)
    {
        return key != null && active.ContainsKey(key);
    }

    // Seconds left, or 0 when not active.
    public float GetRemaining(object key)
    {
        return key != null && active.TryGetValue(key, out ActiveEffect effect)
            ? effect.Remaining
            : 0f;
    }

    public void Remove(object key)
    {
        if (key == null || !active.Remove(key))
            return;

        stats.RemoveModifiersFromSource(key);
        EffectExpired?.Invoke(key);
    }

    // Count down all effects. Pass Time.deltaTime (0 while paused).
    public void Tick(float deltaTime)
    {
        if (active.Count == 0)
            return;

        expired.Clear();

        foreach (KeyValuePair<object, ActiveEffect> pair in active)
        {
            pair.Value.Remaining -= deltaTime;

            if (pair.Value.Remaining <= 0f)
                expired.Add(pair.Key);
        }

        foreach (object key in expired)
            Remove(key);
    }
}
