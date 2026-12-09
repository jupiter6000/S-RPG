
using UnityEngine;

// Base class for class passive skills (Engaged, Focus Fire, Charge).
//
// A definition only holds configuration (numbers to tune). Runtime state
// (timers, stacks, buildup) is stored separately per unit, and the
// behaviour that reacts to gameplay events is added in M2.5.
public abstract class PassiveSkillDefinition : ScriptableObject
{
    [SerializeField] private string skillName;
    [SerializeField, TextArea] private string description;

    public string SkillName => skillName;
    public string Description => description;
}
