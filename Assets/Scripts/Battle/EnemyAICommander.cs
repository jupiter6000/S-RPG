
using System.Collections.Generic;
using UnityEngine;

// Phase 1 enemy AI (Project Context 3.2, 17.7, 18).
//
// Only issues commands, using the same rules as the player: when an enemy
// unit is Idle and has no valid target within its SearchRange, it gets an
// Attack command on the nearest player unit anywhere on the battlefield.
// It never changes HP, morale, damage or EXP.
public class EnemyAICommander : MonoBehaviour
{
    [SerializeField] private ArmyFaction aiFaction = ArmyFaction.Enemy;

    private float timer;
    private readonly List<ArmyController> aiUnits = new();
    private readonly List<ArmyController> opponents = new();

    private void Update()
    {
        if (BattleEndController.IsBattleOver || Time.timeScale <= 0f)
            return;

        timer -= Time.deltaTime;

        if (timer > 0f)
            return;

        aiUnits.Clear();
        opponents.Clear();

        foreach (ArmyController unit in FindObjectsByType<ArmyController>(FindObjectsSortMode.None))
        {
            if (!unit.IsOnBattlefield || unit.Commands == null)
                continue;

            if (unit.Faction == aiFaction)
                aiUnits.Add(unit);
            else
                opponents.Add(unit);
        }

        if (aiUnits.Count == 0)
            return;

        timer = aiUnits[0].Config.TargetSearchInterval;

        foreach (ArmyController unit in aiUnits)
        {
            if (unit.State != UnitState.Idle)
                continue;

            // A target within SearchRange is picked up by the unit's own
            // auto engagement; the AI only steps in when there is none.
            if (TargetSelector.Select(unit, opponents, TargetSelector.Mode.AutoEngage) != null)
                continue;

            ArmyController nearest = TargetSelector.SelectNearestAnywhere(unit, opponents);

            if (nearest != null && unit.Commands.CommandAttack(nearest))
                Debug.Log($"[AI] {unit.name} attacks {nearest.name}");
        }
    }
}
