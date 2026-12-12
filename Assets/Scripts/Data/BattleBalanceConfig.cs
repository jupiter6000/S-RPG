
using UnityEngine;

// Shared combat numbers for the whole battle (Project Context 17.2).
// One asset is used by every unit, so no balance value is hard-coded.
[CreateAssetMenu(
    fileName = "BattleBalanceConfig",
    menuName = "SRPG/Battle Balance Config"
)]
public class BattleBalanceConfig : ScriptableObject
{
    [Header("Damage (5.1, 5.4, 6.2)")]
    [Tooltip("EffectiveATK = BaseATK x (Healthy / MaxHP) ^ exponent.")]
    [SerializeField, Min(0f)] private float hpScalingExponent = 0.6f;

    [Tooltip("Damage = ... x Scale / (Scale + EffectiveDEF).")]
    [SerializeField, Min(1f)] private float defenseScale = 100f;

    [Tooltip("Damage is rounded half-up, then raised to at least this value.")]
    [SerializeField, Min(0)] private int minimumDamage = 1;

    [Header("Wounded / Casualty (6.1), used from M4")]
    [Tooltip("Share of damage that becomes Wounded. The rest becomes Casualty.")]
    [SerializeField, Range(0f, 1f)] private float woundedRatio = 0.7f;

    [Header("Attack speed (7.1)")]
    [Tooltip("Seconds between attacks at SPD 0.")]
    [SerializeField, Min(0.01f)] private float baseAttackInterval = 5f;

    [Tooltip("AttackRate = 1 + SPD / this value.")]
    [SerializeField, Min(1f)] private float attackSpeedScale = 100f;

    [Header("Facing (8.3)")]
    [Tooltip("Up to this angle from the defender's facing = Front (the 3 cells ahead).")]
    [SerializeField, Range(0f, 180f)] private float frontMaxAngle = 60f;

    [Tooltip("From this angle = Rear (the 3 cells behind). In between = Flank.")]
    [SerializeField, Range(0f, 180f)] private float rearMinAngle = 120f;

    [Header("Auto engagement (3.2, 11)")]
    [Tooltip("Seconds between target searches for Idle / Engaged units and the enemy AI.")]
    [SerializeField, Min(0.05f)] private float targetSearchInterval = 0.5f;

    [Header("Movement (tile occupancy)")]
    [Tooltip("Seconds a unit waits for a blocked tile before looking for a detour.")]
    [SerializeField, Min(0f)] private float blockedWaitTime = 0.5f;

    [Tooltip("Seconds blocked with no detour before the unit stops.")]
    [SerializeField, Min(0f)] private float blockedGiveUpTime = 2f;

    public float HpScalingExponent => hpScalingExponent;
    public float DefenseScale => defenseScale;
    public int MinimumDamage => minimumDamage;
    public float WoundedRatio => woundedRatio;
    public float BaseAttackInterval => baseAttackInterval;
    public float AttackSpeedScale => attackSpeedScale;
    public float FrontMaxAngle => frontMaxAngle;
    public float RearMinAngle => rearMinAngle;
    public float TargetSearchInterval => targetSearchInterval;
    public float BlockedWaitTime => blockedWaitTime;
    public float BlockedGiveUpTime => blockedGiveUpTime;
}
