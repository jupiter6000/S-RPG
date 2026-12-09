
using UnityEngine;

// Real-time with pause.
// Press the pause key (Space by default) to freeze the battle.
// While paused the player can still select armies and give orders;
// they are carried out as soon as the battle resumes.
public class BattlePauseController : MonoBehaviour
{
    [SerializeField] private KeyCode pauseKey = KeyCode.Space;
    [SerializeField] private bool showPauseLabel = true;

    public static bool IsPaused { get; private set; }

    // When locked (e.g. the battle is over), the player can't unpause.
    public static bool IsLocked { get; private set; }

    private GUIStyle labelStyle;

    // Reset static state even when domain reload is disabled.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsPaused = false;
        IsLocked = false;
    }

    private void Update()
    {
        if (!IsLocked && Input.GetKeyDown(pauseKey))
            TogglePause();
    }

    public void TogglePause()
    {
        SetPaused(!IsPaused);
    }

    public void SetPaused(bool paused)
    {
        if (IsLocked && !paused)
            return;

        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;

        Debug.Log(paused ? "Battle paused." : "Battle resumed.");
    }

    // Pause and keep the battle paused until the scene is reloaded.
    public void PauseAndLock()
    {
        SetPaused(true);
        IsLocked = true;
    }

    private void OnDisable()
    {
        // Never leave the game frozen when this component goes away.
        IsLocked = false;

        if (IsPaused)
            SetPaused(false);
    }

    private void OnGUI()
    {
        // A locked pause shows its own screen (e.g. the battle result).
        if (!showPauseLabel || !IsPaused || IsLocked)
            return;

        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 28,
                fontStyle = FontStyle.Bold
            };
            labelStyle.normal.textColor = Color.white;
        }

        GUI.Label(
            new Rect(0f, 20f, Screen.width, 40f),
            $"PAUSED  ({pauseKey} to resume)",
            labelStyle
        );
    }
}
