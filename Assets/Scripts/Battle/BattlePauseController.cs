using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Real-time with pause.
// Press the pause key (Space by default) to freeze the battle.
// While paused the player can still select armies and give orders;
// they are carried out as soon as the battle resumes.
public class BattlePauseController : MonoBehaviour
{
    [SerializeField] private KeyCode pauseKey = KeyCode.Space;
    [SerializeField] private bool showPauseLabel = true;

    [Header("Pause Label (13.6)")]
    [Tooltip("Same reference resolution as the result screen, so the label scales with the screen.")]
    [SerializeField] private Vector2 referenceResolution = new Vector2(1920f, 1080f);
    [SerializeField] private float labelFontSize = 40f;
    [SerializeField] private float labelTopOffset = 30f;
    [SerializeField] private int canvasSortingOrder = 90;

    public static bool IsPaused { get; private set; }

    // When locked (e.g. the battle is over), the player can't unpause.
    public static bool IsLocked { get; private set; }

    private GameObject labelRoot;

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
        RefreshLabel();

        Debug.Log(paused ? "Battle paused." : "Battle resumed.");
    }

    // Pause and keep the battle paused until the scene is reloaded.
    public void PauseAndLock()
    {
        SetPaused(true);
        IsLocked = true;
        RefreshLabel();
    }

    private void OnDisable()
    {
        // Never leave the game frozen when this component goes away.
        IsLocked = false;

        if (IsPaused)
            SetPaused(false);
    }

    // The label is shown only for a normal pause; a locked pause shows
    // its own screen (e.g. the battle result).
    private void RefreshLabel()
    {
        bool visible = showPauseLabel && IsPaused && !IsLocked;

        if (visible && labelRoot == null)
            CreateLabel();

        if (labelRoot != null)
            labelRoot.SetActive(visible);
    }

    // Built at runtime on its own Screen Space Overlay canvas. No
    // GraphicRaycaster: the label never blocks clicks, so orders can still
    // be given while paused.
    private void CreateLabel()
    {
        labelRoot = new GameObject("PauseLabel", typeof(RectTransform));
        labelRoot.transform.SetParent(transform, false);

        Canvas canvas = labelRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = canvasSortingOrder;

        CanvasScaler scaler = labelRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = referenceResolution;
        scaler.matchWidthOrHeight = 0.5f;

        GameObject textObject = new GameObject("Text", typeof(RectTransform));
        textObject.transform.SetParent(labelRoot.transform, false);

        RectTransform rect = (RectTransform)textObject.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -labelTopOffset);
        rect.sizeDelta = new Vector2(0f, labelFontSize * 1.5f);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = $"PAUSED  ({pauseKey} to resume)";
        text.fontSize = labelFontSize;
        text.fontStyle = FontStyles.Bold;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
    }
}
