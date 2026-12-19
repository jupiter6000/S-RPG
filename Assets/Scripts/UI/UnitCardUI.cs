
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

    [Header("Morale State Indicator (10.2, 14)")]
    [Tooltip("Shaken: cracks drawn over the card.")]
    [SerializeField] private Sprite crackSprite;

    [Tooltip("Routed: white flag in the card's top-right corner.")]
    [SerializeField] private Sprite whiteFlagSprite;

    [SerializeField] private float whiteFlagSize = 72f;
    [SerializeField] private Vector2 whiteFlagOffset = new Vector2(-8f, -8f);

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
    private bool hasLeftBattlefield;
    private Image crackOverlay;
    private Image whiteFlag;
    private Image statusIcon;

    public ArmyController Army => army;
    public bool IsDefeated => isDefeated;

    private void Awake()
    {
        if (!TryGetComponent(out canvasGroup))
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        if (portrait != null)
            portraitBaseColor = portrait.color;

        // Skills are out of scope for Phase 1: keep the slots as a hidden placeholder.
        if (skillPanel != null)
            skillPanel.SetActive(false);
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

        RefreshHealth();
        RefreshState();
        RefreshStatusIcon();
        RefreshMoraleIndicator();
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
    }

    private void OnHealthChanged(ArmyController changedArmy)
    {
        RefreshHealth();
    }

    private void OnDefeated(ArmyController defeatedArmy)
    {
        isDefeated = true;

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
        RefreshState();
        RefreshStatusIcon();
        RefreshMoraleIndicator();
    }

    // Steady: nothing. Shaken: cracks. Routed: white flag (10.2).
    // Eliminated units show only the grayed-out card.
    private void RefreshMoraleIndicator()
    {
        MoraleState state = army != null ? army.MoraleState : MoraleState.Steady;

        bool showCracks = !isDefeated && state == MoraleState.Shaken;
        bool showFlag = !isDefeated && state == MoraleState.Routed;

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
        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return image;
    }

    private Image CreateWhiteFlag()
    {
        Image image = CreateImage("RoutedWhiteFlag", whiteFlagSprite);
        RectTransform rect = image.rectTransform;
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = whiteFlagOffset;
        rect.sizeDelta = new Vector2(whiteFlagSize, whiteFlagSize);
        return image;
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
    private void RefreshHealth()
    {
        if (army == null)
            return;

        if (hpBar == null && hpFill != null)
            hpBar = new ManpowerBarView(hpFill, hpBarColors);

        if (hpBar != null)
            hpBar.Refresh(army.Healthy, army.Wounded, army.Casualty, maxHP);

        if (hpText != null)
        {
            hpText.text = isDefeated
                ? defeatedLabel
                : $"{army.Healthy}/{maxHP}";
        }
    }

    private void RefreshState()
    {
        bool isSelected =
            !isDefeated &&
            army != null &&
            selection != null &&
            selection.SelectedArmy == army;

        if (background != null)
        {
            background.color = isDefeated
                ? defeatedColor
                : isSelected ? selectedColor : normalColor;
        }

        if (portrait != null)
        {
            portrait.color = isDefeated
                ? new Color(
                    portraitBaseColor.r * 0.4f,
                    portraitBaseColor.g * 0.4f,
                    portraitBaseColor.b * 0.4f,
                    portraitBaseColor.a)
                : portraitBaseColor;
        }

        if (canvasGroup != null)
            canvasGroup.alpha = isDefeated ? defeatedAlpha : 1f;
    }
}
