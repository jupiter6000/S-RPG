using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Battle Overview HUD (Phase 1.5, 4.3; UI wireframe page 1_BATTLE_HUD):
//   HUD.ARMY_STRENGTH  top-center, above the timer: Player vs Enemy share of Healthy
//   HUD.TIMER          top-center: elapsed simulated battle time, MM:SS
//   HUD.MENU_BTN       top-right: opens the Battle Menu
// Presentation only: reads unit state through events, never changes it.
public class BattleHUD : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BattleMenu battleMenu;

    [Header("Canvas")]
    [Tooltip("Above the unit cards (10), below the pause label (90), menu (95) and result screen (100).")]
    [SerializeField] private int canvasSortingOrder = 20;

    [Header("Army Strength (4.3.2)")]
    [SerializeField] private Vector2 strengthOffset = new(0f, -20f);
    [SerializeField] private Vector2 strengthSize = new(600f, 24f);
    [SerializeField] private Color playerColor = new(0.30f, 0.69f, 0.31f, 1f);
    [SerializeField] private Color enemyColor = new(0.90f, 0.22f, 0.21f, 1f);
    [SerializeField] private Color strengthBackground = new(0f, 0f, 0f, 0.45f);
    [SerializeField] private bool showPercentages = true;
    [SerializeField] private float percentFontSize = 16f;

    [Header("Battle Timer (4.3.1)")]
    [SerializeField] private Vector2 timerOffset = new(0f, -52f);
    [SerializeField] private Vector2 timerSize = new(120f, 40f);
    [SerializeField] private float timerFontSize = 28f;
    [SerializeField] private Color timerBackground = new(0f, 0f, 0f, 0.45f);

    [Header("Menu Button (4.3.4)")]
    [SerializeField] private Vector2 menuButtonOffset = new(-20f, -20f);
    [SerializeField] private Vector2 menuButtonSize = new(80f, 50f);
    [SerializeField] private string menuButtonLabel = "Menu";
    [SerializeField] private float menuButtonFontSize = 20f;
    [SerializeField] private Color buttonColor = new(0.15f, 0.15f, 0.18f, 0.9f);
    [SerializeField] private Color textColor = Color.white;

    private readonly List<ArmyController> armies = new();

    private GameObject hudRoot;
    private RectTransform playerSegment;
    private RectTransform enemySegment;
    private TextMeshProUGUI playerPercent;
    private TextMeshProUGUI enemyPercent;
    private TextMeshProUGUI timerText;

    private float elapsed;
    private int shownSeconds = -1;

    // Read by tests or other presentation (e.g. a future result summary).
    public float ElapsedBattleTime => elapsed;

    private void OnEnable()
    {
        ArmyController.AnyArmyInitialized += OnArmyInitialized;
    }

    private void OnDisable()
    {
        ArmyController.AnyArmyInitialized -= OnArmyInitialized;

        foreach (ArmyController army in armies)
            Unsubscribe(army);

        armies.Clear();
    }

    private void Start()
    {
        BuildHud();

        // Units spawned before this component was enabled.
        foreach (ArmyController army in FindObjectsByType<ArmyController>(FindObjectsSortMode.None))
            Register(army);

        RefreshStrength();
        RefreshTimer(force: true);
    }

    private void Update()
    {
        // Simulated time: Time.deltaTime is 0 while any pause source is active,
        // so the timer stops for Tactical Pause and the Battle Menu (4.3.1).
        if (!BattleEndController.IsBattleOver)
            elapsed += Time.deltaTime;

        RefreshTimer(force: false);
    }

    // ---- Army Strength --------------------------------------------------

    private void OnArmyInitialized(ArmyController army)
    {
        Register(army);
        RefreshStrength();
    }

    private void Register(ArmyController army)
    {
        if (army == null || armies.Contains(army))
            return;

        armies.Add(army);
        army.HealthChanged += OnArmyChanged;
        army.Defeated += OnArmyChanged;
        army.LeftBattlefield += OnArmyChanged;
    }

    private void Unsubscribe(ArmyController army)
    {
        if (ReferenceEquals(army, null))
            return;

        army.HealthChanged -= OnArmyChanged;
        army.Defeated -= OnArmyChanged;
        army.LeftBattlefield -= OnArmyChanged;
    }

    private void OnArmyChanged(ArmyController army) => RefreshStrength();

    // Healthy of every unit still on the battlefield. Routed units count until
    // they leave; eliminated units count 0 (4.3.2).
    private void RefreshStrength()
    {
        if (playerSegment == null)
            return;

        int player = 0;
        int enemy = 0;

        foreach (ArmyController army in armies)
        {
            if (army == null || !army.IsOnBattlefield)
                continue;

            if (army.Faction == ArmyFaction.Player)
                player += army.Healthy;
            else
                enemy += army.Healthy;
        }

        HudFormulas.StrengthRatios(player, enemy, out float playerRatio, out float enemyRatio);

        // Player fills from the left, Enemy from the right.
        playerSegment.anchorMax = new Vector2(playerRatio, 1f);
        enemySegment.anchorMin = new Vector2(1f - enemyRatio, 0f);

        if (showPercentages)
        {
            playerPercent.text = playerRatio > 0f ? $"{Mathf.RoundToInt(playerRatio * 100f)}%" : "";
            enemyPercent.text = enemyRatio > 0f ? $"{Mathf.RoundToInt(enemyRatio * 100f)}%" : "";
        }
    }

    // ---- Timer ----------------------------------------------------------

    private void RefreshTimer(bool force)
    {
        if (timerText == null)
            return;

        int seconds = Mathf.FloorToInt(elapsed);

        if (!force && seconds == shownSeconds)
            return;

        shownSeconds = seconds;
        timerText.text = HudFormulas.FormatBattleTime(elapsed);
    }

    // ---- Layout ---------------------------------------------------------

    private void BuildHud()
    {
        hudRoot = RuntimeUi.CreateCanvas("BattleHUD", transform, canvasSortingOrder, receivesClicks: true);
        Vector2 topCenter = new(0.5f, 1f);

        // HUD.ARMY_STRENGTH
        Image strength = RuntimeUi.CreateImage("ArmyStrength", hudRoot.transform, strengthBackground);
        RuntimeUi.Place(strength.rectTransform, topCenter, strengthOffset, strengthSize);

        Image player = RuntimeUi.CreateImage("Player", strength.transform, playerColor);
        playerSegment = player.rectTransform;
        playerSegment.anchorMin = Vector2.zero;
        playerSegment.anchorMax = new Vector2(0.5f, 1f);
        playerSegment.offsetMin = Vector2.zero;
        playerSegment.offsetMax = Vector2.zero;

        Image enemy = RuntimeUi.CreateImage("Enemy", strength.transform, enemyColor);
        enemySegment = enemy.rectTransform;
        enemySegment.anchorMin = new Vector2(0.5f, 0f);
        enemySegment.anchorMax = Vector2.one;
        enemySegment.offsetMin = Vector2.zero;
        enemySegment.offsetMax = Vector2.zero;

        playerPercent = RuntimeUi.CreateText("PlayerPercent", strength.transform, "", percentFontSize,
            textColor, FontStyles.Bold, TextAlignmentOptions.Left);
        RuntimeUi.Stretch(playerPercent.rectTransform);
        playerPercent.margin = new Vector4(8f, 0f, 8f, 0f);
        playerPercent.gameObject.SetActive(showPercentages);

        enemyPercent = RuntimeUi.CreateText("EnemyPercent", strength.transform, "", percentFontSize,
            textColor, FontStyles.Bold, TextAlignmentOptions.Right);
        RuntimeUi.Stretch(enemyPercent.rectTransform);
        enemyPercent.margin = new Vector4(8f, 0f, 8f, 0f);
        enemyPercent.gameObject.SetActive(showPercentages);

        // HUD.TIMER
        Image timerBox = RuntimeUi.CreateImage("BattleTimer", hudRoot.transform, timerBackground);
        RuntimeUi.Place(timerBox.rectTransform, topCenter, timerOffset, timerSize);
        timerText = RuntimeUi.CreateText("Time", timerBox.transform, "00:00", timerFontSize, textColor, FontStyles.Bold);
        RuntimeUi.Stretch(timerText.rectTransform);

        // HUD.MENU_BTN
        Button menuButton = RuntimeUi.CreateButton("MenuButton", hudRoot.transform, menuButtonLabel,
            menuButtonFontSize, buttonColor, textColor, OnMenuButton);
        RuntimeUi.Place((RectTransform)menuButton.transform, new Vector2(1f, 1f), menuButtonOffset, menuButtonSize);
    }

    private void OnMenuButton()
    {
        if (battleMenu != null)
            battleMenu.Open();
    }
}
