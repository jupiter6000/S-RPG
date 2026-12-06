
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class ArmyController : MonoBehaviour
{
    [Header("Army Data")]
    [SerializeField] private ArmyData armyData;

    [Header("Movement")]
    [SerializeField] private float movementSpeed = 3.5f;

    [Header("Enemy AI")]
    [SerializeField] private bool autoAcquireTarget = true;
    [SerializeField] private float targetSearchInterval = 1f;

    private SpriteRenderer spriteRenderer;
    private GridManager gridManager;

    private Coroutine movementCoroutine;
    private Coroutine combatCoroutine;

    private Color factionColor;
    private bool isSelected;
    private bool isDead;
    private float targetSearchTimer;

    public ArmyFaction Faction { get; private set; }
    public Vector3Int CurrentCell { get; private set; }
    public int CurrentHP { get; private set; }
    public int MaxHP => armyData.MaxHP;

    public ArmyData Data => armyData;
    public bool IsSelected => isSelected;
    public bool IsMoving => movementCoroutine != null;
    public ArmyController CurrentTarget { get; private set; }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        // Enemy armies automatically acquire a nearby Player army.
        if (Faction == ArmyFaction.Enemy &&
            autoAcquireTarget &&
            CurrentTarget == null &&
            !isDead)
        {
            targetSearchTimer -= Time.deltaTime;

            if (targetSearchTimer <= 0f)
            {
                SearchForTarget();
                targetSearchTimer = Mathf.Max(0.1f, targetSearchInterval);
            }
        }
    }

    public void Initialize(
        ArmyData data,
        ArmyFaction faction,
        Vector3Int cell,
        GridManager manager)
    {
        if (data == null || manager == null)
        {
            Debug.LogError(
                "Army initialization failed: Missing data or GridManager."
            );
            return;
        }

        if (CellReservationManager.Instance == null)
        {
            Debug.LogError(
                "Army initialization failed: CellReservationManager is missing from the scene."
            );
            return;
        }

        armyData = data;
        Faction = faction;
        gridManager = manager;

        CurrentCell = cell;
        if (!CellReservationManager.Instance.RegisterArmy(this, CurrentCell))
        {
            Debug.LogError($"{name} could not register its starting cell.");
            return;
        }
        CurrentHP = armyData.MaxHP;

        transform.position = gridManager.CellToWorld(cell);

        factionColor = faction == ArmyFaction.Player
            ? Color.blue
            : Color.red;

        spriteRenderer.color = isSelected
            ? Color.yellow
            : factionColor;

        gameObject.name = $"{faction}_{armyData.ArmyName}";
        targetSearchTimer = Mathf.Max(0.1f, targetSearchInterval);
    }

    // ==========================================
    // SELECTION
    // ==========================================

    public void SetSelected(bool selected)
    {
        isSelected = selected;

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        spriteRenderer.color = selected
            ? Color.yellow
            : factionColor;
    }

    // ==========================================
    // MOVEMENT
    // ==========================================

    public void StopMovement()
    {
        if (movementCoroutine != null)
        {
            StopCoroutine(movementCoroutine);
            movementCoroutine = null;
        }

        if (CellReservationManager.Instance != null)
        {
            CellReservationManager.Instance.ReleaseFutureReservations(this);
        }


        // Đưa sprite về ô cuối cùng đã đến.
        if (gridManager != null)
        {
            transform.position = gridManager.CellToWorld(CurrentCell);
        }
    }

    public void MoveAlongPath(
        List<Vector3Int> path,
        GridManager manager)
    {
        if (isDead || path == null || path.Count < 2 || manager == null)
            return;

        if (CellReservationManager.Instance == null)
        {
            Debug.LogError("Cannot move Army: CellReservationManager is missing.");
            return;
        }

        // Cancel the previous route first. This releases its future
        // reservations but keeps the cell currently occupied by this Army.
        StopMovement();

        gridManager = manager;

        if (path[0] != CurrentCell)
        {
            Debug.LogWarning(
                $"{name}: Path starts at {path[0]}, but Army is at {CurrentCell}."
            );
            return;
        }

        // Reserve the complete route before starting interpolation.
        if (!CellReservationManager.Instance.TryReservePath(this, path))
        {
            Debug.Log(
                $"{name}: Movement rejected because one or more cells are reserved."
            );
            return;
        }

        movementCoroutine = StartCoroutine(MoveRoutine(path));
    }

    private IEnumerator MoveRoutine(List<Vector3Int> path)
    {
        for (int i = 1; i < path.Count; i++)
        {
            Vector3Int nextCell = path[i];
            Vector3 targetPosition = gridManager.CellToWorld(nextCell);

            while (Vector3.Distance(transform.position, targetPosition) > 0.01f)
            {
                transform.position = Vector3.MoveTowards(
                    transform.position,
                    targetPosition,
                    movementSpeed * Time.deltaTime
                );

                yield return null;
            }

            Vector3Int previousCell = CurrentCell;

            // The destination must still be reserved by this Army.
            // Transfer the cell ownership before committing the visual position.
            if (CellReservationManager.Instance == null ||
                !CellReservationManager.Instance.EnterCell(
                    this,
                    previousCell,
                    nextCell))
            {
                Debug.LogError(
                    $"{name}: Failed to enter reserved cell {nextCell}. Movement stopped."
                );

                movementCoroutine = null;

                if (CellReservationManager.Instance != null)
                {
                    CellReservationManager.Instance.ReleaseFutureReservations(this);
                }

                transform.position = gridManager.CellToWorld(CurrentCell);
                yield break;
            }

            CurrentCell = nextCell;
            transform.position = targetPosition;
        }

        movementCoroutine = null;
    }

    // ==========================================
    // TARGETING
    // ==========================================

    public void SetAttackTarget(ArmyController target)
    {
        if (isDead || target == null || target == this)
            return;

        if (target.Faction == Faction || target.isDead)
            return;

        ClearAttackTarget();

        StopMovement();

        CurrentTarget = target;

        Debug.Log(
            $"{gameObject.name} target set to {target.gameObject.name}"
        );

        combatCoroutine = StartCoroutine(CombatRoutine());
    }

    public void ClearAttackTarget()
    {
        if (combatCoroutine != null)
        {
            StopCoroutine(combatCoroutine);
            combatCoroutine = null;
        }

        CurrentTarget = null;
    }

    private void SearchForTarget()
    {
        ArmyController[] allArmies =
            FindObjectsByType<ArmyController>(
                FindObjectsSortMode.None
            );

        ArmyController nearestTarget = null;
        int shortestDistance = int.MaxValue;

        foreach (ArmyController army in allArmies)
        {
            if (army == null || army == this || army.isDead)
                continue;

            if (army.Faction == Faction)
                continue;

            int distance = GridDistance(
                CurrentCell,
                army.CurrentCell
            );

            if (distance < shortestDistance)
            {
                shortestDistance = distance;
                nearestTarget = army;
            }
        }

        if (nearestTarget != null)
        {
            SetAttackTarget(nearestTarget);
        }
    }

    // ==========================================
    // AUTO COMBAT
    // ==========================================

    private IEnumerator CombatRoutine()
    {
        while (CurrentTarget != null && !isDead)
        {
            if (CurrentTarget.isDead)
            {
                CurrentTarget = null;
                combatCoroutine = null;
                yield break;
            }

            // Already within attack range.
            if (IsTargetInAttackRange(CurrentTarget))
            {
                if (movementCoroutine != null)
                {
                    StopMovement();
                }

                AttackTarget(CurrentTarget);

                yield return new WaitForSeconds(
                    Mathf.Max(0.1f, armyData.AttackInterval)
                );
            }
            else
            {
                // Find a reachable cell within attack range.
                List<Vector3Int> approachPath =
                    FindPathToAttackPosition(CurrentTarget);

                if (approachPath != null &&
                    approachPath.Count >= 2)
                {
                    MoveAlongPath(approachPath, gridManager);

                    if (!IsMoving)
                    {
                        // A reservation conflict may have rejected the route.
                        yield return new WaitForSeconds(0.25f);
                    }
                    else
                    {
                        while (IsMoving && CurrentTarget != null)
                        {
                            yield return null;
                        }
                    }
                }
                else
                {
                    // Retry later if there is currently no route.
                    yield return new WaitForSeconds(0.5f);
                }
            }
        }

        combatCoroutine = null;
    }

    private bool IsTargetInAttackRange(ArmyController target)
    {
        int distance = GridDistance(
            CurrentCell,
            target.CurrentCell
        );

        return distance <= armyData.AttackRange;
    }

    private int GridDistance(Vector3Int a, Vector3Int b)
    {
        return Mathf.Max(
            Mathf.Abs(a.x - b.x),
            Mathf.Abs(a.y - b.y)
        );
    }

    private List<Vector3Int> FindPathToAttackPosition(
        ArmyController target)
    {
        HashSet<Vector3Int> blockedCells =
            GetBlockedCells();

        List<Vector3Int> bestPath = null;

        int range = Mathf.Max(1, armyData.AttackRange);

        // Search all cells around the target that are
        // within this Army's attack range.
        for (int x = -range; x <= range; x++)
        {
            for (int y = -range; y <= range; y++)
            {
                Vector3Int candidate =
                    target.CurrentCell + new Vector3Int(x, y, 0);

                if (!gridManager.IsWalkable(candidate))
                    continue;

                if (blockedCells.Contains(candidate))
                    continue;

                if (GridDistance(candidate, target.CurrentCell) > range)
                    continue;

                List<Vector3Int> path =
                    GridPathfinder.FindPath(
                        gridManager,
                        CurrentCell,
                        candidate,
                        blockedCells
                    );

                if (path == null)
                    continue;

                if (bestPath == null ||
                    path.Count < bestPath.Count)
                {
                    bestPath = path;
                }
            }
        }

        return bestPath;
    }

    private HashSet<Vector3Int> GetBlockedCells()
    {
        if (CellReservationManager.Instance == null)
            return new HashSet<Vector3Int>();

        return CellReservationManager.Instance.GetBlockedCells(this);
    }

    private void AttackTarget(ArmyController target)
    {
        if (target == null || target.isDead)
            return;

        int damage = Mathf.Max(
            1,
            armyData.Attack - target.armyData.Defense
        );

        Debug.Log(
            $"{gameObject.name} attacks {target.gameObject.name} " +
            $"for {damage} damage."
        );

        target.TakeDamage(damage);
    }

    // ==========================================
    // DAMAGE AND DEATH
    // ==========================================

    public void TakeDamage(int damage)
    {
        if (isDead)
            return;

        damage = Mathf.Max(0, damage);

        CurrentHP = Mathf.Max(0, CurrentHP - damage);

        Debug.Log(
            $"{gameObject.name} takes {damage} damage. " +
            $"HP: {CurrentHP}/{armyData.MaxHP}"
        );

        if (CurrentHP <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        ClearAttackTarget();
        StopMovement();

        if (CellReservationManager.Instance != null)
        {
            CellReservationManager.Instance.ReleaseAll(this);
        }

        Debug.Log($"{gameObject.name} has been defeated.");

        Destroy(gameObject);
    }
}
