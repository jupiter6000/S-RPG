
using System;
using System.Collections.Generic;
using UnityEngine;

// Core of one unit in battle: data, runtime stats, timed effects, facing,
// HP, attack resolution, passive skills and events.
//
// Movement lives in UnitMover, states/commands/auto engagement in
// UnitCommandController, target choice in TargetSelector (Project Context 21:
// no large monolithic unit class). Both components are added automatically.
[RequireComponent(typeof(SpriteRenderer))]
public class ArmyController : MonoBehaviour
{
    [Header("Unit Data")]
    [Tooltip("Set by ArmySpawner. Base stats only; runtime values live in Stats.")]
    [SerializeField] private UnitDefinition definition;

    [Header("Debug")]
    [Tooltip("Log every facing change of this unit to the console.")]
    [SerializeField] private bool logFacingChanges = true;

    private SpriteRenderer spriteRenderer;
    private GridManager gridManager;
    private CellReservationManager reservations;
    private BattleBalanceConfig config;
    private MoraleConfig moraleConfig;
    private UnitMover mover;
    private UnitCommandController commands;

    // 7.2: one attack timer per unit. Counts down in game time, even while
    // moving. 0 = ready. Never reset by changing target, state or command.
    private float attackCooldown;

    // Selected unit: light yellow over the art (the Unit Card has the strong highlight).
    private static readonly Color selectedTint = new(1f, 1f, 0.55f, 1f);
    private bool isSelected;
    private bool isDead;

    // Runtime state of this unit's passive skills.
    private readonly List<PassiveSkillRuntime> skillRuntimes = new();

    public ArmyFaction Faction { get; private set; }

    // Battle-unique ID (spawn order). Final tie-breaker in target selection.
    public int BattleUnitId { get; private set; }

    public Vector3Int CurrentCell { get; private set; }
    // Manpower (4.2): MaxHP = Healthy + Wounded + Casualty; CurrentHP = Healthy.
    public UnitManpower Manpower { get; private set; }
    public int CurrentHP => Manpower != null ? Manpower.Healthy : 0;
    public int Healthy => CurrentHP;
    public int Wounded => Manpower != null ? Manpower.Wounded : 0;
    public int Casualty => Manpower != null ? Manpower.Casualty : 0;

    // Runtime stats: definition base values + level/skill/buff modifiers.
    public UnitStats Stats { get; private set; }

    // Timed buffs/debuffs on this unit (e.g. Engaged).
    public TimedEffects Effects { get; private set; }

    // Veteran EXP and level (12).
    public UnitVeteran Veteran { get; private set; }

    // Runtime morale (10).
    public UnitMorale Morale { get; private set; }
    public MoraleState MoraleState => Morale != null ? Morale.State : MoraleState.Steady;

    public UnitDefinition Definition => definition;
    public BattleBalanceConfig Config => config;
    public MoraleConfig MoraleConfig => moraleConfig;
    public GridManager Grid => gridManager;
    public CellReservationManager Reservations => reservations;
    public UnitMover Mover => mover;

    // Runtime state of this unit's passive skills (read-only, for presentation).
    public IReadOnlyList<PassiveSkillRuntime> Skills => skillRuntimes;
    public UnitCommandController Commands => commands;

    public int MaxHP => Manpower != null
        ? Manpower.Max
        : Stats != null ? Stats.GetInt(StatType.MaxHP) : 0;
    public int AttackRange => Mathf.Max(1, Stats.GetInt(StatType.Range));
    public int SearchRange => Mathf.Max(0, Stats.GetInt(StatType.SearchRange));
    public float AttackInterval => CombatFormulas.AttackInterval(Stats.Get(StatType.Speed), config);
    public bool IsAttackReady => attackCooldown <= 0f;

    public bool IsSelected => isSelected;
    public bool IsDead => isDead;

    // A routed unit that reached the map edge and left the battle (10.7).
    public bool HasLeftBattlefield { get; private set; }

    // Still taking part: not eliminated and not departed (16.1).
    public bool IsOnBattlefield => !isDead && !HasLeftBattlefield;
    public bool IsMoving => mover != null && mover.IsMoving;
    public UnitState State => commands != null ? commands.State : UnitState.Idle;
    public ArmyController CurrentTarget => commands != null ? commands.CurrentTarget : null;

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

    // Raised when the morale state changes (Steady / Shaken / Routed).
    public event Action<ArmyController, MoraleState> MoraleStateChanged;

    // UnitRoutedEvent (17.5): raised once when the unit becomes Routed.
    public event Action<ArmyController> Routed;

    // Raised once when a routed unit leaves the battlefield (counts as survived).
    public event Action<ArmyController> LeftBattlefield;

    // Clear static events even when domain reload is disabled.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        AnyArmyInitialized = null;
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (!TryGetComponent(out mover))
            mover = gameObject.AddComponent<UnitMover>();

        if (!TryGetComponent(out commands))
            commands = gameObject.AddComponent<UnitCommandController>();
    }

    private void Update()
    {
        if (!IsOnBattlefield || Effects == null)
            return;

        // Time.deltaTime is 0 while paused, so timers freeze during pause.
        float deltaTime = Time.deltaTime;

        if (attackCooldown > 0f)
            attackCooldown = Mathf.Max(0f, attackCooldown - deltaTime);

        Effects.Tick(deltaTime);

        foreach (PassiveSkillRuntime skill in skillRuntimes)
            skill.Tick(deltaTime);
    }

    public void Initialize(
        UnitDefinition data,
        ArmyFaction faction,
        Vector3Int cell,
        GridManager manager,
        CellReservationManager cellReservations,
        BattleRules rules,
        GridDirection facing,
        int battleUnitId,
        int startingExp)
    {
        if (data == null || manager == null || !rules.IsComplete)
        {
            Debug.LogError(
                "Army initialization failed: Missing data, GridManager or a rule config " +
                "(BattleBalanceConfig, MoraleConfig, VeteranConfig)."
            );
            return;
        }

        if (cellReservations == null)
        {
            Debug.LogError(
                "Army initialization failed: No CellReservationManager was passed in."
            );
            return;
        }

        definition = data;
        Stats = new UnitStats(definition);
        Effects = new TimedEffects(Stats);
        Effects.EffectExpired += OnEffectExpired;
        Faction = faction;
        gridManager = manager;
        reservations = cellReservations;
        config = rules.Balance;
        moraleConfig = rules.Morale;
        BattleUnitId = battleUnitId;

        // Veteran level from starting EXP; its bonuses are stat modifiers
        // (12.5, e.g. Veteran I: Max Morale +10), applied before Morale and
        // Manpower read their stats.
        Veteran = new UnitVeteran(rules.Veteran, startingExp);
        Veteran.ApplyLevelBonuses(Stats);
        AttackResolved += RecordInflictedForVeteran;

        // Morale starts at MaxMorale = BaseMorale stat + veteran bonus (10.2).
        Morale = new UnitMorale(moraleConfig, Stats.Get(StatType.Morale));
        Morale.StateChanged += OnMoraleStateChanged;
        attackCooldown = 0f; // 7.2: the first attack is immediate.

        CurrentCell = cell;
        FacingDirection = facing;

        if (!reservations.RegisterArmy(this, CurrentCell))
        {
            Debug.LogError($"{name} could not register its starting cell.");
            return;
        }

        Manpower = new UnitManpower(Stats.GetInt(StatType.MaxHP));

        // Each unit class can have its own map sprite (e.g. Archer = triangle).
        if (definition.UnitSprite != null)
            spriteRenderer.sprite = definition.UnitSprite;

        // 8-direction walk / attack animation (presentation only, 1.5 9.5).
        if (definition.WalkAnimation != null || definition.AttackAnimation != null)
        {
            if (!TryGetComponent(out UnitSpriteAnimator spriteAnimator))
                spriteAnimator = gameObject.AddComponent<UnitSpriteAnimator>();

            spriteAnimator.Setup(definition.WalkAnimation, definition.AttackAnimation);
        }

        transform.position = gridManager.CellToWorld(cell);

        // The side is shown by the ring under the unit (UnitSideMarker, 1.5 9.2),
        // so the art keeps its own colors; selection adds a light tint.
        spriteRenderer.color = isSelected ? selectedTint : Color.white;

        if (TryGetComponent(out UnitSideMarker sideMarker))
            sideMarker.SetSide(faction);

        gameObject.name = $"{faction}_{definition.UnitName}";

        CreateSkillRuntimes();

        RaiseAnyArmyInitialized(this);
    }

    // Each listener runs on its own: an error in one (e.g. a UI card) is
    // logged and must not stop the others, or the spawner, which would
    // otherwise leave the battlefield with only the first unit.
    private static void RaiseAnyArmyInitialized(ArmyController army)
    {
        Action<ArmyController> handlers = AnyArmyInitialized;
        if (handlers == null)
            return;

        foreach (Delegate handler in handlers.GetInvocationList())
        {
            try
            {
                ((Action<ArmyController>)handler)(army);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }
    }

    // ==========================================
    // SELECTION
    // ==========================================

    public void SetSelected(bool selected)
    {
        isSelected = selected;

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        spriteRenderer.color = selected ? selectedTint : Color.white;

        if (TryGetComponent(out UnitSideMarker sideMarker))
            sideMarker.SetSelected(selected);
    }

    // ==========================================
    // POSITION (called by UnitMover)
    // ==========================================

    // The unit has fully entered a new cell.
    public void EnterCell(Vector3Int cell)
    {
        Vector3Int previous = CurrentCell;
        CurrentCell = cell;
        Moved?.Invoke(this, previous, cell);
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
    // ATTACKING (called by UnitCommandController)
    // ==========================================

    public bool IsInAttackRange(ArmyController target)
    {
        return target != null &&
               CombatFormulas.GridDistance(CurrentCell, target.CurrentCell) <= AttackRange;
    }

    // "Actively attacking" a target (10.4, 11.3).
    public bool IsActivelyAttacking(ArmyController target)
    {
        return commands != null && commands.IsActivelyAttacking(target);
    }

    // 7.2: attack if stopped, in range and the attack timer is ready.
    // Returns true when an attack was made.
    public bool TryAttack(ArmyController target)
    {
        // Routed units cannot attack (10.7).
        if (!IsOnBattlefield || IsMoving || !IsAttackReady || MoraleState == MoraleState.Routed)
            return false;

        if (!TargetSelector.IsValidTarget(this, target) || !IsInAttackRange(target))
            return false;

        AttackTarget(target);
        attackCooldown = AttackInterval;
        return true;
    }

    // Resolves one attack, following the sequence in 17.6.
    private void AttackTarget(ArmyController target)
    {
        // 1) Validate attacker and target. Units with no Healthy can't attack (5.1).
        if (target == null || target.isDead || CurrentHP <= 0)
            return;

        // 8.3: a unit faces its target before attacking.
        FaceTowards(target.CurrentCell);

        // 2) Attack direction, from the TARGET's facing.
        AttackDirection direction = CombatFormulas.GetAttackDirection(
            target.Facing,
            target.CurrentCell,
            CurrentCell,
            config
        );

        // 3) HP scaling from Healthy manpower (5.1).
        float effectiveAttack = CombatFormulas.EffectiveAttack(
            Stats.Get(StatType.Attack),
            CurrentHP,
            MaxHP,
            config.HpScalingExponent
        );

        // 4) + 7) Offensive modifiers, including passive skills (e.g. Focus Fire).
        float attackModifier = GetOutgoingDamageMultiplier(target);

        // 5) Effective defense. No Armor Penetration in Phase 1.
        float effectiveDefense = CombatFormulas.EffectiveDefense(
            target.Stats.Get(StatType.Defense),
            0f
        );

        // 6) Facing modifier of the defender.
        float facingMultiplier =
            target.Stats.Get(CombatFormulas.FacingStat(direction));

        // 8) Final damage, rounded half-up, minimum from config.
        int damage = CombatFormulas.RoundDamage(
            CombatFormulas.RawDamage(
                effectiveAttack,
                attackModifier,
                facingMultiplier,
                effectiveDefense,
                config.DefenseScale
            ),
            config.MinimumDamage
        );

        // Damage applied cannot exceed the target's current Healthy (5.4).
        damage = Mathf.Min(damage, target.CurrentHP);
        bool targetSurvives = target.CurrentHP - damage > 0;

        // 6.1 / 6.2: how this damage splits into Wounded and Casualty.
        CombatFormulas.SplitDamage(damage, config.WoundedRatio, out int woundedGain, out int casualtyGain);

        // 10) Morale change (10.3 - 10.6). Charge replaces the normal loss
        // with ChargeShock and is consumed by this hit either way.
        int attackingUnits = CountUnitsActivelyAttacking(target);
        bool isChargeAttack = TryConsumeMoraleShock(target, direction, out float chargeShock);

        float moraleLoss = 0f;

        if (targetSurvives)
        {
            moraleLoss = isChargeAttack
                ? chargeShock
                : MoraleFormulas.NormalMoraleLoss(
                    target.moraleConfig,
                    attackingUnits,
                    direction,
                    target.Stats.Get(StatType.MoraleLossMultiplier)
                );
        }

        AttackResult result = new AttackResult(
            this,
            target,
            damage,
            direction,
            facingMultiplier,
            CombatFormulas.GridDistance(CurrentCell, target.CurrentCell) <= 1,
            moraleLoss,
            isChargeAttack,
            attackingUnits,
            woundedGain,
            casualtyGain
        );

        // Damage record: side, attacker, target, damage and HP left.
        Debug.Log(
            $"[{direction.ToString().ToUpperInvariant()}] " +
            $"{gameObject.name} hits {target.gameObject.name} " +
            $"for {damage} damage (ATK {effectiveAttack:0.#} x{attackModifier:0.##} " +
            $"x{facingMultiplier:0.##} vs DEF {effectiveDefense:0.#}). " +
            $"{target.gameObject.name} Healthy {target.CurrentHP - damage}/{target.MaxHP} " +
            $"(+{woundedGain} wounded, +{casualtyGain} casualty)"
        );

        if (targetSurvives)
        {
            Debug.Log(
                $"[MORALE] {target.gameObject.name} -{moraleLoss:0.##} " +
                (isChargeAttack
                    ? "(ChargeShock)"
                    : $"(pressure x{moraleConfig.GetPressureMultiplier(attackingUnits):0.##} " +
                      $"from {attackingUnits}, {direction} " +
                      $"x{moraleConfig.GetFacingMoraleLossMultiplier(direction):0.##}, " +
                      $"class x{target.Stats.Get(StatType.MoraleLossMultiplier):0.##})") +
                $" -> {Mathf.Max(0f, target.Morale.Current - moraleLoss):0.##}/{target.Morale.Max:0.##}"
            );
        }

        // 9) Update HP. Logged first, so "defeated" comes after the hit.
        target.AttackReceived?.Invoke(result);
        target.ApplyDamage(damage, logDamage: false);

        // 10) + 11) Morale and Shaken / Rout (elimination handled in ApplyDamage).
        if (!target.isDead)
            target.Morale.ApplyLoss(moraleLoss);

        // 12) Publish the result.
        AttackResolved?.Invoke(result);
    }

    // Pressure (10.4): units of the other side actively attacking the target
    // (stopped, in range, targeting it). Includes this attacker.
    private int CountUnitsActivelyAttacking(ArmyController target)
    {
        int count = 0;

        foreach (ArmyController unit in FindObjectsByType<ArmyController>(FindObjectsSortMode.None))
        {
            if (unit.Faction != target.Faction && unit.IsOnBattlefield && unit.IsActivelyAttacking(target))
                count++;
        }

        return Mathf.Max(1, count);
    }

    private bool TryConsumeMoraleShock(ArmyController target, AttackDirection direction, out float shock)
    {
        foreach (PassiveSkillRuntime skill in skillRuntimes)
        {
            if (skill.TryConsumeMoraleShock(target, direction, out shock))
                return true;
        }

        shock = 0f;
        return false;
    }

    // Product of all offensive multipliers from passive skills (1 = none).
    private float GetOutgoingDamageMultiplier(ArmyController target)
    {
        float multiplier = 1f;

        foreach (PassiveSkillRuntime skill in skillRuntimes)
            multiplier *= skill.GetOutgoingDamageMultiplier(target);

        return multiplier;
    }

    // Enemy soldiers this unit wounded / made casualties (for battle EXP, 12.3).
    private void RecordInflictedForVeteran(AttackResult result)
    {
        Veteran.RecordInflicted(result.WoundedGain, result.CasualtyGain);
    }

    // ==========================================
    // MORALE AND ROUT
    // ==========================================

    private void OnMoraleStateChanged(MoraleState previous, MoraleState state)
    {
        Debug.Log($"[MORALE] {gameObject.name} is {state.ToString().ToUpperInvariant()}");

        MoraleStateChanged?.Invoke(this, state);

        if (state == MoraleState.Routed)
        {
            // Overrides every other state and retreats to the map edge (10.7).
            if (commands != null)
                commands.EnterRouted();

            Routed?.Invoke(this);
        }
    }

    // A routed unit reached the map edge: it leaves the battle and, with
    // Healthy > 0, counts as survived (10.7). The object and data are kept.
    public void LeaveBattlefield()
    {
        if (isDead || HasLeftBattlefield)
            return;

        HasLeftBattlefield = true;

        if (commands != null)
            commands.OnUnitRemoved();

        if (mover != null)
            mover.HaltImmediately();

        RemoveSkillRuntimes();

        if (reservations != null)
            reservations.ReleaseAll(this);

        Debug.Log($"[ROUT] {gameObject.name} left the battlefield (survived, Healthy {CurrentHP}/{MaxHP})");

        LeftBattlefield?.Invoke(this);

        gameObject.SetActive(false);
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
        if (!IsOnBattlefield)
            return;

        // 9) Healthy -> Wounded / Casualty (6.1 - 6.3). Manpower is conserved.
        Manpower.ApplyDamage(
            damage,
            config.WoundedRatio,
            out int appliedDamage,
            out int woundedGain,
            out int casualtyGain
        );

        if (logDamage)
        {
            Debug.Log(
                $"{gameObject.name} takes {appliedDamage} damage " +
                $"(+{woundedGain} wounded, +{casualtyGain} casualty). " +
                $"Healthy: {CurrentHP}/{MaxHP}"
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

        if (commands != null)
            commands.OnUnitRemoved();

        if (mover != null)
            mover.HaltImmediately();

        RemoveSkillRuntimes();

        if (reservations != null)
        {
            reservations.ReleaseAll(this);
        }

        Debug.Log($"{gameObject.name} has been defeated.");

        Defeated?.Invoke(this);

        // Take the Army off the field, but keep the object and its data:
        // later systems (rout, casualty report, veterans) still need it.
        // Inactive objects are skipped by FindObjectsByType, physics and rendering.
        gameObject.SetActive(false);
    }
}
