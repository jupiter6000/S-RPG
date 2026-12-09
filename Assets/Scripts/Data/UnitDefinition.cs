
using System;
using System.Collections.Generic;
using UnityEngine;

public enum ArmyFaction
{
    Player,
    Enemy
}

// Phase 1 unit classes.
public enum UnitClass
{
    Guard,
    Archer,
    Cavalry
}

// Damage taken multiplier by attack side: 1 = 100%.
// Example Guard {0.75, 1, 1.25}: takes 75% damage from the front,
// 100% from the flank and 125% from the rear.
[Serializable]
public struct FacingModifier
{
    [Min(0f)] public float front;
    [Min(0f)] public float flank;
    [Min(0f)] public float rear;

    public FacingModifier(float front, float flank, float rear)
    {
        this.front = front;
        this.flank = flank;
        this.rear = rear;
    }
}

// Initial data for one unit type (Guard, Archer, Cavalry).
//
// These are BASE values only and are never changed at runtime.
// Level, skill and buff/debuff modifiers are applied on top of them
// by UnitStats, so the asset always keeps the starting numbers.
[CreateAssetMenu(
    fileName = "NewUnit",
    menuName = "SRPG/Unit Definition"
)]
public class UnitDefinition : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string unitName = "Guard";
    [SerializeField] private UnitClass unitClass = UnitClass.Guard;

    [Tooltip("Sprite on the battle map. Leave empty to keep the Army prefab's default sprite.")]
    [SerializeField] private Sprite unitSprite;

    [Tooltip("Shown on the unit card. Leave empty to keep the card's default image.")]
    [SerializeField] private Sprite portrait;

    [Header("Base Stats")]
    [Tooltip("Hit points at the start of the battle.")]
    [SerializeField, Min(1)] private int baseHP = 200;

    [Tooltip("Reduces damage taken.")]
    [SerializeField, Min(0)] private int baseDefense = 10;

    [Tooltip("How often the unit attacks. 0 = one attack every 5 seconds. " +
             "Each +100 adds another 100% attack rate (100 = every 2.5 s).")]
    [SerializeField, Min(0)] private float baseSpeed = 0f;

    [Tooltip("Tiles moved per second. 1 = one tile per second.")]
    [SerializeField, Min(0.1f)] private float baseMovement = 1f;

    [Tooltip("Morale at the start of the battle.")]
    [SerializeField, Min(0)] private int baseMorale = 100;

    [Tooltip("Attack reach in tiles. 1 = adjacent (melee).")]
    [SerializeField, Min(1)] private int baseRange = 1;

    [Tooltip("Damage taken multiplier by attack side {front, flank, rear}. 1 = 100%.")]
    [SerializeField] private FacingModifier facingModifier = new(1f, 1f, 1f);

    [Header("Skills")]
    [Tooltip("Passive skills this unit has. Phase 1: one per class.")]
    [SerializeField] private List<PassiveSkillDefinition> skills = new();

    public string UnitName => unitName;
    public UnitClass UnitClass => unitClass;
    public Sprite UnitSprite => unitSprite;
    public Sprite Portrait => portrait;

    public int BaseHP => baseHP;
    public int BaseDefense => baseDefense;
    public float BaseSpeed => baseSpeed;
    public float BaseMovement => baseMovement;
    public int BaseMorale => baseMorale;
    public int BaseRange => baseRange;
    public FacingModifier FacingModifier => facingModifier;

    public IReadOnlyList<PassiveSkillDefinition> Skills => skills;

    // Base value of a stat, before any modifier.
    public float GetBaseStat(StatType stat)
    {
        return stat switch
        {
            StatType.MaxHP => baseHP,
            StatType.Defense => baseDefense,
            StatType.Speed => baseSpeed,
            StatType.Movement => baseMovement,
            StatType.Morale => baseMorale,
            StatType.Range => baseRange,
            StatType.FrontDamageTaken => facingModifier.front,
            StatType.FlankDamageTaken => facingModifier.flank,
            StatType.RearDamageTaken => facingModifier.rear,
            _ => 0f
        };
    }
}
