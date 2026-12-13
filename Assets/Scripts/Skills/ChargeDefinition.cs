
using UnityEngine;

// Cavalry passive (Project Context 9.3, 10.5).
// Moving continuously for BuildupSeconds makes the unit fully charged.
// Stopping or attacking before then resets the buildup. A full charge is
// kept (even when stopped, never expires in Phase 1) until the next
// successful attack consumes it. That attack's morale loss is ChargeShock
// (by attack direction); the morale part is applied from M3.
[CreateAssetMenu(
    fileName = "Charge",
    menuName = "SRPG/Skills/Charge"
)]
public class ChargeDefinition : PassiveSkillDefinition
{
    [Tooltip("Seconds of continuous movement needed to become fully charged.")]
    [SerializeField, Min(0f)] private float buildupSeconds = 5f;

    [Header("ChargeShock morale loss (10.5)")]
    [SerializeField, Min(0f)] private float chargeShockFront = 5f;
    [SerializeField, Min(0f)] private float chargeShockFlank = 7f;
    [SerializeField, Min(0f)] private float chargeShockRear = 10f;

    public float BuildupSeconds => buildupSeconds;

    public float GetChargeShock(AttackDirection direction)
    {
        return direction switch
        {
            AttackDirection.Flank => chargeShockFlank,
            AttackDirection.Rear => chargeShockRear,
            _ => chargeShockFront
        };
    }

    public override PassiveSkillRuntime CreateRuntime()
    {
        return new ChargeRuntime(this);
    }
}
