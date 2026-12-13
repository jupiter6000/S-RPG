
using UnityEngine;

// Cavalry passive (Project Context v1.4, 9.3 and 10.5).
// Charge builds up automatically over BuildupSeconds of game time, moving
// or standing still. While attacking, the buildup resets to 0. A full
// charge is kept (never expires in Phase 1) until the next successful
// attack consumes it; that attack's morale loss is ChargeShock by attack
// direction. Then a new buildup starts from 0.
[CreateAssetMenu(
    fileName = "Charge",
    menuName = "SRPG/Skills/Charge"
)]
public class ChargeDefinition : PassiveSkillDefinition
{
    [Tooltip("ChargeBuildUpTime: seconds of game time (not attacking) to become fully charged.")]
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
