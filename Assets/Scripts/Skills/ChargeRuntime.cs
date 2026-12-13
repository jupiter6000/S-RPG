
using UnityEngine;

// Charge at runtime for one Cavalry unit: buildup progress and whether it is
// fully charged (ChargeBuildUpProgress, runtime state, 17.3).
public class ChargeRuntime : PassiveSkillRuntime
{
    private readonly ChargeDefinition definition;

    public ChargeRuntime(ChargeDefinition definition)
    {
        this.definition = definition;
    }

    // Seconds of buildup so far (0 .. BuildupSeconds).
    public float Buildup { get; private set; }

    public bool IsCharged { get; private set; }

    // 0..1, for presentation.
    public float BuildupProgress => definition.BuildupSeconds > 0f
        ? Mathf.Clamp01(Buildup / definition.BuildupSeconds)
        : 1f;

    // ChargeShock of the last charged attack.
    public float LastChargeShock { get; private set; }

    // Project Context v1.4, 9.3: Charge builds up automatically in game time,
    // moving or standing still. While the unit is attacking (actively
    // attacking a target, 10.4) the buildup resets to 0 and only runs again
    // once it stops attacking. A full charge stops the timer and never expires.
    public override void Tick(float deltaTime)
    {
        // Paused (deltaTime 0): nothing changes.
        if (IsCharged || deltaTime <= 0f)
            return;

        if (Owner.IsActivelyAttacking(Owner.CurrentTarget))
        {
            Buildup = 0f;
            return;
        }

        Buildup += deltaTime;

        if (Buildup >= definition.BuildupSeconds)
        {
            Buildup = definition.BuildupSeconds;
            IsCharged = true;
            Debug.Log($"[CHARGE] {Owner.name} is fully charged");
        }
    }

    // The first successful attack after buildup consumes the charge; its
    // morale loss is ChargeShock by attack direction (10.5, 10.6).
    public override bool TryConsumeMoraleShock(
        ArmyController target,
        AttackDirection direction,
        out float moraleShock)
    {
        moraleShock = 0f;

        if (!IsCharged)
            return false;

        moraleShock = definition.GetChargeShock(direction);
        LastChargeShock = moraleShock;
        IsCharged = false;
        Buildup = 0f;

        Debug.Log(
            $"[CHARGE] {Owner.name} charges {target.name} from the {direction}: " +
            $"ChargeShock {moraleShock:0.#}"
        );

        return true;
    }

    protected override void OnAttackResolved(AttackResult result)
    {
        // Attacking resets the buildup; a new buildup starts from 0.
        // (A charged hit was already consumed in TryConsumeMoraleShock.)
        Buildup = 0f;
    }
}
