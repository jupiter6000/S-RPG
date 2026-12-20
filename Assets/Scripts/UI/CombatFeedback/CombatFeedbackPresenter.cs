using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Floating combat text on the battlefield (Phase 1.5, 6.2 and 6.5):
//   Outgoing damage   only hits by the currently selected player unit:
//                     "100" (white), "125 Flank!" (orange, x1.1), "150 Backstab!!" (red, x1.5);
//                     floats up 0.5 tiles and fades over 1 s; rapid hits on the same
//                     target are offset so they never fully overlap.
//   Charge shock      "Charged! (-X Morale)" for charges by player Cavalry, on any
//                     target; starts above the damage text and rises for 2 s.
// Values come from the resolved AttackResult; nothing is calculated here.
// Game time: texts stop moving and fading while the battle is paused.
public class CombatFeedbackPresenter : MonoBehaviour
{
    [SerializeField] private CombatFeedbackConfig config;
    [SerializeField] private ArmySelectionManager selection;

    [Tooltip("Above the unit cards (10), below the HUD (20).")]
    [SerializeField] private int canvasSortingOrder = 15;
    [SerializeField] private int initialPoolSize = 12;

    private sealed class FloatingText
    {
        public TextMeshProUGUI Text;
        public ArmyController Target;
        public Vector3 WorldStart;
        public Vector2 ScreenOffset;
        public float FloatWorld;
        public float Duration;
        public float FadeFraction;
        public float Elapsed;
        public Color Color;
        public bool IsDamage;
        public bool Active;
    }

    private readonly List<FloatingText> texts = new();
    private readonly List<ArmyController> armies = new();

    private RectTransform canvasRect;
    private Camera worldCamera;
    private Material outlinedMaterial;

    private void OnEnable()
    {
        ArmyController.AnyArmyInitialized += Register;
    }

    private void OnDisable()
    {
        ArmyController.AnyArmyInitialized -= Register;

        foreach (ArmyController army in armies)
            if (!ReferenceEquals(army, null))
                army.AttackResolved -= OnAttackResolved;

        armies.Clear();
    }

    private void Start()
    {
        GameObject canvas = RuntimeUi.CreateCanvas("CombatFeedback", transform, canvasSortingOrder, receivesClicks: false);
        canvasRect = (RectTransform)canvas.transform;

        for (int i = 0; i < initialPoolSize; i++)
            texts.Add(CreateText());

        foreach (ArmyController army in FindObjectsByType<ArmyController>(FindObjectsSortMode.None))
            Register(army);
    }

    private void OnDestroy()
    {
        if (outlinedMaterial != null)
            Destroy(outlinedMaterial);
    }

    private void Register(ArmyController army)
    {
        if (army == null || armies.Contains(army))
            return;

        armies.Add(army);
        army.AttackResolved += OnAttackResolved;
    }

    private void OnAttackResolved(AttackResult result)
    {
        if (config == null || result.Attacker == null || result.Target == null)
            return;

        if (result.Attacker.Faction != ArmyFaction.Player)
            return;

        Vector3 start = result.Target.transform.position + Vector3.up * config.DamageStartHeight;

        // 6.2: only the selected player unit's successful hits.
        bool selected = selection != null && selection.SelectedArmy == result.Attacker;
        if (selected && result.Damage > 0)
            SpawnDamage(result, start);

        // 6.5: every Charge by player Cavalry that applied Morale Shock.
        if (result.IsChargeAttack && result.MoraleLoss > 0f)
            SpawnCharge(result, start);
    }

    private void SpawnDamage(AttackResult result, Vector3 start)
    {
        // Count this target's damage texts still on screen, to offset the new one.
        int stacked = 0;
        foreach (FloatingText other in texts)
            if (other.Active && other.IsDamage && other.Target == result.Target)
                stacked++;

        Vector2 step = config.OverlapOffset;
        int index = Mathf.Min(stacked, 3);
        float side = index == 0 ? 0f : (index % 2 == 1 ? 1f : -1f);
        Vector2 offset = new(side * step.x, index * step.y);

        FloatingText text = Rent();
        text.Target = result.Target;
        text.IsDamage = true;
        text.WorldStart = start;
        text.ScreenOffset = offset;
        text.FloatWorld = config.DamageFloatWorld;
        text.Duration = config.DamageDuration;
        text.FadeFraction = config.DamageFadeFraction;
        text.Color = config.GetDamageColor(result.Direction);
        text.Text.fontSize = config.DamageFontSize * config.GetDamageScale(result.Direction);
        text.Text.text = config.FormatDamage(result.Damage, result.Direction);
        Show(text);
    }

    private void SpawnCharge(AttackResult result, Vector3 start)
    {
        FloatingText text = Rent();
        text.Target = result.Target;
        text.IsDamage = false;
        text.WorldStart = start;
        text.ScreenOffset = new Vector2(0f, config.ChargeStartAboveDamage);
        text.FloatWorld = config.ChargeFloatWorld;
        text.Duration = config.ChargeDuration;
        text.FadeFraction = config.ChargeFadeFraction;
        text.Color = config.ChargeColor;
        text.Text.fontSize = config.ChargeFontSize;
        text.Text.text = config.FormatCharge(result.MoraleLoss);
        Show(text);
    }

    private void Show(FloatingText text)
    {
        text.Elapsed = 0f;
        text.Active = true;
        text.Text.color = text.Color;
        text.Text.gameObject.SetActive(true);
        Position(text);
    }

    private void LateUpdate()
    {
        float deltaTime = Time.deltaTime;

        foreach (FloatingText text in texts)
        {
            if (!text.Active)
                continue;

            text.Elapsed += deltaTime;
            if (text.Elapsed >= text.Duration)
            {
                text.Active = false;
                text.Text.gameObject.SetActive(false);
                continue;
            }

            Position(text);

            float t = text.Elapsed / text.Duration;
            float fadeStart = 1f - text.FadeFraction;
            float alpha = text.FadeFraction > 0f && t > fadeStart
                ? 1f - (t - fadeStart) / text.FadeFraction
                : 1f;

            Color color = text.Color;
            color.a *= Mathf.Clamp01(alpha);
            text.Text.color = color;
        }
    }

    private void Position(FloatingText text)
    {
        if (worldCamera == null)
            worldCamera = Camera.main;

        if (worldCamera == null || canvasRect == null)
            return;

        float t = text.Duration > 0f ? Mathf.Clamp01(text.Elapsed / text.Duration) : 0f;
        Vector3 world = text.WorldStart + Vector3.up * (text.FloatWorld * t);
        Vector3 screen = worldCamera.WorldToScreenPoint(world);

        bool visible = screen.z > 0f;
        text.Text.enabled = visible;
        if (!visible)
            return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);
        text.Text.rectTransform.anchoredPosition = local + text.ScreenOffset;
    }

    private FloatingText Rent()
    {
        foreach (FloatingText text in texts)
            if (!text.Active)
                return text;

        FloatingText created = CreateText();
        texts.Add(created);
        return created;
    }

    private FloatingText CreateText()
    {
        TextMeshProUGUI label = RuntimeUi.CreateText("FloatingText", canvasRect, "", 20f, Color.white, FontStyles.Bold);
        RectTransform rect = label.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(400f, 60f);
        label.textWrappingMode = TextWrappingModes.NoWrap;

        // One shared outlined material keeps the text readable on any ground.
        if (outlinedMaterial == null && label.fontSharedMaterial != null)
        {
            outlinedMaterial = new Material(label.fontSharedMaterial) { name = "CombatText (Outline)" };
            outlinedMaterial.EnableKeyword(ShaderUtilities.Keyword_Outline);
            outlinedMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.2f);
            outlinedMaterial.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0f, 0f, 0f, 0.85f));
        }

        if (outlinedMaterial != null)
            label.fontSharedMaterial = outlinedMaterial;

        label.gameObject.SetActive(false);
        return new FloatingText { Text = label };
    }
}
