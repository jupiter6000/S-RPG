
using UnityEngine;

// Charge at runtime for one Cavalry unit: buildup progress and whether it is
// fully charged (runtime state, 17.3).
public class ChargeRuntime : PassiveSkillRuntime
{
    private readonly ChargeDefinition definition;

    public ChargeRuntime(ChargeDefinition definition)
    {
        this.definition = definition;
    }

    // Seconds of continuous movement so far.
    public float Buildup { get; private set; }

    public bool IsCharged { get; private set; }

    // 0..1, for presentation.
    public float BuildupProgress => definition.BuildupSeconds > 0f
        ? Mathf.Clamp01(Buildup / definition.BuildupSeconds)
        : 1f;

    // ChargeShock of the last charged attack (applied to morale from M3).
    public float LastChargeShock { get; private set; }

    public override void Tick(float deltaTime)
    {
        // Paused (deltaTime 0): nothing changes. Full charge never expires.
        if (IsCharged || deltaTime <= 0f)
            return;

        if (Owner.IsMoving)
        {
            Buildup += deltaTime;

            if (Buildup >= definition.BuildupSeconds)
            {
                Buildup = definition.BuildupSeconds;
                IsCharged = true;
                Debug.Log($"[CHARGE] {Owner.name} is fully charged");
            }
        }
        else if (Buildup > 0f)
        {
            // Stopping before fully charged resets the buildup.
            Buildup = 0f;
        }
    }

    protected override void OnAttackResolved(AttackResult result)
    {
        if (!IsCharged)
        {
            // Attacking before fully charged resets the buildup.
            Buildup = 0f;
            return;
        }

        // The first successful attack after buildup consumes the charge.
        LastChargeShock = definition.GetChargeShock(result.Direction);
        IsCharged = false;
        Buildup = 0f;

        Debug.Log(
            $"[CHARGE] {Owner.name} charges {result.Target.name} from the {result.Direction}: " +
            $"ChargeShock {LastChargeShock:0.#} (morale is applied from M3)"
        );
    }
}
