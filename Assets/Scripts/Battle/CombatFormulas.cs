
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

    // Attack side thresholds, measured as the angle between the defender's
    // facing and the direction to the attacker. With 8 directions this gives:
    // front = 3 cells ahead, flank = 2 side cells, rear = 3 cells behind.
    public const float FrontMaxAngle = 60f;
    public const float RearMinAngle = 120f;

    // Which side of the defender the attacker is on.
    public static AttackDirection GetAttackDirection(
        Vector2Int defenderFacing,
        Vector3Int defenderCell,
        Vector3Int attackerCell)
    {
        Vector2 toAttacker = new Vector2(
            attackerCell.x - defenderCell.x,
            attackerCell.y - defenderCell.y
        );

        if (defenderFacing == Vector2Int.zero || toAttacker == Vector2.zero)
            return AttackDirection.Front;

        float angle = Vector2.Angle(defenderFacing, toAttacker);

        if (angle <= FrontMaxAngle)
            return AttackDirection.Front;

        if (angle >= RearMinAngle)
            return AttackDirection.Rear;

        return AttackDirection.Flank;
    }

    // The defender's facing modifier stat for that side.
    public static StatType FacingStat(AttackDirection direction)
    {
        return direction switch
        {
            AttackDirection.Flank => StatType.FlankDamageTaken,
            AttackDirection.Rear => StatType.RearDamageTaken,
            _ => StatType.FrontDamageTaken
        };
    }

    // Damage = (Attack - Defense) x facing multiplier, at least 1.
    public static int Damage(int attack, float defense, float facingMultiplier)
    {
        float raw = (attack - Mathf.RoundToInt(defense)) * Mathf.Max(0f, facingMultiplier);
        // Round half up (7.5 -> 8, 12.5 -> 13), not to even.
        return Mathf.Max(1, Mathf.FloorToInt(raw + 0.5f));
    }
}
