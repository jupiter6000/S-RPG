using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Combat feedback on a player Unit Card (Phase 1.5, 6.3 - 6.5; wireframe 2_UNIT_CARD):
//   CARD.INCOMING_DMG   "-25" beside the Healthy number, aggregated over a 0.5 s window
//   CARD.FLASH          card flash by the strongest facing in the window
//   CARD.SKILL_ICON     the unit's passive skill; Focus Fire stack count (hidden at 0),
//                       Charge grayed at 50% while not ready
//   CARD.EFFECT_ICON    an enemy skill effect on this unit (e.g. Engaged slow)
// Presentation only: reads attack results, skill state and timed effects.
// Bound by UnitCardUI. Uses game time, so everything stops while paused.
public class UnitCardFeedback : MonoBehaviour
{
    [SerializeField] private CombatFeedbackConfig config;

    [Header("Incoming damage number")]
    [SerializeField] private float incomingGap = 6f;

    [Header("Command Area (Overhaul: CARD.COMMAND_AREA, above the card, shown while selected)")]
    [SerializeField] private Vector2 commandAreaSize = new(240f, 70f);
    [Tooltip("Gap between the card's top edge and the Command Area.")]
    [SerializeField] private float commandAreaGap = 1f;
    [SerializeField] private Color commandAreaColor = new(0f, 0f, 0f, 0.35f);

    [Header("Passive skill slot (CARD.SKILL_SLOT: circle, centered in the Command Area)")]
    [SerializeField] private float skillIconSize = 64f;
    [Tooltip("From the Command Area's top edge, in card pixels.")]
    [SerializeField] private float skillIconTop = 3f;
    [Tooltip("CARD.SKILL_FRAME: ring around the round icon (no art yet; 0 width = none).")]
    [SerializeField] private float skillFrameWidth = 3f;
    [SerializeField] private Color skillFrameColor = new(0.83f, 0.69f, 0.22f, 1f);
    [SerializeField] private float stackFontSize = 26f;
    [Tooltip("Focus Fire stack number color.")]
    [SerializeField] private Color stackColor = new(1f, 0.92f, 0.23f, 1f);
    [Tooltip("Dark outline around the stack number, so it reads on any icon.")]
    [SerializeField] private Color stackOutlineColor = new(0f, 0f, 0f, 1f);
    [SerializeField, Range(0f, 0.5f)] private float stackOutlineWidth = 0.3f;
    [Tooltip("Charge not ready: grayed out at 50% alpha.")]
    [SerializeField] private Color notReadyTint = new(0.5f, 0.5f, 0.5f, 0.5f);

    [Header("Veteran rank (Overhaul: pentagon frame + rank icon, top-center)")]
    [SerializeField] private VeteranRankArt rankArt;
    [SerializeField] private float rankBadgeSize = 46f;
    [Tooltip("From the card's top-center, in card pixels (positive = up).")]
    [SerializeField] private Vector2 rankBadgeOffset = new(0f, 2f);

    [Header("Effect icon (wireframe CARD.EFFECT_ICON, under the status icon)")]
    [SerializeField] private float effectIconSize = 36f;
    [Tooltip("From the card's top-right corner, in card pixels.")]
    [SerializeField] private Vector2 effectIconOffset = new(-39f, -81f);

    private ArmyController army;
    private TMP_Text healthyText;
    private Image portrait;

    private IncomingDamageAggregator aggregator;
    private TextMeshProUGUI incomingText;

    private Image flash;
    private Color flashColor;
    private float flashTime = -1f;

    private RectTransform commandArea;
    private bool commandAreaVisible;
    private float incomingElapsed;
    private Image skillIcon;
    private TextMeshProUGUI stackText;
    private FocusFireRuntime focusFire;
    private ChargeRuntime charge;
    private int shownStacks = -1;
    private int shownChargeReady = -1;

    private Image effectIcon;
    private VeteranRankBadge rankBadge;
    private readonly List<PassiveSkillDefinition> activeEffects = new();

    private bool grayedOut;

    public float HpBarTransitionDuration => config != null ? config.HpBarTransitionDuration : 0f;

    public void Bind(ArmyController target, TMP_Text healthy, Image portraitImage)
    {
        Unbind();

        army = target;
        healthyText = healthy;
        portrait = portraitImage;
        grayedOut = false;

        if (army == null)
            return;

        aggregator = new IncomingDamageAggregator(config != null ? config.AggregationTimeout : 0.5f);
        army.AttackReceived += OnAttackReceived;

        if (army.Effects != null)
        {
            army.Effects.EffectApplied += OnEffectApplied;
            army.Effects.EffectExpired += OnEffectExpired;
        }

        SetupSkillSlot();
        RefreshEffectIcon();
        RefreshRank();
    }

    public void Unbind()
    {
        if (!ReferenceEquals(army, null))
        {
            army.AttackReceived -= OnAttackReceived;

            if (!ReferenceEquals(army.Effects, null))
            {
                army.Effects.EffectApplied -= OnEffectApplied;
                army.Effects.EffectExpired -= OnEffectExpired;
            }
        }

        army = null;
        focusFire = null;
        charge = null;
        activeEffects.Clear();
        aggregator?.Clear();
        HideIncoming();
        RefreshEffectIcon();
    }

    private void OnDestroy() => Unbind();

    // Eliminated or routed-and-left: hide every temporary indicator (5.3.4).
    public void SetGrayedOut(bool value)
    {
        grayedOut = value;

        if (!grayedOut)
            return;

        aggregator?.Clear();
        HideIncoming();
        flashTime = -1f;
        if (flash != null)
            flash.gameObject.SetActive(false);

        activeEffects.Clear();
        RefreshEffectIcon();

        if (stackText != null)
            stackText.gameObject.SetActive(false);

        SetCommandAreaVisible(false);
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        UpdateIncoming(deltaTime);
        UpdateFlash(deltaTime);
        UpdateSkillState();
        RefreshRank();
    }

    // ---- Veteran rank (7.2) ----------------------------------------------

    // Polled (an int compare): the level only changes when EXP is awarded at
    // the end of the battle, and the badge must update then.
    private void RefreshRank()
    {
        if (army == null || army.Veteran == null)
            return;

        if (rankBadge == null)
        {
            rankBadge = new VeteranRankBadge(transform, rankBadgeSize, rankArt);
            RuntimeUi.Place(rankBadge.Rect, new Vector2(0.5f, 1f), rankBadgeOffset,
                new Vector2(rankBadgeSize, rankBadgeSize));
        }

        rankBadge.SetLevel(army.Veteran.Level);
    }

    // ---- Incoming damage (6.3, 6.4) -------------------------------------

    private void OnAttackReceived(AttackResult result)
    {
        if (grayedOut || result.Damage <= 0 || aggregator == null)
            return;

        bool opened = aggregator.AddHit(result.Damage, result.Direction);
        if (opened)
            incomingElapsed = 0f; // the float-up runs once per window, not per hit (6.4)

        ShowIncoming(aggregator.AccumulatedDamage);

        // Flash on the first hit, and again whenever the strongest facing rises.
        if (opened || flashColor != GetFlashColor(aggregator.StrongestFacing))
            StartFlash(aggregator.StrongestFacing);
    }

    private void UpdateIncoming(float deltaTime)
    {
        if (aggregator == null || !aggregator.IsAggregating)
            return;

        if (aggregator.Tick(deltaTime))
        {
            HideIncoming();
            return;
        }

        incomingElapsed += deltaTime;

        // Fade out over the last part of the window.
        float fade = config != null ? config.IncomingFadeOut : 0f;
        float alpha = fade > 0f ? Mathf.Clamp01(aggregator.Remaining / fade) : 1f;
        if (incomingText != null)
        {
            incomingText.alpha = alpha;
            PlaceIncomingText(); // the Healthy number may have changed width
        }
    }

    private void ShowIncoming(int accumulated)
    {
        if (healthyText == null)
            return;

        if (incomingText == null)
            incomingText = CreateIncomingText();

        incomingText.text = $"-{accumulated}";
        incomingText.alpha = 1f;
        PlaceIncomingText();
        incomingText.gameObject.SetActive(true);
    }

    private void HideIncoming()
    {
        if (incomingText != null)
            incomingText.gameObject.SetActive(false);
    }

    // Same row as the Healthy number, starting just right of it, so "150 -20"
    // reads as one line while the Healthy number stays centered.
    // Overhaul: the number starts next to the Healthy number and floats up.
    private void PlaceIncomingText()
    {
        float rowWidth = healthyText.rectTransform.rect.width;
        float healthyWidth = healthyText.GetPreferredValues(healthyText.text).x;
        incomingText.margin = new Vector4(rowWidth * 0.5f + healthyWidth * 0.5f + incomingGap, 0f, 0f, 0f);

        float floatUp = 0f;
        if (config != null && config.IncomingFloatDuration > 0f)
            floatUp = config.IncomingFloatDistance * Mathf.Clamp01(incomingElapsed / config.IncomingFloatDuration);

        // Follow the Healthy number (it moves with the bar) and add the float.
        incomingText.rectTransform.anchoredPosition = healthyText.rectTransform.anchoredPosition + new Vector2(0f, floatUp);
    }

    private TextMeshProUGUI CreateIncomingText()
    {
        RectTransform source = healthyText.rectTransform;
        TextMeshProUGUI text = RuntimeUi.CreateText("IncomingDamage", source.parent, "",
            healthyText.fontSize, config != null ? config.IncomingColor : Color.red,
            FontStyles.Bold, TextAlignmentOptions.Left);

        if (healthyText.font != null)
            text.font = healthyText.font;

        // Readable over the bar and the portrait.
        if (text.fontSharedMaterial != null)
        {
            text.outlineWidth = 0.25f;
            text.outlineColor = new Color32(0, 0, 0, 255);
        }

        RectTransform rect = text.rectTransform;
        rect.anchorMin = source.anchorMin;
        rect.anchorMax = source.anchorMax;
        rect.pivot = source.pivot;
        rect.anchoredPosition = source.anchoredPosition;
        rect.sizeDelta = source.sizeDelta;
        return text;
    }

    // ---- Card flash (6.3) ------------------------------------------------

    private Color GetFlashColor(AttackDirection facing) =>
        config != null ? config.GetFlashColor(facing) : new Color(1f, 1f, 1f, 0.35f);

    private void StartFlash(AttackDirection facing)
    {
        if (flash == null)
            flash = CreateFlash();

        if (flash == null)
            return;

        flashColor = GetFlashColor(facing);
        flashTime = 0f;
        flash.color = flashColor;
        flash.gameObject.SetActive(true);
    }

    private void UpdateFlash(float deltaTime)
    {
        if (flash == null || flashTime < 0f)
            return;

        float duration = config != null ? config.FlashDuration : 0.3f;
        flashTime += deltaTime;

        if (flashTime >= duration)
        {
            flashTime = -1f;
            flash.gameObject.SetActive(false);
            return;
        }

        Color color = flashColor;
        color.a = flashColor.a * (1f - flashTime / duration);
        flash.color = color;
    }

    // Behind the name, HP and icons: first child of the portrait (wireframe note:
    // the flash must not cover essential card information).
    private Image CreateFlash()
    {
        Transform parent = portrait != null ? portrait.transform : transform;
        Image image = RuntimeUi.CreateImage("CardFlash", parent, Color.clear);
        image.transform.SetAsFirstSibling();
        RuntimeUi.Stretch(image.rectTransform);
        image.gameObject.SetActive(false);
        return image;
    }

    // ---- Passive skill slot (6.5, M3) ------------------------------------

    private void SetupSkillSlot()
    {
        PassiveSkillDefinition definition = null;
        if (army.Definition != null && army.Definition.Skills.Count > 0)
            definition = army.Definition.Skills[0];

        foreach (PassiveSkillRuntime runtime in army.Skills)
        {
            if (runtime is FocusFireRuntime f) focusFire = f;
            if (runtime is ChargeRuntime c) charge = c;
        }

        if (definition == null || definition.Icon == null)
        {
            if (skillIcon != null)
                skillIcon.gameObject.SetActive(false);
            return;
        }

        if (skillIcon == null)
            CreateSkillSlot();

        skillIcon.sprite = definition.Icon;
        skillIcon.color = Color.white;
        skillIcon.gameObject.SetActive(true);
        shownStacks = -1;
        shownChargeReady = -1;
        UpdateSkillState();
    }

    // CARD.COMMAND_AREA: sits on top of the card, hidden until the card is selected.
    private void CreateCommandArea()
    {
        Image area = RuntimeUi.CreateImage("CommandArea", transform, commandAreaColor);
        commandArea = area.rectTransform;
        commandArea.anchorMin = new Vector2(0.5f, 1f);
        commandArea.anchorMax = new Vector2(0.5f, 1f);
        commandArea.pivot = new Vector2(0.5f, 0f);
        commandArea.anchoredPosition = new Vector2(0f, commandAreaGap);
        commandArea.sizeDelta = commandAreaSize;
        // Stays active while CreateSkillSlot builds its contents: TextMeshPro only
        // sets itself up (font, material) on an active object, and the stack
        // text's outline needs that. CreateSkillSlot hides it afterwards.
    }

    public void SetCommandAreaVisible(bool visible)
    {
        commandAreaVisible = visible && !grayedOut;
        if (commandArea != null)
            commandArea.gameObject.SetActive(commandAreaVisible);
    }

    private void CreateSkillSlot()
    {
        if (commandArea == null)
            CreateCommandArea();

        Vector2 top = new(0.5f, 1f);
        Vector2 slotOffset = new(0f, -skillIconTop);

        // CARD.SKILL_FRAME: a ring just outside the round icon.
        if (skillFrameWidth > 0f)
        {
            Image ring = RuntimeUi.CreateImage("SkillFrame", commandArea, skillFrameColor);
            ring.sprite = ProceduralSprites.Circle;
            float ringSize = skillIconSize + skillFrameWidth * 2f;
            RuntimeUi.Place(ring.rectTransform, top, slotOffset + new Vector2(0f, skillFrameWidth),
                new Vector2(ringSize, ringSize));
        }

        skillIcon = RuntimeUi.CreateImage("SkillIcon", commandArea, Color.white);
        skillIcon.preserveAspect = true;
        RuntimeUi.Place(skillIcon.rectTransform, top, slotOffset, new Vector2(skillIconSize, skillIconSize));

        stackText = RuntimeUi.CreateText("Stacks", skillIcon.transform, "", stackFontSize,
            stackColor, FontStyles.Bold);
        RuntimeUi.Stretch(stackText.rectTransform);

        // Per-text material instance (TMP creates it); one per card.
        if (stackOutlineWidth > 0f && stackText.fontSharedMaterial != null)
        {
            stackText.outlineWidth = stackOutlineWidth;
            stackText.outlineColor = stackOutlineColor;
        }
        stackText.gameObject.SetActive(false);

        // Hidden until the card is selected.
        commandArea.gameObject.SetActive(commandAreaVisible);
    }

    // Polled: the skill runtimes have no events. Only touches the UI on change.
    private void UpdateSkillState()
    {
        if (skillIcon == null || army == null || grayedOut)
            return;

        if (focusFire != null)
        {
            int stacks = focusFire.Stacks;
            if (stacks != shownStacks)
            {
                shownStacks = stacks;
                stackText.text = stacks.ToString();
                stackText.gameObject.SetActive(stacks > 0); // hidden at 0 stacks
            }
        }

        if (charge != null)
        {
            int ready = charge.IsCharged ? 1 : 0;
            if (ready != shownChargeReady)
            {
                shownChargeReady = ready;
                skillIcon.color = ready == 1 ? Color.white : notReadyTint;
            }
        }
    }

    // ---- Effect icon (enemy skill effects on this unit) -----------------

    private void OnEffectApplied(object key, bool refreshed)
    {
        if (grayedOut || key is not PassiveSkillDefinition definition || definition.Icon == null)
            return;

        if (!activeEffects.Contains(definition))
            activeEffects.Add(definition);

        RefreshEffectIcon();
    }

    private void OnEffectExpired(object key)
    {
        if (key is PassiveSkillDefinition definition && activeEffects.Remove(definition))
            RefreshEffectIcon();
    }

    private void RefreshEffectIcon()
    {
        PassiveSkillDefinition shown = activeEffects.Count > 0 ? activeEffects[0] : null;

        if (shown != null && effectIcon == null)
        {
            effectIcon = RuntimeUi.CreateImage("EffectIcon", transform, Color.white);
            effectIcon.preserveAspect = true;
            RuntimeUi.Place(effectIcon.rectTransform, new Vector2(1f, 1f), effectIconOffset,
                new Vector2(effectIconSize, effectIconSize));
        }

        if (effectIcon == null)
            return;

        effectIcon.gameObject.SetActive(shown != null);
        if (shown != null)
            effectIcon.sprite = shown.Icon;
    }
}
