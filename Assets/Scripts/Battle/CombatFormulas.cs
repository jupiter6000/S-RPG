
using UnityEngine;

// All combat math in one place, so it is easy to read, tune and test.
public static class CombatFormulas
{
    // Seconds between attacks at Speed 0.
    public const float BaseAttackInterval = 5f;

    // Placeholder until the real attack formula is written.
    // Attack is calculated here, not stored on the unit.
    public const int PlaceholderAttack = 20;

    // Speed is a percentage bonus to attack rate:
    //     interval = 5 / (1 + Speed / 100)
    // Speed 0 = 5 s, 100 = 2.5 s, 233 = 1.5 s. Never reaches 0.
    public static float AttackInterval(float speed)
    {
        return BaseAttackInterval / (1f + Mathf.Max(0f, speed) / 100f);
    }

    // Attack value used for damage. Fixed for testing.
    public static int GetAttack(ArmyController attacker)
    {
        return PlaceholderAttack;
    }

    // Damage = Attack - Defense, at least 1.
    public static int Damage(int attack, float defense)
    {
        return Mathf.Max(1, attack - Mathf.RoundToInt(defense));
    }
}
