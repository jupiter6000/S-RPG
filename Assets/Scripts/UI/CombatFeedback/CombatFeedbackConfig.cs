using UnityEngine;

// Presentation settings for combat feedback (Phase 1.5, section 6).
// All colors, labels, sizes and timings live here, not in UI scripts (6.6).
[CreateAssetMenu(menuName = "S-RPG/Presentation/Combat Feedback Config", fileName = "CombatFeedbackConfig")]
public class CombatFeedbackConfig : ScriptableObject
{
    [Header("Outgoing damage text (6.2): selected player unit's hits only")]
    [SerializeField] private Color frontColor = Color.white;
    [SerializeField] private Color flankColor = new(1f, 0.55f, 0f, 1f);    // orange
    [SerializeField] private Color rearColor = new(0.95f, 0.15f, 0.15f, 1f); // red
    [SerializeField] private string flankLabel = "Flank!";
    [SerializeField] private string rearLabel = "Backstab!!";
    [SerializeField] private float frontScale = 1f;
    [SerializeField] private float flankScale = 1.1f;
    [SerializeField] private float rearScale = 1.5f;
    [Tooltip("Font size in UI pixels at 1920 x 1080.")]
    [SerializeField] private float damageFontSize = 20f;
    [Tooltip("Display duration in seconds (game time).")]
    [SerializeField, Min(0.1f)] private float damageDuration = 1f;
    [Tooltip("How far the text floats up over its duration, in tiles.")]
    [SerializeField] private float damageFloatTiles = 0.5f;
    [Tooltip("Where the text starts, in world units above the target's position (above its HP bar).")]
    [SerializeField] private float damageStartHeight = 0.85f;
    [Tooltip("Offset between texts from rapid hits on the same target, in UI pixels (up, then to the side).")]
    [SerializeField] private Vector2 overlapOffset = new(14f, 18f);
    [Tooltip("The last part of the duration in which the text fades out (0-1).")]
    [SerializeField, Range(0f, 1f)] private float damageFadeFraction = 0.5f;

    [Header("Charge Morale Shock text (6.5): charges by player Cavalry")]
    [Tooltip("{0} = morale lost.")]
    [SerializeField] private string chargeFormat = "Charged! (-{0} Morale)";
    [SerializeField] private Color chargeColor = new(0.8f, 0.05f, 0.05f, 1f);
    [SerializeField] private float chargeFontSize = 24f;
    [Tooltip("Seconds it rises before disappearing (game time).")]
    [SerializeField, Min(0.1f)] private float chargeDuration = 2f;
    [Tooltip("How far it rises over its duration, in tiles.")]
    [SerializeField] private float chargeFloatTiles = 1.2f;
    [Tooltip("Starts this many UI pixels above the damage text, so the two never overlap.")]
    [SerializeField] private float chargeStartAboveDamage = 36f;
    [SerializeField, Range(0f, 1f)] private float chargeFadeFraction = 0.25f;

    [Header("Shared")]
    [Tooltip("World units per tile, for float distances (grid cell width).")]
    [SerializeField] private float worldUnitsPerTile = 1.5f;

    [Header("HP bar transition (6.2, 6.3)")]
    [Tooltip("Seconds for the visible bar to catch up with the real values. Gameplay values change instantly.")]
    [SerializeField, Range(0.01f, 1f)] private float hpBarTransitionDuration = 0.25f;

    [Header("Incoming damage on player cards (6.3, 6.4)")]
    [Tooltip("Aggregation window: closes when no damage arrives for this long.")]
    [SerializeField, Min(0.05f)] private float aggregationTimeout = 0.5f;
    [Tooltip("The number fades out over the last part of the window, in seconds.")]
    [SerializeField, Min(0f)] private float incomingFadeOut = 0.2f;
    [SerializeField] private Color incomingColor = new(0.83f, 0.18f, 0.18f, 1f);
    [Tooltip("Overhaul: the number floats up this many card pixels after it appears.")]
    [SerializeField] private float incomingFloatDistance = 18f;
    [Tooltip("Seconds the float-up takes (once per aggregation window).")]
    [SerializeField, Min(0f)] private float incomingFloatDuration = 0.5f;

    [Header("Card flash (6.3): strongest facing in the window")]
    [SerializeField] private Color frontFlash = new(1f, 1f, 1f, 0.35f);       // no color, flash only
    [SerializeField] private Color flankFlash = new(1f, 0.55f, 0.55f, 0.45f); // light red
    [SerializeField] private Color rearFlash = new(0.9f, 0.1f, 0.1f, 0.55f);  // medium red
    [SerializeField, Min(0.05f)] private float flashDuration = 0.3f;

    public float DamageFontSize => damageFontSize;
    public float DamageDuration => damageDuration;
    public float DamageFloatWorld => damageFloatTiles * worldUnitsPerTile;
    public float DamageStartHeight => damageStartHeight;
    public Vector2 OverlapOffset => overlapOffset;
    public float DamageFadeFraction => damageFadeFraction;

    public string ChargeFormat => chargeFormat;
    public Color ChargeColor => chargeColor;
    public float ChargeFontSize => chargeFontSize;
    public float ChargeDuration => chargeDuration;
    public float ChargeFloatWorld => chargeFloatTiles * worldUnitsPerTile;
    public float ChargeStartAboveDamage => chargeStartAboveDamage;
    public float ChargeFadeFraction => chargeFadeFraction;

    public float HpBarTransitionDuration => hpBarTransitionDuration;

    public float AggregationTimeout => aggregationTimeout;
    public float IncomingFadeOut => incomingFadeOut;
    public Color IncomingColor => incomingColor;
    public float IncomingFloatDistance => incomingFloatDistance;
    public float IncomingFloatDuration => incomingFloatDuration;
    public float FlashDuration => flashDuration;

    public Color GetDamageColor(AttackDirection direction) => direction switch
    {
        AttackDirection.Flank => flankColor,
        AttackDirection.Rear => rearColor,
        _ => frontColor
    };

    public float GetDamageScale(AttackDirection direction) => direction switch
    {
        AttackDirection.Flank => flankScale,
        AttackDirection.Rear => rearScale,
        _ => frontScale
    };

    // Front attacks have no label (6.2).
    public string GetDamageLabel(AttackDirection direction) => direction switch
    {
        AttackDirection.Flank => flankLabel,
        AttackDirection.Rear => rearLabel,
        _ => ""
    };

    public Color GetFlashColor(AttackDirection direction) => direction switch
    {
        AttackDirection.Flank => flankFlash,
        AttackDirection.Rear => rearFlash,
        _ => frontFlash
    };

    // "125 Flank!" or "100" (one text object; the label is part of it).
    public string FormatDamage(int damage, AttackDirection direction)
    {
        string label = GetDamageLabel(direction);
        return string.IsNullOrEmpty(label) ? damage.ToString() : $"{damage} {label}";
    }

    public string FormatCharge(float moraleLoss) => string.Format(chargeFormat, moraleLoss.ToString("0.#"));
}
