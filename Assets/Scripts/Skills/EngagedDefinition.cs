
using UnityEngine;

// Guard passive: each successful melee hit slows the target's movement.
// Does not stack. Lasts a fixed time, refreshed by every new hit.
[CreateAssetMenu(
    fileName = "Engaged",
    menuName = "SRPG/Skills/Engaged"
)]
public class EngagedDefinition : PassiveSkillDefinition
{
    [Tooltip("Target movement reduction, in percent.")]
    [SerializeField, Range(0f, 100f)] private float movementPenaltyPercent = 30f;

    [Tooltip("Seconds the slow lasts. Each new hit resets it to this value.")]
    [SerializeField, Min(0f)] private float duration = 10.1f;

    [Tooltip("Only melee hits (adjacent) apply Engaged.")]
    [SerializeField] private bool meleeOnly = true;

    public float MovementPenaltyPercent => movementPenaltyPercent;
    public float Duration => duration;
    public bool MeleeOnly => meleeOnly;

    public override PassiveSkillRuntime CreateRuntime()
    {
        return new EngagedRuntime(this);
    }
}
