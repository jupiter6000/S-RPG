using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Real-time with pause, with independent pause sources (1.5 4.3.3, 4.3.4, 8.5).
//   Tactical (Space): the player can still select units and give orders;
//                     they are carried out when the battle resumes.
//   Menu / Tutorial:  pause the battle and block selection and orders.
//   BattleEnd:        locks the pause until the scene is reloaded.
// The simulation runs only when no source is active.
public class BattlePauseController : MonoBehaviour
{
    [SerializeField] private KeyCode pauseKey = KeyCode.Space;
    [SerializeField] private bool showPauseLabel = true;

    [Header("Pause Label (UI wireframe: HUD.PAUSE_LABEL)")]
    [Tooltip("Same reference resolution as the rest of the UI, so the label scales with the screen.")]
    [SerializeField] private Vector2 referenceResolution = new Vector2(1920f, 1080f);
    [SerializeField] private float labelFontSize = 40f;
    [Tooltip("Distance from the top of the screen to the top of the label, in reference pixels.")]
    [SerializeField] private float labelTopOffset = 335f;
    [SerializeField] private float labelHeight = 60f;
    [SerializeField] private int canvasSortingOrder = 90;

    private static readonly PauseState state = new();

    public static PauseSource ActiveSources => state.Active;

    // Any source active: the simulation is stopped.
    public static bool IsPaused => state.IsPaused;

    public static bool IsTacticalPaused => state.IsTacticalPaused;
    public static bool IsMenuOpen => state.IsMenuOpen;

    // When locked (the battle is over), nothing can unpause.
    public static bool IsLocked => state.IsBattleOver;

    // True while the menu, the tutorial or the end of the battle is up:
    // no unit selection, no orders, no Tactical Pause toggling.
    public static bool IsInputBlocked => state.IsInputBlocked;

    public static event Action<PauseSource> PauseChanged;

    private GameObject labelRoot;

    // Reset static state even when domain reload is disabled.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        state.Clear();
        PauseChanged = null;
    }

    private void Update()
    {
        if (!IsInputBlocked && Input.GetKeyDown(pauseKey))
            ToggleTacticalPause();
    }

    public void ToggleTacticalPause()
    {
        SetSource(PauseSource.Tactical, !IsTacticalPaused);
    }

    public void SetSource(PauseSource source, bool active)
    {
        // Nothing reopens the battle once it is over.
        if (IsLocked && !active)
            return;

        if (!state.Set(source, active))
            return;

        Time.timeScale = IsPaused ? 0f : 1f;
        RefreshLabel();

        Debug.Log($"Pause {(active ? "on" : "off")}: {source}. Active: {state.Active}.");
        PauseChanged?.Invoke(state.Active);
    }

    // Pause and keep the battle paused until the scene is reloaded.
    public void PauseAndLock()
    {
        SetSource(PauseSource.BattleEnd, true);
    }

    private void OnDisable()
    {
        // Never leave the game frozen when this component goes away
        // (scene reload, Restart Battle).
        state.Clear();
        Time.timeScale = 1f;
    }

    // Shown for a Tactical Pause only; the menu, tutorial and result screen
    // have their own screens.
    private void RefreshLabel()
    {
        bool visible = showPauseLabel && IsTacticalPaused && !IsLocked;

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
        rect.sizeDelta = new Vector2(0f, labelHeight);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = $"PAUSED  ({pauseKey} to resume)";
        text.fontSize = labelFontSize;
        text.fontStyle = FontStyles.Bold;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
    }
}
