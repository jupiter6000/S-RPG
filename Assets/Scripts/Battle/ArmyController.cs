
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class ArmyController : MonoBehaviour
{
    [Header("Unit Data")]
    [Tooltip("Set by ArmySpawner. Base stats only; runtime values live in Stats.")]
    [SerializeField] private UnitDefinition definition;

    [Header("Movement")]
    [Tooltip("Seconds to wait for a blocked cell to clear before looking for a detour.")]
    [SerializeField] private float blockedWaitTime = 0.5f;

    [Tooltip("Seconds of being blocked with no detour before the Army gives up and stops.")]
    [SerializeField] private float blockedGiveUpTime = 2f;

    [Header("Debug")]
    [Tooltip("Log every facing change of this unit to the console.")]
    [SerializeField] private bool logFacingChanges = true;

    [Header("Enemy AI")]
    [SerializeField] private bool autoAcquireTarget = true;
    [SerializeField] private float targetSearchInterval = 1f;

    private SpriteRenderer spriteRenderer;
    private GridManager gridManager;

    private Coroutine movementCoroutine;
    private Coroutine combatCoroutine;

    // Movement orders are applied between steps, so an Army never
    // snaps back to the previous cell when it is given a new order.
    private Vector3Int destinationCell;
    private Vector3Int pendingDestination;
    private bool hasPendingDestination;
    private bool stopRequested;

    // The target's cell when the current approach route was planned.
    private Vector3Int chaseTargetCell;

    private Color factionColor;
    private bool isSelected;
    private bool isDead;
    private float targetSearchTimer;

    public ArmyFaction Faction { get; private set; }
    public Vector3Int CurrentCell { get; private set; }
    public int CurrentHP { get; private set; }
    // Runtime stats: definition base values + level/skill/buff modifiers.
    public UnitStats Stats { get; private set; }

    // Timed buffs/debuffs on this unit (e.g. Engaged).
    public TimedEffects Effects { get; private set; }

    // Runtime state of this unit's passive skills.
    private readonly List<PassiveSkillRuntime> skillRuntimes = new();

    public int MaxHP => Stats != null ? Stats.GetInt(StatType.MaxHP) : 0;
    public int AttackRange => Mathf.Max(1, Stats.GetInt(StatType.Range));
    public float AttackInterval => CombatFormulas.AttackInterval(Stats.Get(StatType.Speed));

    public UnitDefinition Definition => definition;
    public bool IsSelected => isSelected;
    public bool IsMoving => movementCoroutine != null;
    public Vector3Int Destination => destinationCell;
    public ArmyController CurrentTarget { get; private set; }
    public bool IsDead => isDead;

    // Facing: one of 8 grid directions (cell space, e.g. (1,0) = East).
    // Turns toward each step it moves and toward each target it attacks.
    // Being attacked does NOT turn a unit, so flanks and rear stay exposed.
    public GridDirection FacingDirection { get; private set; } = GridDirection.East;
    public Vector2Int Facing => GridDirections.ToOffset(FacingDirection);

    // Facing direction in world space (for visuals). Zero before Initialize.
    public Vector3 FacingWorldDirection
    {
        get
        {
            if (gridManager == null)
                return Vector3.zero;

            Vector2Int offset = Facing;
            Vector3 from = gridManager.CellToWorld(CurrentCell);
            Vector3 to = gridManager.CellToWorld(
                CurrentCell + new Vector3Int(offset.x, offset.y, 0)
            );

            return (to - from).normalized;
        }
    }

    // Raised when any Army finishes Initialize (e.g. after spawning).
    public static event Action<ArmyController> AnyArmyInitialized;

    // Raised whenever this Army's HP changes.
    public event Action<ArmyController> HealthChanged;

    // Raised once, right before this Army is taken off the field.
    public event Action<ArmyController> Defeated;

    // Raised on the attacker after each attack is resolved.
    public event Action<AttackResult> AttackResolved;

    // Raised on the target after it is hit (before HP/defeat events).
    public event Action<AttackResult> AttackReceived;

    // Raised after the Army fully enters a new cell: (army, fromCell, toCell).
    public event Action<ArmyController, Vector3Int, Vector3Int> Moved;

    // Raised when the facing direction changes.
    public event Action<ArmyController> FacingChanged;

    // Clear static events even when domain reload is disabled.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        AnyArmyInitialized = null;
    }

    private static bool IsGamePaused => Time.timeScale <= 0f;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        // Time.deltaTime is 0 while paused, so timers freeze during pause.
        float deltaTime = Time.deltaTime;

        if (!isDead && Effects != null)
        {
            Effects.Tick(deltaTime);

            foreach (PassiveSkillRuntime skill in skillRuntimes)
                skill.Tick(deltaTime);
        }

        // Enemy armies automatically acquire a nearby Player army.
        // Time.deltaTime is 0 while paused, so this also waits during pause.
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
        UnitDefinition data,
        ArmyFaction faction,
        Vector3Int cell,
        GridManager manager,
        GridDirection facing = GridDirection.East)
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

        definition = data;
        Stats = new UnitStats(definition);
        Effects = new TimedEffects(Stats);
        Effects.EffectExpired += OnEffectExpired;
        Faction = faction;
        gridManager = manager;

        CurrentCell = cell;
        destinationCell = cell;
        FacingDirection = facing;

        if (!CellReservationManager.Instance.RegisterArmy(this, CurrentCell))
        {
            Debug.LogError($"{name} could not register its starting cell.");
            return;
        }

        CurrentHP = MaxHP;

        // Each unit class can have its own map sprite (e.g. Archer = triangle).
        if (definition.UnitSprite != null)
            spriteRenderer.sprite = definition.UnitSprite;

        transform.position = gridManager.CellToWorld(cell);

        factionColor = faction == ArmyFaction.Player
            ? Color.blue
            : Color.red;

        spriteRenderer.color = isSelected
            ? Color.yellow
            : factionColor;

        gameObject.name = $"{faction}_{definition.UnitName}";

        CreateSkillRuntimes();
        targetSearchTimer = Mathf.Max(0.1f, targetSearchInterval);

        AnyArmyInitialized?.Invoke(this);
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

    // Order the Army to walk to a cell.
    // If it is already walking, it finishes its current step first and
    // then turns toward the new destination (no snapping back).
    // Returns false when the order is clearly impossible.
    public bool MoveTo(Vector3Int targetCell)
    {
        if (isDead || gridManager == null)
            return false;

        if (!gridManager.IsWalkable(targetCell))
            return false;

        if (IsMoving)
        {
            pendingDestination = targetCell;
            hasPendingDestination = true;
            stopRequested = false;
            return true;
        }

        if (targetCell == CurrentCell)
            return true;

        List<Vector3Int> path = FindPathTo(targetCell);

        if (path == null)
            return false;

        StartPath(path);
        return true;
    }

    // Stop at the next cell. Never leaves the Army between two cells.
    public void RequestStop()
    {
        hasPendingDestination = false;

        if (IsMoving)
            stopRequested = true;
    }

    // Used only when the Army is removed from the battle.
    private void HaltImmediately()
    {
        if (movementCoroutine != null)
        {
            StopCoroutine(movementCoroutine);
            movementCoroutine = null;
        }

        stopRequested = false;
        hasPendingDestination = false;

        if (CellReservationManager.Instance != null)
            CellReservationManager.Instance.ReleaseFutureReservations(this);
    }

    private void StartPath(List<Vector3Int> path)
    {
        destinationCell = path[path.Count - 1];
        stopRequested = false;
        hasPendingDestination = false;
        movementCoroutine = StartCoroutine(MoveRoutine(path));
    }

    private List<Vector3Int> FindPathTo(Vector3Int targetCell)
    {
        List<Vector3Int> path = GridPathfinder.FindPath(
            gridManager,
            CurrentCell,
            targetCell,
            GetBlockedCells()
        );

        return path != null && path.Count >= 2 ? path : null;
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

        int index = 1;
        float blockedTimer = 0f;
        float totalBlockedTimer = 0f;

        while (!isDead)
        {
            // Orders given during the previous step are applied here,
            // when the Army is standing exactly on a cell.
            if (stopRequested)
                break;

            if (hasPendingDestination)
            {
                hasPendingDestination = false;

                if (pendingDestination == CurrentCell)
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

            // Rolling reservation: claim only the next cell.
            if (!reservations.TryReserveCell(this, nextCell))
            {
                blockedTimer += Time.deltaTime;
                totalBlockedTimer += Time.deltaTime;

                if (totalBlockedTimer >= blockedGiveUpTime)
                {
                    Debug.Log($"{name}: Route to {destinationCell} stayed blocked. Stopping.");
                    break;
                }

                if (blockedTimer >= blockedWaitTime)
                {
                    blockedTimer = 0f;

                    // Try a detour around whoever is in the way.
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

            // Walk into the reserved cell. Movement = tiles per second, so one
            // step takes 1 / Movement seconds (diagonal steps too). It is read
            // every frame, so slows (e.g. Engaged) apply mid-step.
            // Time.deltaTime is 0 while paused.
            FaceTowards(nextCell);

            Vector3 stepStart = transform.position;
            Vector3 targetPosition = gridManager.CellToWorld(nextCell);
            float stepProgress = 0f;

            while (stepProgress < 1f)
            {
                stepProgress += Stats.Get(StatType.Movement) * Time.deltaTime;

                transform.position = Vector3.Lerp(
                    stepStart,
                    targetPosition,
                    Mathf.Min(1f, stepProgress)
                );

                yield return null;
            }

            if (!reservations.EnterCell(this, CurrentCell, nextCell))
            {
                Debug.LogError($"{name}: Failed to enter reserved cell {nextCell}. Movement stopped.");
                break;
            }

            Vector3Int previousCell = CurrentCell;
            CurrentCell = nextCell;
            transform.position = targetPosition;
            index++;

            Moved?.Invoke(this, previousCell, nextCell);
        }

        reservations.ReleaseFutureReservations(this);
        transform.position = gridManager.CellToWorld(CurrentCell);

        destinationCell = CurrentCell;
        stopRequested = false;
        hasPendingDestination = false;
        movementCoroutine = null;
    }

    // ==========================================
    // SKILLS
    // ==========================================

    private void CreateSkillRuntimes()
    {
        RemoveSkillRuntimes();

        foreach (PassiveSkillDefinition skill in definition.Skills)
        {
            if (skill == null)
                continue;

            PassiveSkillRuntime runtime = skill.CreateRuntime();

            if (runtime == null)
                continue;

            runtime.Attach(this);
            skillRuntimes.Add(runtime);
        }
    }

    private void RemoveSkillRuntimes()
    {
        foreach (PassiveSkillRuntime runtime in skillRuntimes)
            runtime.Detach();

        skillRuntimes.Clear();
    }

    private void OnEffectExpired(object key)
    {
        string effectName = key is PassiveSkillDefinition skill
            ? skill.SkillName.ToUpperInvariant()
            : key.ToString();

        Debug.Log(
            $"[{effectName}] expired on {gameObject.name}. " +
            $"Movement: {Stats.Get(StatType.Movement):0.##}"
        );
    }

    // ==========================================
    // FACING
    // ==========================================

    public void SetFacing(GridDirection direction)
    {
        if (FacingDirection == direction)
            return;

        GridDirection previous = FacingDirection;
        FacingDirection = direction;

        if (logFacingChanges)
            Debug.Log($"{gameObject.name} turns {previous} -> {direction}");

        FacingChanged?.Invoke(this);
    }

    // Turn toward a cell (nearest of the 8 directions).
    public void FaceTowards(Vector3Int cell)
    {
        Vector2 toCell = new Vector2(
            cell.x - CurrentCell.x,
            cell.y - CurrentCell.y
        );

        if (GridDirections.TryFromVector(toCell, out GridDirection direction))
            SetFacing(direction);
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
        RequestStop();

        CurrentTarget = target;
        chaseTargetCell = target.CurrentCell;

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
                break;

            // Orders can be given while paused, but nothing resolves.
            if (IsGamePaused)
            {
                yield return null;
                continue;
            }

            if (IsTargetInAttackRange(CurrentTarget))
            {
                // Finish the current step before attacking.
                if (IsMoving)
                {
                    RequestStop();
                    yield return null;
                    continue;
                }

                AttackTarget(CurrentTarget);

                yield return new WaitForSeconds(
                    AttackInterval
                );

                continue;
            }

            if (IsMoving)
            {
                // The target moved since this route was planned:
                // stop at the next cell, then plan a new approach.
                if (CurrentTarget.CurrentCell != chaseTargetCell)
                    RequestStop();

                yield return null;
                continue;
            }

            List<Vector3Int> approachPath =
                FindPathToAttackPosition(CurrentTarget);

            if (approachPath != null && approachPath.Count >= 2)
            {
                chaseTargetCell = CurrentTarget.CurrentCell;
                StartPath(approachPath);
                yield return null;
            }
            else
            {
                // No route right now. Retry later.
                yield return new WaitForSeconds(0.5f);
            }
        }

        CurrentTarget = null;
        combatCoroutine = null;
    }

    private bool IsTargetInAttackRange(ArmyController target)
    {
        int distance = GridDistance(
            CurrentCell,
            target.CurrentCell
        );

        return distance <= AttackRange;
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

        int range = AttackRange;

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

        // Attackers turn to face their target.
        FaceTowards(target.CurrentCell);

        // Which side of the target is hit depends on the TARGET's facing.
        AttackDirection direction = CombatFormulas.GetAttackDirection(
            target.Facing,
            target.CurrentCell,
            CurrentCell
        );

        float facingMultiplier =
            target.Stats.Get(CombatFormulas.FacingStat(direction));

        int damage = CombatFormulas.Damage(
            CombatFormulas.GetAttack(this),
            target.Stats.Get(StatType.Defense),
            facingMultiplier
        );

        AttackResult result = new AttackResult(
            this,
            target,
            damage,
            direction,
            facingMultiplier,
            GridDistance(CurrentCell, target.CurrentCell) <= 1
        );

        int baseDamage = CombatFormulas.Damage(
            CombatFormulas.GetAttack(this),
            target.Stats.Get(StatType.Defense),
            1f
        );

        // Damage record: side, attacker, target, damage and HP left.
        Debug.Log(
            $"[{direction.ToString().ToUpperInvariant()}] " +
            $"{gameObject.name} hits {target.gameObject.name} " +
            $"for {damage} damage (base {baseDamage} x{facingMultiplier:0.##}). " +
            $"{target.gameObject.name} HP: {Mathf.Max(0, target.CurrentHP - damage)}/{target.MaxHP}"
        );

        // Logged first, so a "defeated" line comes after the hit that caused it.
        target.AttackReceived?.Invoke(result);
        target.ApplyDamage(damage, logDamage: false);

        AttackResolved?.Invoke(result);
    }

    // ==========================================
    // DAMAGE AND DEATH
    // ==========================================

    public void TakeDamage(int damage)
    {
        ApplyDamage(damage, logDamage: true);
    }

    // Attacks log their own damage record (with the attack side),
    // so they apply damage without a second log line.
    private void ApplyDamage(int damage, bool logDamage)
    {
        if (isDead)
            return;

        damage = Mathf.Max(0, damage);

        CurrentHP = Mathf.Max(0, CurrentHP - damage);

        if (logDamage)
        {
            Debug.Log(
                $"{gameObject.name} takes {damage} damage. " +
                $"HP: {CurrentHP}/{MaxHP}"
            );
        }

        HealthChanged?.Invoke(this);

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
        HaltImmediately();
        RemoveSkillRuntimes();

        if (CellReservationManager.Instance != null)
        {
            CellReservationManager.Instance.ReleaseAll(this);
        }

        Debug.Log($"{gameObject.name} has been defeated.");

        Defeated?.Invoke(this);

        // Take the Army off the field, but keep the object and its data:
        // later systems (rout, casualty report, veterans) still need it.
        // Inactive objects are skipped by FindObjectsByType, physics and rendering.
        gameObject.SetActive(false);
    }
}
