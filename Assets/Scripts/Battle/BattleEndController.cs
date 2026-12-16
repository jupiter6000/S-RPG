
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum BattleResult
{
    None,
    Victory,
    Defeat
}

// Watches both sides (16.1). When one side has no combat-effective unit
// left, the battle ends: it is paused (locked) and orders stop.
// BattleResultScreen shows the result (16.2, 16.3).
public class BattleEndController : MonoBehaviour
{

    public static bool IsBattleOver { get; private set; }

    public BattleResult Result { get; private set; } = BattleResult.None;

    // Raised once when the battle ends.
    public event Action<BattleResult> BattleEnded;

    private readonly List<ArmyController> playerArmies = new();
    private readonly List<ArmyController> enemyArmies = new();

    // Every Army that took part, including defeated ones.
    public IReadOnlyList<ArmyController> PlayerArmies => playerArmies;
    public IReadOnlyList<ArmyController> EnemyArmies => enemyArmies;

    private BattlePauseController pauseController;

    // Reset static state even when domain reload is disabled.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsBattleOver = false;
    }

    private void Awake()
    {
        IsBattleOver = false;
    }

    private void OnEnable()
    {
        // Armies spawn in ArmySpawner.Start, after every OnEnable.
        ArmyController.AnyArmyInitialized += RegisterArmy;
    }

    private void OnDisable()
    {
        ArmyController.AnyArmyInitialized -= RegisterArmy;

        foreach (ArmyController army in playerArmies)
            UnsubscribeArmy(army);

        foreach (ArmyController army in enemyArmies)
            UnsubscribeArmy(army);
    }

    private void UnsubscribeArmy(ArmyController army)
    {
        army.Defeated -= OnArmyDefeated;
        army.LeftBattlefield -= OnArmyDefeated;
    }

    private void OnDestroy()
    {
        IsBattleOver = false;
    }

    private void RegisterArmy(ArmyController army)
    {
        List<ArmyController> side = army.Faction == ArmyFaction.Player
            ? playerArmies
            : enemyArmies;

        if (side.Contains(army))
            return;

        side.Add(army);
        army.Defeated += OnArmyDefeated;
        army.LeftBattlefield += OnArmyDefeated;
    }

    // Eliminated, or routed and left the battlefield (16.1).
    private void OnArmyDefeated(ArmyController army)
    {
        UnsubscribeArmy(army);
        CheckForBattleEnd();
    }

    private void CheckForBattleEnd()
    {
        if (IsBattleOver)
            return;

        int playersLeft = CountRemaining(playerArmies);
        int enemiesLeft = CountRemaining(enemyArmies);

        if (playersLeft > 0 && enemiesLeft > 0)
            return;

        // If both sides fall together, the player has not won.
        EndBattle(playersLeft == 0 ? BattleResult.Defeat : BattleResult.Victory);
    }

    private void EndBattle(BattleResult result)
    {
        IsBattleOver = true;
        Result = result;

        if (pauseController == null)
            pauseController = FindAnyObjectByType<BattlePauseController>();

        if (pauseController != null)
            pauseController.PauseAndLock();
        else
            Time.timeScale = 0f;

        Debug.Log(
            $"Battle over: {result}. " +
            $"Player {CountRemaining(playerArmies)}/{playerArmies.Count} remaining, " +
            $"Enemy {CountRemaining(enemyArmies)}/{enemyArmies.Count} remaining."
        );

        BattleEnded?.Invoke(result);
    }

    public void RestartBattle()
    {
        Time.timeScale = 1f;

        Scene scene = SceneManager.GetActiveScene();

        if (scene.buildIndex >= 0)
        {
            SceneManager.LoadScene(scene.buildIndex);
            return;
        }

#if UNITY_EDITOR
        // The scene is not in Build Settings: reload it by path (editor only).
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
            scene.path,
            new LoadSceneParameters(LoadSceneMode.Single)
        );
#else
        Debug.LogError("RestartBattle: add this scene to Build Settings.");
#endif
    }

    private static int CountRemaining(List<ArmyController> armies)
    {
        int count = 0;

        foreach (ArmyController army in armies)
        {
            // Combat-effective (16.1): not eliminated and not a routed unit
            // that left the field. Routed units still on the field count.
            if (army.IsOnBattlefield)
                count++;
        }

        return count;
    }
}
