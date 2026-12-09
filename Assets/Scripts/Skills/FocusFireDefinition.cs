
using UnityEngine;

// Archer passive: consecutive hits on the same target deal more damage.
// Switching target resets the bonus.
[CreateAssetMenu(
    fileName = "FocusFire",
    menuName = "SRPG/Skills/Focus Fire"
)]
public class FocusFireDefinition : PassiveSkillDefinition
{
    [Tooltip("Damage bonus per consecutive hit, in percent.")]
    [SerializeField, Min(0f)] private float damageBonusPerStackPercent = 2f;

    [SerializeField, Min(1)] private int maxStacks = 10;

    public float DamageBonusPerStackPercent => damageBonusPerStackPercent;
    public int MaxStacks => maxStacks;
}
