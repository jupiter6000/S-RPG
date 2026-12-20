using UnityEngine;

// Pure presentation math for the Battle HUD, kept separate so it is testable.
public static class HudFormulas
{
    // Battle Timer (1.5 4.3.1): MM:SS. Minutes keep counting past 99.
    public static string FormatBattleTime(float seconds)
    {
        int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
        return $"{total / 60:00}:{total % 60:00}";
    }

    // Army Strength (1.5 4.3.2): each side's share of the remaining Healthy
    // manpower. Both ratios are 0 when nobody has Healthy soldiers left.
    public static void StrengthRatios(int playerHealthy, int enemyHealthy, out float playerRatio, out float enemyRatio)
    {
        int player = Mathf.Max(0, playerHealthy);
        int enemy = Mathf.Max(0, enemyHealthy);
        int total = player + enemy;

        if (total <= 0)
        {
            playerRatio = 0f;
            enemyRatio = 0f;
            return;
        }

        playerRatio = (float)player / total;
        enemyRatio = (float)enemy / total;
    }

    // Smooth transition toward a target (HP bars, 1.5 6.2): covers about 99%
    // of the remaining distance in `duration` seconds and snaps at the end.
    // Retargeting mid-way just continues from the current value.
    public static float Approach(float current, float target, float deltaTime, float duration)
    {
        if (duration <= 0f || deltaTime <= 0f)
            return deltaTime > 0f ? target : current;

        float next = target + (current - target) * Mathf.Exp(-4.6f * deltaTime / duration);
        return Mathf.Abs(next - target) < 0.001f ? target : next;
    }
}
