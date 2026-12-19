
using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class ArmySelectionManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private GridManager gridManager;

    [Header("Keys")]
    [Tooltip("Hold position for the selected unit (3.2). Press again to stop holding.")]
    [SerializeField] private KeyCode holdKey = KeyCode.H;

    private ArmyController selectedArmy;

    public ArmyController SelectedArmy => selectedArmy;

    // Raised with the newly selected Army, or null when nothing is selected.
    public event Action<ArmyController> SelectionChanged;

    private void Awake()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        // Real-time with pause is a core rule, so make sure the
        // battle always has a pause controller.
        if (FindAnyObjectByType<BattlePauseController>() == null)
            gameObject.AddComponent<BattlePauseController>();
    }

    private void Update()
    {
        // No orders once the battle has ended, or while the Battle Menu
        // (or later the Tutorial) is open (1.5 4.3.4).
        if (BattleEndController.IsBattleOver || BattlePauseController.IsInputBlocked)
            return;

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

        // H: hold position / stop holding.
        if (Input.GetKeyDown(holdKey) && selectedArmy != null && selectedArmy.Commands != null)
        {
            selectedArmy.Commands.ToggleHold();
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

        // Clicking empty ground clears the selection.
        if (clickedArmy == null)
        {
            DeselectArmy();
            return;
        }

        // Only Player armies can be selected.
        if (clickedArmy.Faction != ArmyFaction.Player)
            return;

        SelectArmy(clickedArmy);
    }

    // Select a Player Army. Used by map clicks, unit cards and hotkeys.
    public void SelectArmy(ArmyController army)
    {
        // Routed units can still be selected, but not commanded (10.2).
        if (army == null || !army.IsOnBattlefield)
            return;

        if (BattleEndController.IsBattleOver || BattlePauseController.IsInputBlocked)
            return;

        if (army.Faction != ArmyFaction.Player)
            return;

        if (selectedArmy == army)
            return;

        DeselectArmy();

        selectedArmy = army;
        selectedArmy.SetSelected(true);
        selectedArmy.Defeated += OnSelectedArmyDefeated;
        selectedArmy.LeftBattlefield += OnSelectedArmyDefeated;

        Debug.Log(
            $"Selected: {selectedArmy.name} | " +
            $"HP: {selectedArmy.CurrentHP}"
        );

        SelectionChanged?.Invoke(selectedArmy);
    }

    public void DeselectArmy()
    {
        if (selectedArmy == null)
            return;

        selectedArmy.Defeated -= OnSelectedArmyDefeated;
        selectedArmy.LeftBattlefield -= OnSelectedArmyDefeated;
        selectedArmy.SetSelected(false);
        selectedArmy = null;

        SelectionChanged?.Invoke(null);
    }

    private void OnSelectedArmyDefeated(ArmyController army)
    {
        if (army == selectedArmy)
            DeselectArmy();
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

        // Attack command: chase the target anywhere (3.2).
        if (selectedArmy.Commands == null || !selectedArmy.Commands.CommandAttack(enemy))
            return;

        Debug.Log(
            $"Attack command: {selectedArmy.name} -> {enemy.name}"
        );
    }

    private void MoveSelectedArmy(Vector3 worldPosition)
    {
        Vector3Int targetCell =
            gridManager.WorldToCell(worldPosition);

        if (!gridManager.IsWalkable(targetCell))
        {
            Debug.Log($"Invalid destination: {targetCell}");
            return;
        }

        // Move command: ignores enemies, then Idle (3.2). The unit plans its
        // own route around occupied tiles; mid-step, it turns at the next tile.
        if (selectedArmy.Commands == null || !selectedArmy.Commands.CommandMove(targetCell))
        {
            Debug.Log(
                $"No valid path: {selectedArmy.CurrentCell} -> {targetCell}"
            );
            return;
        }

        Debug.Log(
            $"Move command: {selectedArmy.name} -> {targetCell}"
        );
    }
}
