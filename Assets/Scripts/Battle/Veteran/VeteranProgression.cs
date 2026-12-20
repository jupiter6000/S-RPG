
using System;
using System.Collections.Generic;
using UnityEngine;

// Awards battle EXP when the battle ends (Project Context 12.3).
// Only surviving units gain EXP; routed units that escaped count as
// survivors. Results are kept for the result screen (16.3, M7).
public class VeteranProgression : MonoBehaviour
{
    // What one unit gained from this battle.
    public readonly struct Result
    {
        public readonly ArmyController Unit;
        public readonly int ExpGained;
        public readonly int OldLevel;
        public readonly int NewLevel;
        public readonly string NewBonuses;

        public bool LeveledUp => NewLevel > OldLevel;

        public Result(ArmyController unit, int expGained, int oldLevel, int newLevel, string newBonuses)
        {
            Unit = unit;
            ExpGained = expGained;
            OldLevel = oldLevel;
            NewLevel = newLevel;
            NewBonuses = newBonuses;
        }
    }

    [SerializeField] private BattleEndController battleEnd;
    [SerializeField] private VeteranConfig veteranConfig;

    private readonly List<Result> results = new();

    public IReadOnlyList<Result> Results => results;
    public VeteranConfig Config => veteranConfig;

    // VeteranLevelUpEvent (17.5): (unit, old level, new level).
    public event Action<ArmyController, int, int> VeteranLevelUp;

    // Raised after all EXP of the battle has been awarded.
    public event Action<IReadOnlyList<Result>> ExpAwarded;

    private void Awake()
    {
        if (battleEnd == null)
            battleEnd = FindAnyObjectByType<BattleEndController>();
    }

    private void OnEnable()
    {
        if (battleEnd != null)
            battleEnd.BattleEnded += OnBattleEnded;
    }

    private void OnDisable()
    {
        if (battleEnd != null)
            battleEnd.BattleEnded -= OnBattleEnded;
    }

    private void OnBattleEnded(BattleResult battleResult)
    {
        if (veteranConfig == null)
        {
            Debug.LogError("VeteranProgression: VeteranConfig is not assigned.");
            return;
        }

        results.Clear();

        bool playerWon = battleResult == BattleResult.Victory;

        Award(battleEnd.PlayerArmies, victory: playerWon);
        Award(battleEnd.EnemyArmies, victory: !playerWon);

        ExpAwarded?.Invoke(results);
    }

    private void Award(IReadOnlyList<ArmyController> units, bool victory)
    {
        foreach (ArmyController unit in units)
        {
            // Survived = not eliminated (still on the field, or escaped while routed).
            if (unit == null || unit.IsDead || unit.Veteran == null)
                continue;

            UnitVeteran veteran = unit.Veteran;

            int exp = VeteranFormulas.BattleExp(
                veteranConfig,
                veteran.WoundedInflicted,
                veteran.CasualtiesInflicted,
                victory
            );

            int oldLevel = veteran.AddExp(exp);
            int newLevel = veteran.Level;
            string bonuses = newLevel > oldLevel ? veteran.DescribeBonuses(newLevel) : string.Empty;

            results.Add(new Result(unit, exp, oldLevel, newLevel, bonuses));

            string line =
                $"[VETERAN] {unit.name}: +{exp} EXP " +
                $"(inflicted {veteran.WoundedInflicted} wounded, {veteran.CasualtiesInflicted} casualty; " +
                $"{(victory ? "victory" : "defeat")}) -> {veteran.Exp} EXP";

            if (newLevel > oldLevel)
            {
                line += $", Level {oldLevel}→{newLevel} ({veteran.RankName})";

                if (!string.IsNullOrEmpty(bonuses))
                    line += $", {bonuses}";

                VeteranLevelUp?.Invoke(unit, oldLevel, newLevel);
            }

            Debug.Log(line);
        }
    }
}
