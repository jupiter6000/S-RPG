
using System;
using UnityEngine;

public class ArmySpawner : MonoBehaviour
{
    // One Army to place on the map: which unit (data) and where (cell).
    [Serializable]
    public struct SpawnEntry
    {
        public UnitDefinition data;
        public Vector3Int cell;
    }

    [Header("References")]
    [SerializeField] private GridManager gridManager;
    [SerializeField] private ArmyController armyPrefab;
    [SerializeField] private BattleBalanceConfig balanceConfig;
    [SerializeField] private MoraleConfig moraleConfig;

    [Header("Army Parents")]
    [SerializeField] private Transform playerArmyParent;
    [SerializeField] private Transform enemyArmyParent;

    [Header("Spawns")]
    [SerializeField] private SpawnEntry[] playerSpawns;
    [SerializeField] private SpawnEntry[] enemySpawns;

    // Battle-unique IDs in spawn order (player first), used as the
    // final target-selection tie-breaker.
    private int nextBattleUnitId = 1;

    private void Start()
    {
        SpawnArmies(
            ArmyFaction.Player,
            playerSpawns,
            playerArmyParent
        );

        SpawnArmies(
            ArmyFaction.Enemy,
            enemySpawns,
            enemyArmyParent
        );
    }

    private void SpawnArmies(
        ArmyFaction faction,
        SpawnEntry[] spawns,
        Transform parent)
    {
        if (gridManager == null ||
            armyPrefab == null ||
            balanceConfig == null ||
            moraleConfig == null ||
            parent == null)
        {
            Debug.LogError(
                $"ArmySpawner: Missing references for {faction}."
            );
            return;
        }

        if (spawns == null)
            return;

        foreach (SpawnEntry spawn in spawns)
        {
            if (spawn.data == null)
            {
                Debug.LogWarning(
                    $"{faction} spawn at {spawn.cell} has no Unit Definition."
                );
                continue;
            }

            if (!gridManager.IsWalkable(spawn.cell))
            {
                Debug.LogWarning(
                    $"{faction} cannot spawn at {spawn.cell}: Cell is not walkable."
                );
                continue;
            }

            ArmyController army = Instantiate(
                armyPrefab,
                parent
            );

            army.Initialize(
                spawn.data,
                faction,
                spawn.cell,
                gridManager,
                balanceConfig,
                moraleConfig,
                FacingTowardMapCenter(spawn.cell),
                nextBattleUnitId++
            );

            Debug.Log(
                $"Spawned {army.name} at cell {spawn.cell}, facing {army.FacingDirection}"
            );
        }
    }

    // 8.3: at battle start every unit faces the map's center tile,
    // rounded to the nearest of the 8 directions.
    private GridDirection FacingTowardMapCenter(Vector3Int cell)
    {
        Vector2 center = new Vector2(
            gridManager.Origin.x + (gridManager.Width - 1) * 0.5f,
            gridManager.Origin.y + (gridManager.Height - 1) * 0.5f
        );

        Vector2 toCenter = center - new Vector2(cell.x, cell.y);

        return GridDirections.TryFromVector(toCenter, out GridDirection direction)
            ? direction
            : GridDirection.East;
    }
}
