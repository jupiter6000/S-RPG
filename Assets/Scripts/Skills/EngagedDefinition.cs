
using UnityEngine;

// Guard passive: a successful melee attack slows the target.
// Does not stack. Ends a few seconds after the Guard's last hit.
[CreateAssetMenu(
    fileName = "Engaged",
    menuName = "SRPG/Skills/Engaged"
)]
public class EngagedDefinition : PassiveSkillDefinition
{
    [Tooltip("Target movement reduction, in percent.")]
    [SerializeField, Range(0f, 100f)] private float movementPenaltyPercent = 30f;

    [Tooltip("Seconds after the Guard's last successful attack before Engaged ends.")]
    [SerializeField, Min(0f)] private float durationAfterLastHit = 2f;

    public float MovementPenaltyPercent => movementPenaltyPercent;
    public float DurationAfterLastHit => durationAfterLastHit;
}
