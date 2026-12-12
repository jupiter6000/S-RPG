
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Grid movement for one unit (Project Context 8.1, 8.2).
//
// Follows a valid grid path at the unit's current MovementSPD (tiles per
// second, diagonal steps take the same time). Units occupy tiles: each step
// reserves only the next tile, waits if it is taken, tries a detour, and
// gives up after a while (times in BattleBalanceConfig). New orders are
// applied between steps, so a unit never snaps back to the previous tile.
[RequireComponent(typeof(ArmyController))]
public class UnitMover : MonoBehaviour
{
    private ArmyController unit;
    private Coroutine movementCoroutine;

    private Vector3Int destinationCell;
    private Vector3Int pendingDestination;
    private bool hasPendingDestination;
    private bool stopRequested;

    public bool IsMoving => movementCoroutine != null;
    public Vector3Int Destination => destinationCell;

    private void Awake()
    {
        unit = GetComponent<ArmyController>();
    }

    // Walk to a cell. If already walking, finish the current step first and
    // then turn toward the new destination. False when clearly impossible.
    public bool MoveTo(Vector3Int targetCell)
    {
        if (unit.IsDead || unit.Grid == null)
            return false;

        if (!unit.Grid.IsWalkable(targetCell))
            return false;

        if (IsMoving)
        {
            pendingDestination = targetCell;
            hasPendingDestination = true;
            stopRequested = false;
            return true;
        }

        if (targetCell == unit.CurrentCell)
            return true;

        List<Vector3Int> path = FindPathTo(targetCell);

        if (path == null)
            return false;

        FollowPath(path);
        return true;
    }

    // Start walking a path that begins at the current cell.
    public void FollowPath(List<Vector3Int> path)
    {
        if (path == null || path.Count < 2 || unit.IsDead)
            return;

        if (IsMoving)
        {
            // Finish the current step, then take the new route's destination.
            pendingDestination = path[path.Count - 1];
            hasPendingDestination = true;
            stopRequested = false;
            return;
        }

        destinationCell = path[path.Count - 1];
        stopRequested = false;
        hasPendingDestination = false;
        movementCoroutine = StartCoroutine(MoveRoutine(path));
    }

    // Stop at the next tile. Never leaves the unit between two tiles.
    public void RequestStop()
    {
        hasPendingDestination = false;

        if (IsMoving)
            stopRequested = true;
    }

    // Only when the unit is removed from the battle.
    public void HaltImmediately()
    {
        if (movementCoroutine != null)
        {
            StopCoroutine(movementCoroutine);
            movementCoroutine = null;
        }

        stopRequested = false;
        hasPendingDestination = false;

        if (CellReservationManager.Instance != null)
            CellReservationManager.Instance.ReleaseFutureReservations(unit);
    }

    public List<Vector3Int> FindPathTo(Vector3Int targetCell)
    {
        List<Vector3Int> path = GridPathfinder.FindPath(
            unit.Grid,
            unit.CurrentCell,
            targetCell,
            GetBlockedCells()
        );

        return path != null && path.Count >= 2 ? path : null;
    }

    // Shortest path to any free tile within `range` of the target.
    public List<Vector3Int> FindPathToAttackPosition(ArmyController target, int range)
    {
        HashSet<Vector3Int> blockedCells = GetBlockedCells();
        List<Vector3Int> bestPath = null;
        range = Mathf.Max(1, range);

        for (int x = -range; x <= range; x++)
        {
            for (int y = -range; y <= range; y++)
            {
                Vector3Int candidate = target.CurrentCell + new Vector3Int(x, y, 0);

                if (!unit.Grid.IsWalkable(candidate) || blockedCells.Contains(candidate))
                    continue;

                if (CombatFormulas.GridDistance(candidate, target.CurrentCell) > range)
                    continue;

                List<Vector3Int> path = GridPathfinder.FindPath(
                    unit.Grid,
                    unit.CurrentCell,
                    candidate,
                    blockedCells
                );

                if (path != null && (bestPath == null || path.Count < bestPath.Count))
                    bestPath = path;
            }
        }

        return bestPath;
    }

    private HashSet<Vector3Int> GetBlockedCells()
    {
        return CellReservationManager.Instance != null
            ? CellReservationManager.Instance.GetBlockedCells(unit)
            : new HashSet<Vector3Int>();
    }

    private IEnumerator MoveRoutine(List<Vector3Int> path)
    {
        CellReservationManager reservations = CellReservationManager.Instance;

        if (reservations == null)
        {
            Debug.LogError($"{name}: Cannot move, CellReservationManager is missing.");
            movementCoroutine = null;
            yield break;
        }

        BattleBalanceConfig config = unit.Config;
        int index = 1;
        float blockedTimer = 0f;
        float totalBlockedTimer = 0f;

        while (!unit.IsDead)
        {
            // Orders given during the previous step apply here, on a tile.
            if (stopRequested)
                break;

            if (hasPendingDestination)
            {
                hasPendingDestination = false;

                if (pendingDestination == unit.CurrentCell)
                    break;

                List<Vector3Int> newPath = FindPathTo(pendingDestination);

                if (newPath == null)
                {
                    Debug.Log($"{name}: No valid path to {pendingDestination}.");
                    break;
                }

                path = newPath;
                index = 1;
                destinationCell = path[path.Count - 1];
            }

            if (index >= path.Count)
                break;

            Vector3Int nextCell = path[index];

            // Rolling reservation: claim only the next tile.
            if (!reservations.TryReserveCell(unit, nextCell))
            {
                blockedTimer += Time.deltaTime;
                totalBlockedTimer += Time.deltaTime;

                if (totalBlockedTimer >= config.BlockedGiveUpTime)
                {
                    Debug.Log($"{name}: Route to {destinationCell} stayed blocked. Stopping.");
                    break;
                }

                if (blockedTimer >= config.BlockedWaitTime)
                {
                    blockedTimer = 0f;

                    List<Vector3Int> detour = FindPathTo(destinationCell);

                    if (detour != null)
                    {
                        path = detour;
                        index = 1;
                    }
                }

                yield return null;
                continue;
            }

            blockedTimer = 0f;
            totalBlockedTimer = 0f;

            // One step takes 1 / MovementSPD seconds. Read every frame, so
            // slows (e.g. Engaged) apply mid-step. Time.deltaTime is 0 while paused.
            unit.FaceTowards(nextCell);

            Vector3 stepStart = transform.position;
            Vector3 targetPosition = unit.Grid.CellToWorld(nextCell);
            float stepProgress = 0f;

            while (stepProgress < 1f)
            {
                stepProgress += unit.Stats.Get(StatType.Movement) * Time.deltaTime;

                transform.position = Vector3.Lerp(
                    stepStart,
                    targetPosition,
                    Mathf.Min(1f, stepProgress)
                );

                yield return null;
            }

            if (!reservations.EnterCell(unit, unit.CurrentCell, nextCell))
            {
                Debug.LogError($"{name}: Failed to enter reserved cell {nextCell}. Movement stopped.");
                break;
            }

            transform.position = targetPosition;
            index++;
            unit.EnterCell(nextCell);
        }

        reservations.ReleaseFutureReservations(unit);
        transform.position = unit.Grid.CellToWorld(unit.CurrentCell);

        destinationCell = unit.CurrentCell;
        stopRequested = false;
        hasPendingDestination = false;
        movementCoroutine = null;
    }
}
