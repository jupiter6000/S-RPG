
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Creates one unit card per Player Army as Armies are spawned.
// The bar resizes itself to fit any number of cards.
// Number keys 1-9 select the matching card's Army.
[RequireComponent(typeof(RectTransform))]
public class UnitCardBar : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private UnitCardUI cardPrefab;
    [SerializeField] private ArmySelectionManager selectionManager;

    [Header("Cards")]
    [SerializeField] private ArmyFaction faction = ArmyFaction.Player;

    [Tooltip("Card size relative to the prefab (240 x 360 at 1.0).")]
    [SerializeField, Range(0.2f, 1.5f)] private float cardScale = 0.6f;

    [SerializeField] private int padding = 10;
    [SerializeField] private float spacing = 10f;

    [Header("Hotkeys")]
    [SerializeField] private bool numberKeysSelectCards = true;

    private readonly List<UnitCardUI> cards = new();
    private Image barBackground;

    public IReadOnlyList<UnitCardUI> Cards => cards;

    private void Awake()
    {
        if (selectionManager == null)
            selectionManager = FindAnyObjectByType<ArmySelectionManager>();

        TryGetComponent(out barBackground);

        ConfigureLayout();
        RefreshBarVisibility();
    }

    private void OnEnable()
    {
        // Armies are spawned in ArmySpawner.Start, after every OnEnable,
        // so subscribing here catches all of them in spawn order.
        ArmyController.AnyArmyInitialized += OnArmyInitialized;
    }

    private void OnDisable()
    {
        ArmyController.AnyArmyInitialized -= OnArmyInitialized;
    }

    private void Update()
    {
        if (!numberKeysSelectCards)
            return;

        int count = Mathf.Min(cards.Count, 9);

        for (int i = 0; i < count; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i) ||
                Input.GetKeyDown(KeyCode.Keypad1 + i))
            {
                cards[i].TrySelect();
                return;
            }
        }
    }

    private void OnArmyInitialized(ArmyController army)
    {
        if (army == null || army.Faction != faction)
            return;

        AddCard(army);
    }

    private void AddCard(ArmyController army)
    {
        if (cardPrefab == null)
        {
            Debug.LogError("UnitCardBar: Card prefab is not assigned.");
            return;
        }

        foreach (UnitCardUI existing in cards)
        {
            if (existing.Army == army)
                return;
        }

        UnitCardUI card = Instantiate(cardPrefab, transform);
        card.transform.localScale = Vector3.one * cardScale;
        card.name = $"UnitCard_{cards.Count + 1}";

        int hotkey = numberKeysSelectCards && cards.Count < 9
            ? cards.Count + 1
            : 0;

        card.Bind(army, selectionManager, hotkey);
        cards.Add(card);

        RefreshBarVisibility();
    }

    private void ConfigureLayout()
    {
        if (!TryGetComponent(out HorizontalLayoutGroup layout))
            layout = gameObject.AddComponent<HorizontalLayoutGroup>();

        layout.padding = new RectOffset(padding, padding, padding, padding);
        layout.spacing = spacing;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        // Use each card's scaled size, so cardScale works with the layout.
        layout.childScaleWidth = true;
        layout.childScaleHeight = true;

        if (!TryGetComponent(out ContentSizeFitter fitter))
            fitter = gameObject.AddComponent<ContentSizeFitter>();

        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private void RefreshBarVisibility()
    {
        if (barBackground != null)
            barBackground.enabled = cards.Count > 0;
    }
}
