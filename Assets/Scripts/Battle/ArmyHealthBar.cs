using UnityEngine;
using UnityEngine.UI;

// HP bar above a unit on the battlefield (Project Context 13.1):
// Healthy | Wounded | Casualty, with the Phase 1 shading from the Addendum.
//
// Enemy units also show a Morale Indicator next to the bar
// (Phase 1.5, 5.4; wireframe OVERHEAD.MORALE_DOT): a small fixed circle,
// Blue = Steady, Orange-Red = Shaken, White + blinking = Routed. It goes
// away with the unit when the unit is eliminated or leaves the battlefield.
// Presentation only: it reads the unit's runtime morale state.
public class ArmyHealthBar : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ArmyController army;

    [Tooltip("Healthy fill (Image type Filled, horizontal). Wounded and Casualty layers are created from it.")]
    [SerializeField] private Image fillImage;

    [SerializeField] private ManpowerBarColors colors = ManpowerBarColors.Default;

    [Tooltip("HP bar transition timing (1.5 6.2). Without it the bar changes instantly.")]
    [SerializeField] private CombatFeedbackConfig feedbackConfig;

    [Header("Enemy Morale Indicator (1.5 5.4)")]
    [SerializeField] private bool showEnemyMorale = true;
    [Tooltip("Diameter in HP bar canvas units (the bar is 12 high).")]
    [SerializeField] private float moraleDotSize = 18f;
    [Tooltip("Gap between the right end of the HP bar and the dot.")]
    [SerializeField] private float moraleDotGap = 2f;
    [SerializeField] private Color steadyColor = new(0.118f, 0.533f, 0.898f, 1f);   // blue
    [SerializeField] private Color shakenColor = new(1f, 0.341f, 0.133f, 1f);      // orange-red
    [SerializeField] private Color routedColor = Color.white;
    [Tooltip("Routed blink: full cycle in seconds (game time). Kept slow, not aggressive.")]
    [SerializeField, Min(0.2f)] private float routedBlinkPeriod = 1f;
    [SerializeField, Range(0f, 1f)] private float routedBlinkMinOpacity = 0.25f;

    private ManpowerBarView view;
    private Image moraleDot;
    private bool moraleChecked;
    private float blinkTime;

    private void Awake()
    {
        if (army == null)
            army = GetComponentInParent<ArmyController>();

        if (fillImage != null)
            view = new ManpowerBarView(fillImage, colors);
    }

    private void OnDestroy()
    {
        if (army != null)
            army.MoraleStateChanged -= OnMoraleStateChanged;
    }

    private void LateUpdate()
    {
        if (army == null || view == null || army.MaxHP <= 0)
            return;

        // Gameplay values are final at once; the bar eases toward them (6.2).
        view.SetTarget(army.Healthy, army.Wounded, army.Casualty, army.MaxHP);
        view.Tick(Time.deltaTime, feedbackConfig != null ? feedbackConfig.HpBarTransitionDuration : 0f);

        // The faction is only known after the unit is initialized.
        if (!moraleChecked)
            SetupMoraleIndicator();

        UpdateBlink();
    }

    // ---- Enemy Morale Indicator ----------------------------------------

    private void SetupMoraleIndicator()
    {
        moraleChecked = true;

        if (!showEnemyMorale || army.Faction != ArmyFaction.Enemy || fillImage == null)
            return;

        RectTransform bar = fillImage.rectTransform.parent as RectTransform;
        if (bar == null)
            return;

        GameObject dotObject = new GameObject("MoraleIndicator", typeof(RectTransform));
        dotObject.transform.SetParent(bar, false);

        RectTransform rect = (RectTransform)dotObject.transform;
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(moraleDotGap, 0f);
        rect.sizeDelta = new Vector2(moraleDotSize, moraleDotSize);

        moraleDot = dotObject.AddComponent<Image>();
        moraleDot.sprite = ProceduralSprites.Circle;
        moraleDot.raycastTarget = false;

        army.MoraleStateChanged += OnMoraleStateChanged;
        ApplyMoraleColor(army.MoraleState);
    }

    private void OnMoraleStateChanged(ArmyController changedArmy, MoraleState state)
    {
        ApplyMoraleColor(state);
    }

    private void ApplyMoraleColor(MoraleState state)
    {
        if (moraleDot == null)
            return;

        blinkTime = 0f; // blinking starts immediately, from full opacity
        moraleDot.color = state switch
        {
            MoraleState.Shaken => shakenColor,
            MoraleState.Routed => routedColor,
            _ => steadyColor
        };
    }

    // Opacity blink while Routed. Game time: it stops while the battle is paused.
    private void UpdateBlink()
    {
        if (moraleDot == null || army.MoraleState != MoraleState.Routed)
            return;

        blinkTime += Time.deltaTime;
        float wave = 0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * blinkTime / routedBlinkPeriod);

        Color color = routedColor;
        color.a = routedColor.a * Mathf.Lerp(routedBlinkMinOpacity, 1f, wave);
        moraleDot.color = color;
    }
}
