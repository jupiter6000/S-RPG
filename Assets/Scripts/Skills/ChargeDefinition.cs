
using UnityEngine;

// Cavalry passive: after moving long enough without stopping, the next
// successful attack deals bonus morale damage, then the charge is used up.
// Stopping before fully charged resets the buildup to zero.
// The morale bonus is connected in M3.
[CreateAssetMenu(
    fileName = "Charge",
    menuName = "SRPG/Skills/Charge"
)]
public class ChargeDefinition : PassiveSkillDefinition
{
    [Tooltip("Seconds of continuous movement needed to become fully charged.")]
    [SerializeField, Min(0f)] private float buildupSeconds = 5f;

    [Tooltip("Bonus morale damage of the charged attack, in percent.")]
    [SerializeField, Min(0f)] private float moraleBreakBonusPercent = 100f;

    public float BuildupSeconds => buildupSeconds;
    public float MoraleBreakBonusPercent => moraleBreakBonusPercent;
}
