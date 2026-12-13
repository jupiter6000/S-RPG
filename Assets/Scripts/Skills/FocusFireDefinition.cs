
using UnityEngine;

// Archer passive (Project Context 9.2): consecutive successful attacks on the
// same target deal more damage to that target.
//   Stacks = consecutive hits - 1, up to MaxStacks
//   FocusFireMultiplier = 1 + bonus x Stacks (2% x 10 = +20% max)
// Switching target, losing the target or moving resets the stacks.
// Re-ordering an attack on the SAME target keeps them.
[CreateAssetMenu(
    fileName = "FocusFire",
    menuName = "SRPG/Skills/Focus Fire"
)]
public class FocusFireDefinition : PassiveSkillDefinition
{
    [Tooltip("Damage bonus per stack, in percent.")]
    [SerializeField, Min(0f)] private float damageBonusPerStackPercent = 2f;

    [SerializeField, Min(1)] private int maxStacks = 10;

    public float DamageBonusPerStackPercent => damageBonusPerStackPercent;
    public int MaxStacks => maxStacks;

    public override PassiveSkillRuntime CreateRuntime()
    {
        return new FocusFireRuntime(this);
    }
}
