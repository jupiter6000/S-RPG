
using UnityEngine;

// Engaged at runtime. The slow lives on the TARGET as a timed effect,
// keyed by the EngagedDefinition, so it never stacks (not even from two
// Guards): a new hit only refreshes the remaining duration.
public class EngagedRuntime : PassiveSkillRuntime
{
    private readonly EngagedDefinition definition;

    public EngagedRuntime(EngagedDefinition definition)
    {
        this.definition = definition;
    }

    protected override void OnAttackResolved(AttackResult result)
    {
        if (definition.MeleeOnly && !result.IsMelee)
            return;

        ArmyController target = result.Target;

        if (target == null || target.IsDead || target.Effects == null)
            return;

        bool alreadyEngaged = target.Effects.IsActive(definition);

        target.Effects.Apply(
            definition,
            definition.Duration,
            StatModifier.AddPercent(
                StatType.Movement,
                -definition.MovementPenaltyPercent / 100f,
                definition
            )
        );

        Debug.Log(
            alreadyEngaged
                ? $"[ENGAGED] {target.name} refreshed by {Owner.name} ({definition.Duration:0.#}s)"
                : $"[ENGAGED] {target.name} slowed {definition.MovementPenaltyPercent:0.#}% " +
                  $"by {Owner.name} for {definition.Duration:0.#}s. " +
                  $"Movement: {target.Stats.Get(StatType.Movement):0.##}"
        );
    }
}
