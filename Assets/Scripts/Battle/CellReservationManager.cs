using System.Collections.Generic;
using UnityEngine;

public class CellReservationManager : MonoBehaviour
{
    public static CellReservationManager Instance { get; private set; }

    // A cell is owned by exactly one Army, whether occupied or reserved.
    private readonly Dictionary<Vector3Int, ArmyController> cellOwners = new();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("Multiple CellReservationManager instances found.");
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // Register the cell initially occupied by an Army.
    public bool RegisterArmy(ArmyController army, Vector3Int cell)
    {
        if (army == null)
            return false;

        if (cellOwners.TryGetValue(cell, out ArmyController owner))
        {
            // Remove stale entries left by destroyed Unity objects.
            if (owner == null)
            {
                cellOwners.Remove(cell);
            }
            else if (owner != army)
            {
                Debug.LogWarning(
                    $"Cannot register {army.name}: cell {cell} is already owned by {owner.name}."
                );
                return false;
            }
        }

        cellOwners[cell] = army;
        return true;
    }

    // A cell is available only when unowned or already owned by this Army.
    public bool IsCellAvailable(Vector3Int cell, ArmyController army)
    {
        if (army == null)
            return false;

        if (!cellOwners.TryGetValue(cell, out ArmyController owner))
            return true;

        if (owner == null)
        {
            cellOwners.Remove(cell);
            return true;
        }

        return owner == army;
    }

    // Reserve a single cell ahead of the Army (rolling reservation).
    // Armies reserve only the next cell they step into, so a long
    // route does not lock tiles that other Armies need.
    public bool TryReserveCell(ArmyController army, Vector3Int cell)
    {
        if (!IsCellAvailable(cell, army))
            return false;

        cellOwners[cell] = army;
        return true;
    }

    // Transfer ownership when the Army physically reaches its next cell.
    // The destination must already be reserved by this Army.
    public bool EnterCell(
        ArmyController army,
        Vector3Int oldCell,
        Vector3Int newCell)
    {
        if (army == null)
            return false;

        if (!cellOwners.TryGetValue(oldCell, out ArmyController oldOwner) ||
            oldOwner != army)
        {
            Debug.LogError(
                $"{army.name}: cannot leave {oldCell}; it does not own that cell."
            );
            return false;
        }

        if (!cellOwners.TryGetValue(newCell, out ArmyController newOwner) ||
            newOwner != army)
        {
            Debug.LogError(
                $"{army.name}: cannot enter {newCell}; it has not reserved that cell."
            );
            return false;
        }

        if (oldCell == newCell)
            return true;

        // The destination remains owned by this Army, now as its occupied cell.
        cellOwners.Remove(oldCell);
        return true;
    }

    // Release future path reservations but keep the current occupied cell.
    public void ReleaseFutureReservations(ArmyController army)
    {
        if (army == null)
            return;

        List<Vector3Int> cellsToRemove = new();

        foreach (KeyValuePair<Vector3Int, ArmyController> pair in cellOwners)
        {
            if (pair.Value == army && pair.Key != army.CurrentCell)
            {
                cellsToRemove.Add(pair.Key);
            }
        }

        foreach (Vector3Int cell in cellsToRemove)
        {
            cellOwners.Remove(cell);
        }
    }

    // Release every cell owned or reserved by this Army.
    public void ReleaseAll(ArmyController army)
    {
        if (army == null)
            return;

        List<Vector3Int> cellsToRemove = new();

        foreach (KeyValuePair<Vector3Int, ArmyController> pair in cellOwners)
        {
            if (pair.Value == army)
            {
                cellsToRemove.Add(pair.Key);
            }
        }

        foreach (Vector3Int cell in cellsToRemove)
        {
            cellOwners.Remove(cell);
        }
    }

    // Return all occupied and reserved cells belonging to other Armies.
    public HashSet<Vector3Int> GetBlockedCells(ArmyController requestingArmy)
    {
        HashSet<Vector3Int> blocked = new();
        List<Vector3Int> staleCells = new();

        foreach (KeyValuePair<Vector3Int, ArmyController> pair in cellOwners)
        {
            if (pair.Value == null)
            {
                staleCells.Add(pair.Key);
            }
            else if (pair.Value != requestingArmy)
            {
                blocked.Add(pair.Key);
            }
        }

        // Clean up destroyed Army references.
        foreach (Vector3Int cell in staleCells)
        {
            cellOwners.Remove(cell);
        }

        return blocked;
    }
}
