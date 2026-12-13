
using UnityEngine;

// Focus Fire at runtime for one Archer. Holds the focused target and the
// number of consecutive successful hits on it (runtime state, 17.3).
public class FocusFireRuntime : PassiveSkillRuntime
{
    private readonly FocusFireDefinition definition;

    private ArmyController focusTarget;
    private int consecutiveHits;

    public FocusFireRuntime(FocusFireDefinition definition)
    {
        this.definition = definition;
    }

    // The focused target, or null.
    public ArmyController FocusTarget => focusTarget;

    // Stacks the NEXT hit on the focused target will use.
    public int Stacks => focusTarget != null
        ? Mathf.Min(consecutiveHits, definition.MaxStacks)
        : 0;

    public override float GetOutgoingDamageMultiplier(ArmyController target)
    {
        if (target == null || target != focusTarget)
            return 1f;

        return 1f + definition.DamageBonusPerStackPercent / 100f * Stacks;
    }

    public override void Tick(float deltaTime)
    {
        // Switching or losing the current target resets Focus Fire (9.2, 11.8).
        if (focusTarget == null)
            return;

        if (focusTarget.IsDead || Owner.CurrentTarget != focusTarget)
            Reset("target changed or lost");
    }

    protected override void OnAttackResolved(AttackResult result)
    {
        if (result.Target != focusTarget)
        {
            focusTarget = result.Target;
            consecutiveHits = 0;
        }

        // Stacks used by this hit = consecutive hits before it (first hit: 0).
        int usedStacks = Stacks;

        // Capped, so the count never grows past what can be used.
        consecutiveHits = Mathf.Min(consecutiveHits + 1, definition.MaxStacks);

        if (usedStacks > 0)
        {
            Debug.Log(
                $"[FOCUS FIRE] {Owner.name} x{usedStacks} on {result.Target.name} " +
                $"(+{definition.DamageBonusPerStackPercent * usedStacks:0.#}%)"
            );
        }
    }

    // Moving resets the stacks, even if the Archer comes back to the same target.
    protected override void OnMoved(ArmyController army, Vector3Int from, Vector3Int to)
    {
        if (focusTarget != null)
            Reset("moved");
    }

    private void Reset(string reason)
    {
        if (consecutiveHits > 1)
            Debug.Log($"[FOCUS FIRE] {Owner.name} stacks reset ({reason})");

        focusTarget = null;
        consecutiveHits = 0;
    }
}
