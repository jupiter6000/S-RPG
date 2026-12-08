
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

    private GUIStyle labelStyle;

    // Reset static state even when domain reload is disabled.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsPaused = false;
    }

    private void Update()
    {
        if (Input.GetKeyDown(pauseKey))
            TogglePause();
    }

    public void TogglePause()
    {
        SetPaused(!IsPaused);
    }

    public void SetPaused(bool paused)
    {
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;

        Debug.Log(paused ? "Battle paused." : "Battle resumed.");
    }

    private void OnDisable()
    {
        // Never leave the game frozen when this component goes away.
        if (IsPaused)
            SetPaused(false);
    }

    private void OnGUI()
    {
        if (!showPauseLabel || !IsPaused)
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
