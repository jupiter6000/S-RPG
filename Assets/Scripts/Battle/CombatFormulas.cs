
using UnityEngine;

// All combat math in one place (Project Context 5, 6.2, 7, 8.3).
// Pure functions: every number comes from the caller or BattleBalanceConfig,
// so they are easy to read, tune and test.
public static class CombatFormulas
{
    // 7.1: AttackRate = 1 + SPD / scale; AttackInterval = base / AttackRate.
    // SPD 0 = 5 s, 50 = 3.33 s, 100 = 2.5 s. Always greater than 0.
    public static float AttackInterval(float speed, BattleBalanceConfig config)
    {
        float attackRate = 1f + Mathf.Max(0f, speed) / config.AttackSpeedScale;
        return config.BaseAttackInterval / attackRate;
    }

    // 5.1: EffectiveATK = BaseATK x (Healthy / MaxHP) ^ exponent.
    // A unit with no Healthy soldiers has no attack.
    public static float EffectiveAttack(
        float baseAttack,
        int healthy,
        int maxHP,
        float exponent)
    {
        if (healthy <= 0 || maxHP <= 0)
            return 0f;

        float healthyRatio = Mathf.Clamp01((float)healthy / maxHP);
        return baseAttack * Mathf.Pow(healthyRatio, exponent);
    }

    // 5.2: EffectiveDEF = max(0, TotalDEF - ArmorPEN). No ArmorPEN in Phase 1.
    public static float EffectiveDefense(float totalDefense, float armorPenetration)
    {
        return Mathf.Max(0f, totalDefense - armorPenetration);
    }

    // 5.4: Damage = EffectiveATK x AttackModifier x FacingModifier x S / (S + EffectiveDEF),
    // where S is the config's defense scale (100). Never negative.
    public static float RawDamage(
        float effectiveAttack,
        float attackModifier,
        float facingModifier,
        float effectiveDefense,
        float defenseScale)
    {
        float raw = effectiveAttack
                    * Mathf.Max(0f, attackModifier)
                    * Mathf.Max(0f, facingModifier)
                    * defenseScale / (defenseScale + Mathf.Max(0f, effectiveDefense));

        return Mathf.Max(0f, raw);
    }

    // 6.2 step 1: round half-up (12.5 -> 13), then apply the minimum damage.
    public static int RoundDamage(float rawDamage, int minimumDamage)
    {
        return Mathf.Max(minimumDamage, Mathf.FloorToInt(rawDamage + 0.5f));
    }

    // 6.1 / 6.2: split integer damage into Wounded and Casualty.
    //   WoundedGain  = Floor(Damage x WoundedRatio)
    //   CasualtyGain = Damage - WoundedGain   (never rounded on its own)
    // So Damage = WoundedGain + CasualtyGain and manpower is conserved.
    public static void SplitDamage(
        int damage,
        float woundedRatio,
        out int woundedGain,
        out int casualtyGain)
    {
        damage = Mathf.Max(0, damage);
        woundedGain = Mathf.Clamp(Mathf.FloorToInt(damage * Mathf.Clamp01(woundedRatio)), 0, damage);
        casualtyGain = damage - woundedGain;
    }

    // 8.3: which side of the defender the attacker is on, from the angle
    // between the defender's facing and the direction to the attacker.
    public static AttackDirection GetAttackDirection(
        Vector2Int defenderFacing,
        Vector3Int defenderCell,
        Vector3Int attackerCell,
        BattleBalanceConfig config)
    {
        Vector2 toAttacker = new Vector2(
            attackerCell.x - defenderCell.x,
            attackerCell.y - defenderCell.y
        );

        if (defenderFacing == Vector2Int.zero || toAttacker == Vector2.zero)
            return AttackDirection.Front;

        float angle = Vector2.Angle(defenderFacing, toAttacker);

        if (angle <= config.FrontMaxAngle)
            return AttackDirection.Front;

        if (angle >= config.RearMinAngle)
            return AttackDirection.Rear;

        return AttackDirection.Flank;
    }

    // The defender's facing modifier stat for that side (5.3).
    public static StatType FacingStat(AttackDirection direction)
    {
        return direction switch
        {
            AttackDirection.Flank => StatType.FlankDamageTaken,
            AttackDirection.Rear => StatType.RearDamageTaken,
            _ => StatType.FrontDamageTaken
        };
    }

    // Grid distance in tiles (8 directions, diagonal = 1).
    public static int GridDistance(Vector3Int a, Vector3Int b)
    {
        return Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
    }
}
