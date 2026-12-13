
using System;
using System.Collections.Generic;
using UnityEngine;

// Unit states and commands (Project Context 3.2, 11).
//
// Every unit is always in exactly one state. Player commands and the enemy
// AI only call the Command* methods; both follow the same rules.
//   Idle      - default; searches SearchRange, engages a target it finds
//   Engaged   - automatic attack; does not chase beyond SearchRange
//   Attacking - player Attack order; chases the target anywhere
//   Moving    - player Move order; ignores enemies; then Idle
//   Holding   - H; never moves on its own; attacks within AttackRange
//   Routed    - M3; overrides everything
[RequireComponent(typeof(ArmyController))]
[RequireComponent(typeof(UnitMover))]
public class UnitCommandController : MonoBehaviour
{
    [Header("Debug")]
    [Tooltip("Log every state change of this unit (Hold changes are always logged).")]
    [SerializeField] private bool logStateChanges = false;

    private ArmyController unit;
    private UnitMover mover;

    private float searchTimer;
    private float approachRetryTimer;
    private float retreatRetryTimer;

    // The target's cell when the current approach route was planned.
    private Vector3Int chaseTargetCell;

    private readonly List<ArmyController> enemyBuffer = new();

    public UnitState State { get; private set; } = UnitState.Idle;
    public ArmyController CurrentTarget { get; private set; }

    // Raised with the new state.
    public event Action<UnitCommandController, UnitState> StateChanged;

    private bool IsActive =>
        unit != null && unit.IsOnBattlefield && unit.Stats != null;

    // A Routed unit cannot be commanded (3.2, 10.7).
    private bool CanCommand => IsActive && State != UnitState.Routed;

    private void Awake()
    {
        unit = GetComponent<ArmyController>();
        mover = GetComponent<UnitMover>();
    }

    // ==========================================
    // COMMANDS (player and enemy AI)
    // ==========================================

    public bool CommandMove(Vector3Int cell)
    {
        if (!CanCommand || !mover.MoveTo(cell))
            return false;

        CurrentTarget = null;
        SetState(UnitState.Moving);
        return true;
    }

    public bool CommandAttack(ArmyController target)
    {
        if (!CanCommand || !TargetSelector.IsValidTarget(unit, target))
            return false;

        // Stop at the next tile, then approach the new target.
        mover.RequestStop();
        SetTarget(target);
        SetState(UnitState.Attacking);
        return true;
    }

    // H: hold position, or stop holding if already holding (then Idle).
    public void ToggleHold()
    {
        if (!CanCommand)
            return;

        if (State == UnitState.Holding)
        {
            SetState(UnitState.Idle);
            return;
        }

        // Stop at the next tile and clear the current target.
        CurrentTarget = null;
        mover.RequestStop();
        SetState(UnitState.Holding);
    }

    // Called by ArmyController when the unit is removed from the battle.
    public void OnUnitRemoved()
    {
        CurrentTarget = null;
    }

    // Morale reached Routed (10.7): disengage immediately, drop the target,
    // stop at the next tile and retreat to the nearest map edge.
    public void EnterRouted()
    {
        if (!IsActive || State == UnitState.Routed)
            return;

        CurrentTarget = null;
        mover.RequestStop();
        retreatRetryTimer = 0f;
        SetState(UnitState.Routed);
    }

    // ==========================================
    // QUERIES
    // ==========================================

    // "Actively attacking" (10.4, 11.3): targeting `target` in an attack
    // state, standing still and within attack range. Units only moving
    // toward the target do not count.
    public bool IsActivelyAttacking(ArmyController target)
    {
        if (target == null || CurrentTarget != target || mover.IsMoving)
            return false;

        if (State != UnitState.Engaged &&
            State != UnitState.Attacking &&
            State != UnitState.Holding)
            return false;

        return CombatFormulas.GridDistance(unit.CurrentCell, target.CurrentCell) <= unit.AttackRange;
    }

    // ==========================================
    // UPDATE
    // ==========================================

    private void Update()
    {
        // Orders can be given while paused, but nothing resolves.
        if (!IsActive || Time.timeScale <= 0f)
            return;

        float deltaTime = Time.deltaTime;

        if (State == UnitState.Routed)
        {
            TickRouted(deltaTime);
            return;
        }

        switch (State)
        {
            case UnitState.Idle:
                TickIdle(deltaTime);
                break;

            case UnitState.Engaged:
                TickCombat(deltaTime, chaseAnywhere: false);
                break;

            case UnitState.Attacking:
                TickCombat(deltaTime, chaseAnywhere: true);
                break;

            case UnitState.Moving:
                if (!mover.IsMoving)
                    SetState(UnitState.Idle);
                break;

            case UnitState.Holding:
                TickHolding();
                break;
        }
    }

    private void TickIdle(float deltaTime)
    {
        searchTimer -= deltaTime;

        if (searchTimer > 0f)
            return;

        searchTimer = unit.Config.TargetSearchInterval;

        ArmyController target = TargetSelector.Select(
            unit,
            GetEnemies(),
            TargetSelector.Mode.AutoEngage
        );

        if (target != null)
        {
            SetTarget(target);
            SetState(UnitState.Engaged);
        }
    }

    private void TickCombat(float deltaTime, bool chaseAnywhere)
    {
        ArmyController target = CurrentTarget;

        if (!TargetSelector.IsValidTarget(unit, target))
        {
            Retarget();
            return;
        }

        int distance = CombatFormulas.GridDistance(unit.CurrentCell, target.CurrentCell);

        // Engaged does not chase beyond SearchRange (unless the target is
        // attacking this unit): stop where it is and look for a new target.
        if (!chaseAnywhere &&
            distance > unit.SearchRange &&
            !target.IsActivelyAttacking(unit))
        {
            mover.RequestStop();
            Retarget();
            return;
        }

        if (distance <= unit.AttackRange)
        {
            // Movement and attacking are exclusive: finish the step first.
            if (mover.IsMoving)
            {
                mover.RequestStop();
                return;
            }

            unit.TryAttack(target);
            return;
        }

        // Out of range: approach. Re-plan if the target moved.
        if (mover.IsMoving)
        {
            if (target.CurrentCell != chaseTargetCell)
                mover.RequestStop();

            return;
        }

        approachRetryTimer -= deltaTime;

        if (approachRetryTimer > 0f)
            return;

        List<Vector3Int> path = mover.FindPathToAttackPosition(target, unit.AttackRange);

        if (path != null && path.Count >= 2)
        {
            chaseTargetCell = target.CurrentCell;
            mover.FollowPath(path);
        }
        else
        {
            // No route right now. Retry after one search interval.
            approachRetryTimer = unit.Config.TargetSearchInterval;
        }
    }

    private void TickHolding()
    {
        // Still finishing the step toward the next tile.
        if (mover.IsMoving)
            return;

        // Keep the current target while it is valid and within attack range.
        if (!TargetSelector.IsValidTarget(unit, CurrentTarget) ||
            CombatFormulas.GridDistance(unit.CurrentCell, CurrentTarget.CurrentCell) > unit.AttackRange)
        {
            CurrentTarget = TargetSelector.Select(
                unit,
                GetEnemies(),
                TargetSelector.Mode.AttackRangeOnly
            );
        }

        if (CurrentTarget != null)
            unit.TryAttack(CurrentTarget);
    }

    // Routed (10.7): walk to the nearest map edge tile, ignoring enemies, at
    // the unit's current MovementSPD. On the edge, leave the battlefield.
    private void TickRouted(float deltaTime)
    {
        if (mover.IsMoving)
            return;

        if (unit.Grid.IsOnMapEdge(unit.CurrentCell))
        {
            unit.LeaveBattlefield();
            return;
        }

        retreatRetryTimer -= deltaTime;

        if (retreatRetryTimer > 0f)
            return;

        List<Vector3Int> path = FindPathToNearestEdge();

        if (path != null)
            mover.FollowPath(path);
        else
            retreatRetryTimer = unit.MoraleConfig.RoutedRetreatRetryInterval;
    }

    // Path to the nearest reachable map edge tile, or null.
    private List<Vector3Int> FindPathToNearestEdge()
    {
        List<Vector3Int> edges = unit.Grid.GetMapEdgeCells();
        Vector3Int from = unit.CurrentCell;

        edges.Sort((a, b) =>
            CombatFormulas.GridDistance(from, a).CompareTo(CombatFormulas.GridDistance(from, b)));

        foreach (Vector3Int edge in edges)
        {
            List<Vector3Int> path = mover.FindPathTo(edge);

            if (path != null)
                return path;
        }

        return null;
    }

    // Target lost or invalid: pick a new one (11.5), otherwise Idle (11.6).
    private void Retarget()
    {
        ArmyController next = TargetSelector.Select(
            unit,
            GetEnemies(),
            TargetSelector.Mode.AutoEngage
        );

        if (next != null)
        {
            SetTarget(next);
            SetState(UnitState.Engaged);
            return;
        }

        CurrentTarget = null;
        SetState(UnitState.Idle);
    }

    private void SetTarget(ArmyController target)
    {
        if (CurrentTarget == target)
            return;

        CurrentTarget = target;
        chaseTargetCell = target != null ? target.CurrentCell : unit.CurrentCell;
        approachRetryTimer = 0f;

        if (target != null)
            Debug.Log($"{unit.name} targets {target.name}");
    }

    private void SetState(UnitState newState)
    {
        if (State == newState)
            return;

        UnitState previous = State;
        State = newState;

        if (newState == UnitState.Idle)
            searchTimer = 0f; // search right away

        if (newState == UnitState.Holding)
            Debug.Log($"{unit.name} holds position");
        else if (previous == UnitState.Holding)
            Debug.Log($"{unit.name} stops holding ({newState})");
        else if (logStateChanges)
            Debug.Log($"{unit.name}: {previous} -> {newState}");

        StateChanged?.Invoke(this, newState);
    }

    private List<ArmyController> GetEnemies()
    {
        enemyBuffer.Clear();

        foreach (ArmyController other in FindObjectsByType<ArmyController>(FindObjectsSortMode.None))
        {
            if (other.Faction != unit.Faction)
                enemyBuffer.Add(other);
        }

        return enemyBuffer;
    }
}
