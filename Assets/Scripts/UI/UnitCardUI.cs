
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One card in the unit card bar. Shows a Player Army's name, portrait
// and HP, highlights it while selected, grays out when it is defeated,
// and selects the Army when clicked.
[RequireComponent(typeof(RectTransform))]
public class UnitCardUI : MonoBehaviour, IPointerClickHandler
{
    [Header("References")]
    [SerializeField] private Image background;
    [SerializeField] private Image portrait;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text hpText;
    [SerializeField] private Image hpFill;

    [Tooltip("Placeholder for later phases. Hidden in Phase 1.")]
    [SerializeField] private GameObject skillPanel;

    [Header("Card Colors")]
    [SerializeField] private Color normalColor = new Color(0.8f, 0.8f, 0.8f, 1f);
    [SerializeField] private Color selectedColor = new Color(1f, 0.85f, 0.2f, 1f);
    [SerializeField] private Color defeatedColor = new Color(0.3f, 0.3f, 0.3f, 1f);

    [Header("HP bar (14, Addendum): Healthy | Wounded | Casualty")]
    [SerializeField] private ManpowerBarColors hpBarColors = ManpowerBarColors.Default;

    [Header("Defeated")]
    [SerializeField, Range(0f, 1f)] private float defeatedAlpha = 0.55f;
    [SerializeField] private string defeatedLabel = "Defeated";

    [Header("Card art (Unit Card Overhaul Addendum, wireframe 2.1_UNIT_CARD_Overhaul)")]
    [Tooltip("The unit name is removed: the portrait identifies the unit.")]
    [SerializeField] private bool showUnitName = false;
    [Tooltip("CARD.FRAME: drawn over the portrait.")]
    [SerializeField] private Sprite frameSprite;
    [Tooltip("Frame drawn over the HP bar.")]
    [SerializeField] private Sprite hpBarFrameSprite;
    [Tooltip("How far the HP bar frame extends past the bar: left, top, right, bottom (card pixels).")]
    [SerializeField] private Vector4 hpBarFramePadding = new Vector4(5f, 1f, 4.6f, 0.75f);
    [Tooltip("The Healthy number sits in the middle of the green (Healthy) part of the bar.")]
    [SerializeField] private bool healthyTextFollowsHealthyBar = true;

    [Header("Selected outline (gradient)")]
    [SerializeField] private Color selectedOutlineTop = new Color(1f, 1f, 0.4f, 1f);       // #FFFF66
    [SerializeField] private Color selectedOutlineBottom = new Color(1f, 0.843f, 0f, 1f);  // #FFD700
    [SerializeField] private int selectedOutlineThickness = 6;
    [Tooltip("How far the outline sits outside the card edge.")]
    [SerializeField] private float selectedOutlineMargin = 3f;

    [Header("Morale Presentation (1.5 5.3)")]
    [Tooltip("Shaken: cracks over the portrait, under the name, HP and icons.")]
    [SerializeField] private Sprite crackSprite;
    [Tooltip("Shaken: subtle looping animation (frames and timing).")]
    [SerializeField] private UiOverlayAnimation shakenAnimation;

    [Tooltip("Routed: white flag in the center of the card.")]
    [SerializeField] private Sprite whiteFlagSprite;
    [Tooltip("Routed: subtle white flag animation (frames and timing).")]
    [SerializeField] private UiOverlayAnimation routedFlagAnimation;

    [SerializeField] private float whiteFlagSize = 120f;
    [Tooltip("Offset from the card center.")]
    [SerializeField] private Vector2 whiteFlagOffset = Vector2.zero;

    [Header("Routed unit left the battlefield (1.5 5.3.4)")]
    [Tooltip("Shown instead of the HP numbers. Card is grayed like an eliminated one.")]
    [SerializeField] private string leftBattlefieldLabel = "Routed";

    [Header("Battle Status Indicator (1.5 4.2.3, wireframe CARD.STATUS_ICON)")]
    [Tooltip("Idle: hourglass.")]
    [SerializeField] private Sprite idleIcon;
    [Tooltip("Engaged and Attacking: crossed swords.")]
    [SerializeField] private Sprite fightingIcon;
    [Tooltip("Moving: a running figure.")]
    [SerializeField] private Sprite movingIcon;
    [Tooltip("Hold Position: a shield.")]
    [SerializeField] private Sprite holdIcon;
    [SerializeField] private float statusIconSize = 36f;
    [Tooltip("From the card's top-right corner, in card pixels.")]
    [SerializeField] private Vector2 statusIconOffset = new Vector2(-6f, -6f);

    private ArmyController army;
    private ArmySelectionManager selection;
    private CanvasGroup canvasGroup;
    private Color portraitBaseColor = Color.white;
    private int maxHP;
    private bool isDefeated;
    private ManpowerBarView hpBar;
    private UnitCardFeedback feedback;
    private bool hasLeftBattlefield;
    private Image crackOverlay;
    private Image whiteFlag;
    private Image statusIcon;
    private Image selectedOutline;
    private Vector2 hpTextBasePosition;

    public ArmyController Army => army;
    public bool IsDefeated => isDefeated;

    // Eliminated and routed-then-left share the grayed-out look (5.3.4);
    // the runtime outcomes stay separate (isDefeated / hasLeftBattlefield).
    private bool IsGrayedOut => isDefeated || hasLeftBattlefield;

    private void Awake()
    {
        if (!TryGetComponent(out canvasGroup))
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        // Incoming damage, card flash, skill slot and effect icon (1.5 6.3 - 6.5).
        if (!TryGetComponent(out feedback))
            feedback = gameObject.AddComponent<UnitCardFeedback>();

        if (portrait != null)
            portraitBaseColor = portrait.color;

        // The old Phase 1 skill slots stay hidden; UnitCardFeedback draws the
        // passive skill in the Command Area (CARD.COMMAND_AREA).
        if (skillPanel != null)
            skillPanel.SetActive(false);

        // Overhaul: no unit name (the portrait identifies the unit).
        if (!showUnitName && nameText != null)
        {
            Transform namePanel = nameText.transform.parent != transform && nameText.transform.parent != null
                ? nameText.transform.parent
                : nameText.transform;
            namePanel.gameObject.SetActive(false);
        }

        if (hpText != null)
        {
            hpTextBasePosition = hpText.rectTransform.anchoredPosition;
        }

        CreateCardFrame();
        CreateHpBarFrame();
    }

    // CARD.FRAME: over the portrait (and the cracks / flash drawn on it),
    // under the status icons and overlays added later.
    private void CreateCardFrame()
    {
        if (frameSprite == null)
            return;

        Image frame = CreateImage("CardFrame", frameSprite);
        frame.preserveAspect = false;
        RectTransform rect = frame.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        if (portrait != null && portrait.transform.parent == transform)
            frame.transform.SetSiblingIndex(portrait.transform.GetSiblingIndex() + 1);
    }

    // Frame over the HP bar, under the Healthy number.
    private void CreateHpBarFrame()
    {
        if (hpBarFrameSprite == null || hpFill == null)
            return;

        Transform panel = hpFill.transform.parent;
        GameObject frameObject = new GameObject("HpBarFrame", typeof(RectTransform));
        frameObject.transform.SetParent(panel, false);

        Image frame = frameObject.AddComponent<Image>();
        frame.sprite = hpBarFrameSprite;
        frame.raycastTarget = false;

        RectTransform rect = frame.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(-hpBarFramePadding.x, -hpBarFramePadding.w);
        rect.offsetMax = new Vector2(hpBarFramePadding.z, hpBarFramePadding.y);

        if (hpText != null && hpText.transform.parent == panel)
            frame.transform.SetSiblingIndex(hpText.transform.GetSiblingIndex());
        else
            frame.transform.SetAsLastSibling();
    }

    private void OnDestroy()
    {
        Unbind();
    }

    // Connect this card to an Army.
    public void Bind(
        ArmyController target,
        ArmySelectionManager selectionManager)
    {
        Unbind();

        if (target == null)
            return;

        army = target;
        selection = selectionManager;
        maxHP = army.MaxHP;
        isDefeated = army.IsDead;

        if (nameText != null)
        {
            nameText.text = army.Definition.UnitName;
        }

        if (portrait != null && army.Definition.Portrait != null)
            portrait.sprite = army.Definition.Portrait;

        army.HealthChanged += OnHealthChanged;
        army.Defeated += OnDefeated;
        army.MoraleStateChanged += OnMoraleStateChanged;
        army.LeftBattlefield += OnLeftBattlefield;
        hasLeftBattlefield = army.HasLeftBattlefield;

        if (army.Commands != null)
            army.Commands.StateChanged += OnStateChanged;

        if (selection != null)
            selection.SelectionChanged += OnSelectionChanged;

        if (feedback != null)
        {
            feedback.Bind(army, hpText, portrait);
            feedback.SetGrayedOut(IsGrayedOut);
        }

        RefreshHealth(instant: true);
        RefreshState();
        RefreshStatusIcon();
        RefreshMoraleIndicator();
    }

    private void Start()
    {
        // The Healthy number sits on the colored bar: a dark outline keeps it
        // readable. Set here, not in Awake, so the text's own Awake (which
        // loads its font and material) has surely run.
        // (TMP gives this text its own material instance; one per card.)
        if (hpText != null && hpText.fontSharedMaterial != null)
        {
            hpText.outlineWidth = 0.25f;
            hpText.outlineColor = new Color32(0, 0, 0, 255);
        }
    }

    // HP bar transition toward the latest values (1.5 6.3), in game time.
    private void Update()
    {
        if (hpBar != null && feedback != null)
            hpBar.Tick(Time.deltaTime, feedback.HpBarTransitionDuration);

        // Keep the Healthy number centered on the green part as the bar moves.
        if (healthyTextFollowsHealthyBar && hpBar != null && hpText != null && !IsGrayedOut)
        {
            float width = hpText.rectTransform.rect.width;
            float shift = -0.5f * width * (1f - hpBar.ShownHealthyRatio);
            hpText.rectTransform.anchoredPosition = hpTextBasePosition + new Vector2(shift, 0f);
        }
    }

    // Select this card's Army. Returns false if it can't be selected.
    public bool TrySelect()
    {
        if (isDefeated || hasLeftBattlefield || army == null || selection == null)
            return false;

        selection.SelectArmy(army);
        return true;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            TrySelect();
    }

    private void Unbind()
    {
        // ReferenceEquals: the Army may already be destroyed by Unity,
        // but its C# events can and should still be unsubscribed.
        if (!ReferenceEquals(army, null))
        {
            army.HealthChanged -= OnHealthChanged;
            army.Defeated -= OnDefeated;
            army.MoraleStateChanged -= OnMoraleStateChanged;
            army.LeftBattlefield -= OnLeftBattlefield;

            if (!ReferenceEquals(army.Commands, null))
                army.Commands.StateChanged -= OnStateChanged;
        }

        if (!ReferenceEquals(selection, null))
            selection.SelectionChanged -= OnSelectionChanged;

        if (feedback != null)
            feedback.Unbind();
    }

    private void OnHealthChanged(ArmyController changedArmy)
    {
        RefreshHealth();
    }

    private void OnDefeated(ArmyController defeatedArmy)
    {
        isDefeated = true;

        if (feedback != null)
            feedback.SetGrayedOut(true);

        defeatedArmy.HealthChanged -= OnHealthChanged;
        defeatedArmy.Defeated -= OnDefeated;

        RefreshHealth();
        RefreshState();
        RefreshStatusIcon();
        RefreshMoraleIndicator();
    }

    private void OnSelectionChanged(ArmyController selectedArmy)
    {
        RefreshState();
    }

    private void OnStateChanged(UnitCommandController unitCommands, UnitState state)
    {
        RefreshStatusIcon();
    }

    private void OnMoraleStateChanged(ArmyController changedArmy, MoraleState state)
    {
        RefreshMoraleIndicator();
        RefreshStatusIcon();
    }

    // The routed unit escaped: the card keeps its white flag but the unit
    // can no longer be selected.
    private void OnLeftBattlefield(ArmyController departedArmy)
    {
        hasLeftBattlefield = true;

        if (feedback != null)
            feedback.SetGrayedOut(true);
        RefreshHealth();
        RefreshState();
        RefreshStatusIcon();
        RefreshMoraleIndicator();
    }

    // Steady: nothing. Shaken: cracks. Routed: white flag (10.2).
    // Eliminated units show only the grayed-out card.
    private void RefreshMoraleIndicator()
    {
        MoraleState state = army != null ? army.MoraleState : MoraleState.Steady;

        // 5.3.3 / 5.3.4: the flag shows while the routed unit is still on the
        // battlefield; every temporary indicator hides once the card is grayed out.
        bool showCracks = !IsGrayedOut && state == MoraleState.Shaken;
        bool showFlag = !IsGrayedOut && state == MoraleState.Routed;

        if (showCracks && crackOverlay == null && crackSprite != null)
            crackOverlay = CreateCrackOverlay();

        if (showFlag && whiteFlag == null && whiteFlagSprite != null)
            whiteFlag = CreateWhiteFlag();

        if (crackOverlay != null)
            crackOverlay.gameObject.SetActive(showCracks);

        if (whiteFlag != null)
            whiteFlag.gameObject.SetActive(showFlag);
    }

    private Image CreateCrackOverlay()
    {
        Image image = CreateImage("ShakenCracks", crackSprite);
        image.preserveAspect = false;

        // First child of the portrait: drawn over the portrait but under the
        // name, HP panel and icons, so it never hides them (5.3.2).
        if (portrait != null)
        {
            image.transform.SetParent(portrait.transform, false);
            image.transform.SetAsFirstSibling();
        }

        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        AddAnimation(image, shakenAnimation);
        return image;
    }

    private Image CreateWhiteFlag()
    {
        // Overhaul: 64 x 64 in the card center, opacity pulse 30% -> 100% every 3 s
        // (timing in the RoutedWhiteFlag animation asset).
        Image image = CreateImage("RoutedWhiteFlag", whiteFlagSprite);
        RectTransform rect = image.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = whiteFlagOffset;
        rect.sizeDelta = new Vector2(whiteFlagSize, whiteFlagSize);

        AddAnimation(image, routedFlagAnimation);
        return image;
    }

    private static void AddAnimation(Image image, UiOverlayAnimation animationData)
    {
        if (animationData == null)
            return;

        image.gameObject.AddComponent<UiOverlayAnimator>().Setup(animationData);
    }

    private Image CreateImage(string objectName, Sprite sprite)
    {
        GameObject imageObject = new GameObject(objectName, typeof(RectTransform));
        imageObject.transform.SetParent(transform, false);
        imageObject.transform.SetAsLastSibling();

        Image image = imageObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    // One icon for the unit's operational state, top-right (1.5 4.2.3).
    // Hidden when Routed (the white flag shows instead), eliminated or gone.
    private void RefreshStatusIcon()
    {
        Sprite sprite = GetStatusSprite();

        if (sprite != null && statusIcon == null)
            statusIcon = CreateStatusIcon();

        if (statusIcon == null)
            return;

        statusIcon.gameObject.SetActive(sprite != null);

        if (sprite != null)
            statusIcon.sprite = sprite;
    }

    private Sprite GetStatusSprite()
    {
        if (army == null || isDefeated || hasLeftBattlefield || army.MoraleState == MoraleState.Routed)
            return null;

        return army.State switch
        {
            UnitState.Idle => idleIcon,
            UnitState.Engaged => fightingIcon,
            UnitState.Attacking => fightingIcon,
            UnitState.Moving => movingIcon,
            UnitState.Holding => holdIcon,
            _ => null // Routed
        };
    }

    private Image CreateStatusIcon()
    {
        Image image = CreateImage("StatusIcon", null);
        RectTransform rect = image.rectTransform;
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = statusIconOffset;
        rect.sizeDelta = new Vector2(statusIconSize, statusIconSize);

        // White pictograms: a soft shadow keeps them readable on light portraits.
        Shadow shadow = image.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
        shadow.effectDistance = new Vector2(1.5f, -1.5f);
        return image;
    }

    // Current HP (= Healthy) and the Healthy | Wounded | Casualty bar (14).
    private void RefreshHealth(bool instant = false)
    {
        if (army == null)
            return;

        if (hpBar == null && hpFill != null)
            hpBar = new ManpowerBarView(hpFill, hpBarColors);

        // The bar eases toward the new values; the gameplay values are already final.
        if (hpBar != null)
            hpBar.SetTarget(army.Healthy, army.Wounded, army.Casualty, maxHP, instant);

        if (hpText != null)
        {
            hpText.text = isDefeated
                ? defeatedLabel
                : hasLeftBattlefield
                    ? leftBattlefieldLabel
                    : army.Healthy.ToString(); // Healthy only (1.5 6.3)
        }
    }

    private void RefreshState()
    {
        bool isSelected =
            !IsGrayedOut &&
            army != null &&
            selection != null &&
            selection.SelectedArmy == army;

        if (background != null)
        {
            background.color = IsGrayedOut
                ? defeatedColor
                : isSelected ? selectedColor : normalColor;
        }

        if (portrait != null)
        {
            portrait.color = IsGrayedOut
                ? new Color(
                    portraitBaseColor.r * 0.4f,
                    portraitBaseColor.g * 0.4f,
                    portraitBaseColor.b * 0.4f,
                    portraitBaseColor.a)
                : portraitBaseColor;
        }

        if (canvasGroup != null)
            canvasGroup.alpha = IsGrayedOut ? defeatedAlpha : 1f;

        // Gradient outline (#FFFF66 -> #FFD700) and the Command Area while selected.
        SetSelectedOutline(isSelected);

        if (feedback != null)
            feedback.SetCommandAreaVisible(isSelected);

        if (IsGrayedOut && hpText != null)
            hpText.rectTransform.anchoredPosition = hpTextBasePosition;
    }

    private void SetSelectedOutline(bool visible)
    {
        if (visible && selectedOutline == null)
        {
            RectTransform card = (RectTransform)transform;
            Vector2 size = card.rect.size + Vector2.one * (selectedOutlineMargin * 2f);
            Sprite sprite = ProceduralSprites.GradientFrame(
                Mathf.RoundToInt(size.x), Mathf.RoundToInt(size.y), selectedOutlineThickness,
                selectedOutlineTop, selectedOutlineBottom);

            selectedOutline = CreateImage("SelectedOutline", sprite);
            selectedOutline.preserveAspect = false;
            RectTransform rect = selectedOutline.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = -Vector2.one * selectedOutlineMargin;
            rect.offsetMax = Vector2.one * selectedOutlineMargin;
        }

        if (selectedOutline != null)
        {
            selectedOutline.gameObject.SetActive(visible);
            if (visible)
                selectedOutline.transform.SetAsLastSibling();
        }
    }
}
