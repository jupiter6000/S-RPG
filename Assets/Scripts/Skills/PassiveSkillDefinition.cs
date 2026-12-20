
using UnityEngine;

// Base class for class passive skills (Engaged, Focus Fire, Charge).
//
// A definition only holds configuration (numbers to tune). Runtime state
// (timers, stacks, buildup) lives in a PassiveSkillRuntime per unit,
// created by CreateRuntime, which reacts to gameplay events.
public abstract class PassiveSkillDefinition : ScriptableObject
{
    [SerializeField] private string skillName;
    [SerializeField, TextArea] private string description;

    [Tooltip("Presentation only: unit card skill slot, and the effect icon on a unit it affects.")]
    [SerializeField] private Sprite icon;

    public string SkillName => skillName;
    public string Description => description;
    public Sprite Icon => icon;

    // Create this skill's runtime state for one unit.
    // Returns null while a skill has no behaviour yet.
    public virtual PassiveSkillRuntime CreateRuntime()
    {
        return null;
    }
}
