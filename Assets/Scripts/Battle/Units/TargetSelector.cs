
using System.Collections.Generic;

// Target selection for auto engagement (Project Context 11.3).
// Pure logic: give it a unit and the candidate enemies, get the best target.
public static class TargetSelector
{
    public enum Mode
    {
        // Idle / Engaged / after losing a target: priorities 1, 2 and 3.
        AutoEngage,

        // Holding: only targets already within attack range (priority 1).
        AttackRangeOnly
    }

    // Is this unit a target `self` may attack? Routed units still on the
    // battlefield are valid; eliminated or departed units are not.
    public static bool IsValidTarget(ArmyController self, ArmyController target)
    {
        return target != null &&
               target != self &&
               target.isActiveAndEnabled &&
               target.IsOnBattlefield &&
               target.Faction != self.Faction;
    }

    // Highest-priority target, or null. Priority:
    //   1) nearest within attack range
    //   2) nearest out of attack range but within search range
    //   3) nearest out of range that is actively attacking `self`
    // Ties: nearer, then lower HP, then smaller battle unit ID.
    public static ArmyController Select(
        ArmyController self,
        IEnumerable<ArmyController> candidates,
        Mode mode)
    {
        ArmyController best = null;
        int bestTier = int.MaxValue;
        int bestDistance = int.MaxValue;

        foreach (ArmyController enemy in candidates)
        {
            if (!IsValidTarget(self, enemy))
                continue;

            int distance = CombatFormulas.GridDistance(self.CurrentCell, enemy.CurrentCell);
            int tier = GetTier(self, enemy, distance, mode);

            if (tier == int.MaxValue)
                continue;

            if (best == null || IsBetter(tier, distance, enemy, bestTier, bestDistance, best))
            {
                best = enemy;
                bestTier = tier;
                bestDistance = distance;
            }
        }

        return best;
    }

    // Enemy AI (3.2): the nearest enemy anywhere on the battlefield.
    // Same tie-breakers as Select.
    public static ArmyController SelectNearestAnywhere(
        ArmyController self,
        IEnumerable<ArmyController> candidates)
    {
        ArmyController best = null;
        int bestDistance = int.MaxValue;

        foreach (ArmyController enemy in candidates)
        {
            if (!IsValidTarget(self, enemy))
                continue;

            int distance = CombatFormulas.GridDistance(self.CurrentCell, enemy.CurrentCell);

            if (best == null || IsBetter(0, distance, enemy, 0, bestDistance, best))
            {
                best = enemy;
                bestDistance = distance;
            }
        }

        return best;
    }

    private static int GetTier(ArmyController self, ArmyController enemy, int distance, Mode mode)
    {
        if (distance <= self.AttackRange)
            return 1;

        if (mode == Mode.AttackRangeOnly)
            return int.MaxValue;

        if (distance <= self.SearchRange)
            return 2;

        if (enemy.IsActivelyAttacking(self))
            return 3;

        return int.MaxValue;
    }

    private static bool IsBetter(
        int tier, int distance, ArmyController enemy,
        int bestTier, int bestDistance, ArmyController best)
    {
        if (tier != bestTier)
            return tier < bestTier;

        if (distance != bestDistance)
            return distance < bestDistance;

        if (enemy.CurrentHP != best.CurrentHP)
            return enemy.CurrentHP < best.CurrentHP;

        return enemy.BattleUnitId < best.BattleUnitId;
    }
}
