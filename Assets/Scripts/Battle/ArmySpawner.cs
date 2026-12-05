
using UnityEngine;

public class ArmySpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GridManager gridManager;
    [SerializeField] private ArmyController armyPrefab;

    [Header("Army Data")]
    [SerializeField] private ArmyData playerArmyData;
    [SerializeField] private ArmyData enemyArmyData;

    [Header("Army Parents")]
    [SerializeField] private Transform playerArmyParent;
    [SerializeField] private Transform enemyArmyParent;

    [Header("Spawn Positions")]
    [SerializeField] private Vector3Int[] playerSpawnCells =
    {
        new Vector3Int(2, 2, 0),
        new Vector3Int(2, 5, 0)
    };

    [SerializeField] private Vector3Int[] enemySpawnCells =
    {
        new Vector3Int(15, 9, 0),
        new Vector3Int(15, 12, 0)
    };

    private void Start()
    {
        SpawnArmies(
            playerArmyData,
            ArmyFaction.Player,
            playerSpawnCells,
            playerArmyParent
        );

        SpawnArmies(
            enemyArmyData,
            ArmyFaction.Enemy,
            enemySpawnCells,
            enemyArmyParent
        );
    }

    private void SpawnArmies(
        ArmyData data,
        ArmyFaction faction,
        Vector3Int[] spawnCells,
        Transform parent)
    {
        if (gridManager == null ||
            armyPrefab == null ||
            data == null ||
            parent == null)
        {
            Debug.LogError(
                $"ArmySpawner: Missing references for {faction}."
            );
            return;
        }

        foreach (Vector3Int cell in spawnCells)
        {
            if (!gridManager.IsWalkable(cell))
            {
                Debug.LogWarning(
                    $"{faction} cannot spawn at {cell}: Cell is not walkable."
                );
                continue;
            }

            ArmyController army = Instantiate(
                armyPrefab,
                parent
            );

            army.Initialize(
                data,
                faction,
                cell,
                gridManager
            );

            Debug.Log(
                $"Spawned {army.name} at cell {cell}"
            );
        }
    }
}
