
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
        public GridDirection facing;
    }

    [Header("References")]
    [SerializeField] private GridManager gridManager;
    [SerializeField] private ArmyController armyPrefab;

    [Header("Army Parents")]
    [SerializeField] private Transform playerArmyParent;
    [SerializeField] private Transform enemyArmyParent;

    [Header("Spawns")]
    [SerializeField] private SpawnEntry[] playerSpawns;
    [SerializeField] private SpawnEntry[] enemySpawns;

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
                spawn.facing
            );

            Debug.Log(
                $"Spawned {army.name} at cell {spawn.cell}, facing {army.FacingDirection}"
            );
        }
    }
}
