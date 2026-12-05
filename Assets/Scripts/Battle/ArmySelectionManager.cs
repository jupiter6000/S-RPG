
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class ArmySelectionManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private GridManager gridManager;

    private ArmyController selectedArmy;

    public ArmyController SelectedArmy => selectedArmy;

    private void Awake()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    private void Update()
    {
        // Left mouse button: Select Player Army.
        if (Input.GetMouseButtonDown(0))
        {
            HandleLeftClick();
        }

        // Right mouse button: Move or select target.
        if (Input.GetMouseButtonDown(1))
        {
            HandleRightClick();
        }
    }

    private bool TryGetMouseWorldPosition(out Vector3 worldPosition)
    {
        worldPosition = Vector3.zero;

        if (mainCamera == null)
            return false;

        Vector3 screenPosition = Input.mousePosition;

        screenPosition.z = Mathf.Abs(
            mainCamera.transform.position.z
        );

        worldPosition = mainCamera.ScreenToWorldPoint(
            screenPosition
        );

        worldPosition.z = 0f;

        return true;
    }

    private bool IsPointerOverUI()
    {
        return EventSystem.current != null &&
               EventSystem.current.IsPointerOverGameObject();
    }

    private ArmyController GetArmyUnderMouse(
        Vector3 worldPosition)
    {
        Collider2D hitCollider =
            Physics2D.OverlapPoint(worldPosition);

        if (hitCollider == null)
            return null;

        return hitCollider.GetComponentInParent<ArmyController>();
    }

    // ==========================================
    // LEFT CLICK: SELECT PLAYER ARMY
    // ==========================================

    private void HandleLeftClick()
    {
        if (IsPointerOverUI())
            return;

        if (!TryGetMouseWorldPosition(out Vector3 worldPosition))
            return;

        ArmyController clickedArmy =
            GetArmyUnderMouse(worldPosition);

        if (clickedArmy == null)
            return;

        // Only Player armies can be selected.
        if (clickedArmy.Faction != ArmyFaction.Player)
            return;

        SelectArmy(clickedArmy);
    }

    private void SelectArmy(ArmyController army)
    {
        if (selectedArmy == army)
            return;

        DeselectArmy();

        selectedArmy = army;
        selectedArmy.SetSelected(true);

        Debug.Log(
            $"Selected: {selectedArmy.name} | " +
            $"HP: {selectedArmy.CurrentHP}"
        );
    }

    private void DeselectArmy()
    {
        if (selectedArmy == null)
            return;

        selectedArmy.SetSelected(false);
        selectedArmy = null;
    }

    // ==========================================
    // RIGHT CLICK: MOVE OR SELECT ENEMY TARGET
    // ==========================================

    private void HandleRightClick()
    {
        if (IsPointerOverUI())
            return;

        if (selectedArmy == null)
        {
            Debug.Log("Select a Player Army first.");
            return;
        }

        if (selectedArmy.Faction != ArmyFaction.Player)
            return;

        if (!TryGetMouseWorldPosition(out Vector3 worldPosition))
            return;

        ArmyController clickedArmy =
            GetArmyUnderMouse(worldPosition);

        // Right-click an Enemy Army: Set attack target.
        if (clickedArmy != null)
        {
            if (clickedArmy.Faction == ArmyFaction.Enemy)
            {
                SetEnemyTarget(clickedArmy);
                return;
            }

            // Right-click another Player Army: Do nothing.
            return;
        }

        // Right-click Ground: Move to destination.
        MoveSelectedArmy(worldPosition);
    }

    private void SetEnemyTarget(ArmyController enemy)
    {
        if (selectedArmy == null || enemy == null)
            return;

        selectedArmy.SetAttackTarget(enemy);

        Debug.Log(
            $"{selectedArmy.name} selected target: {enemy.name}"
        );
    }

    private void MoveSelectedArmy(Vector3 worldPosition)
    {
        // Stop the previous movement.
        selectedArmy.StopMovement();
        
        //Clear the previous target
        selectedArmy.ClearAttackTarget();

        Vector3Int startCell =
            gridManager.WorldToCell(
                selectedArmy.transform.position
            );

        Vector3Int targetCell =
            gridManager.WorldToCell(worldPosition);

        if (!gridManager.IsWalkable(targetCell))
        {
            Debug.Log($"Invalid destination: {targetCell}");
            return;
        }

        // Collect occupied cells.
        HashSet<Vector3Int> blockedCells =
            new HashSet<Vector3Int>();

        ArmyController[] allArmies =
            FindObjectsByType<ArmyController>(
                FindObjectsSortMode.None
            );

        foreach (ArmyController army in allArmies)
        {
            if (army == selectedArmy)
                continue;

            blockedCells.Add(army.CurrentCell);
        }

        // Find path using A*.
        List<Vector3Int> path =
            GridPathfinder.FindPath(
                gridManager,
                startCell,
                targetCell,
                blockedCells
            );

        if (path == null || path.Count < 2)
        {
            Debug.Log(
                $"No valid path: {startCell} -> {targetCell}"
            );
            return;
        }

        // A movement command replaces the previous target.
        selectedArmy.ClearAttackTarget();

        Debug.Log(
            $"Move command: {selectedArmy.name} -> {targetCell}"
        );

        selectedArmy.MoveAlongPath(path, gridManager);
    }
}
