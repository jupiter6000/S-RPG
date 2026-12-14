
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Victory / Defeat screen (Project Context 16.2, 16.3). Presentation only.
//
//   VICTORY / DEFEAT
//   Casualty report:      Player | AI
//     Total Healthy         ...  | ...
//     Total Wounded         ...  | ...
//     Total Casualty        ...  | ...
//   EXP gained by every surviving unit (level-ups highlighted), e.g.
//     Guard: +45 EXP, Level 1→2, Morale +10
//   [Restart]
//
// Built at runtime as a screen-space uGUI canvas that scales with the
// screen (reference 1920 x 1080), so the scene needs no extra objects.
public class BattleResultScreen : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BattleEndController battleEnd;
    [SerializeField] private VeteranProgression veteranProgression;

    [Header("Layout")]
    [SerializeField] private Vector2 referenceResolution = new Vector2(1920f, 1080f);
    [SerializeField] private float panelWidth = 760f;
    [SerializeField] private float titleFontSize = 72f;
    [SerializeField] private float headerFontSize = 30f;
    [SerializeField] private float textFontSize = 26f;
    [SerializeField] private int canvasSortingOrder = 100;

    [Header("Colors")]
    [SerializeField] private Color backdropColor = new Color(0f, 0f, 0f, 0.6f);
    [SerializeField] private Color panelColor = new Color(0.08f, 0.08f, 0.1f, 0.95f);
    [SerializeField] private Color victoryColor = new Color(1f, 0.85f, 0.2f, 1f);
    [SerializeField] private Color defeatColor = new Color(0.9f, 0.25f, 0.2f, 1f);
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color dimTextColor = new Color(0.75f, 0.75f, 0.75f, 1f);
    [SerializeField] private Color levelUpColor = new Color(1f, 0.85f, 0.2f, 1f);
    [SerializeField] private Color buttonColor = new Color(0.25f, 0.45f, 0.75f, 1f);

    [Header("Text")]
    [SerializeField] private string victoryTitle = "VICTORY";
    [SerializeField] private string defeatTitle = "DEFEAT";
    [SerializeField] private string restartLabel = "Restart";

    private GameObject screenRoot;

    private void Awake()
    {
        if (battleEnd == null)
            battleEnd = FindAnyObjectByType<BattleEndController>();

        if (veteranProgression == null)
            veteranProgression = FindAnyObjectByType<VeteranProgression>();
    }

    private void OnEnable()
    {
        // Show after EXP is awarded, so the EXP lines are complete.
        if (veteranProgression != null)
            veteranProgression.ExpAwarded += OnExpAwarded;
        else if (battleEnd != null)
            battleEnd.BattleEnded += OnBattleEnded;
    }

    private void OnDisable()
    {
        if (veteranProgression != null)
            veteranProgression.ExpAwarded -= OnExpAwarded;

        if (battleEnd != null)
            battleEnd.BattleEnded -= OnBattleEnded;
    }

    private void OnExpAwarded(IReadOnlyList<VeteranProgression.Result> results)
    {
        Show(results);
    }

    private void OnBattleEnded(BattleResult result)
    {
        Show(null);
    }

    // ==========================================
    // BUILD
    // ==========================================

    private void Show(IReadOnlyList<VeteranProgression.Result> expResults)
    {
        if (screenRoot != null || battleEnd == null)
            return;

        bool victory = battleEnd.Result == BattleResult.Victory;

        RectTransform panel = CreateCanvasAndPanel();

        // Title
        AddText(panel, victory ? victoryTitle : defeatTitle, titleFontSize,
            victory ? victoryColor : defeatColor, FontStyles.Bold, TextAlignmentOptions.Center);

        // Casualty report (16.2)
        AddText(panel, "Casualty report", headerFontSize, textColor, FontStyles.Bold, TextAlignmentOptions.Center);
        AddCasualtyTable(panel);

        // Veteran EXP and level-ups (16.3)
        if (expResults != null)
            AddExpLines(panel, expResults);

        AddRestartButton(panel);
    }

    private RectTransform CreateCanvasAndPanel()
    {
        screenRoot = new GameObject("BattleResultScreen", typeof(RectTransform));
        screenRoot.transform.SetParent(transform, false);

        Canvas canvas = screenRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = canvasSortingOrder;

        CanvasScaler scaler = screenRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = referenceResolution;
        scaler.matchWidthOrHeight = 0.5f;

        screenRoot.AddComponent<GraphicRaycaster>();

        // Full-screen backdrop: also blocks clicks on the battlefield.
        Image backdrop = CreateUIObject("Backdrop", screenRoot.transform).AddComponent<Image>();
        Stretch(backdrop.rectTransform);
        backdrop.color = backdropColor;

        // Centered panel that grows with its content.
        GameObject panelObject = CreateUIObject("Panel", screenRoot.transform);
        RectTransform panel = (RectTransform)panelObject.transform;
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(panelWidth, 0f);

        panelObject.AddComponent<Image>().color = panelColor;

        VerticalLayoutGroup layout = panelObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(40, 40, 30, 30);
        layout.spacing = 14f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = panelObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        return panel;
    }

    private void AddCasualtyTable(RectTransform panel)
    {
        Totals player = Sum(battleEnd.PlayerArmies);
        Totals ai = Sum(battleEnd.EnemyArmies);

        GameObject tableObject = CreateUIObject("CasualtyTable", panel);
        GridLayoutGroup grid = tableObject.AddComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        grid.cellSize = new Vector2((panelWidth - 80f) / 3f, textFontSize * 1.6f);
        grid.childAlignment = TextAnchor.UpperCenter;

        LayoutElement element = tableObject.AddComponent<LayoutElement>();
        element.preferredHeight = grid.cellSize.y * 4f;

        AddCell(tableObject.transform, "", dimTextColor, FontStyles.Normal);
        AddCell(tableObject.transform, "Player", textColor, FontStyles.Bold);
        AddCell(tableObject.transform, "AI", textColor, FontStyles.Bold);

        AddRow(tableObject.transform, "Total Healthy", player.Healthy, ai.Healthy);
        AddRow(tableObject.transform, "Total Wounded", player.Wounded, ai.Wounded);
        AddRow(tableObject.transform, "Total Casualty", player.Casualty, ai.Casualty);
    }

    private void AddRow(Transform table, string label, int playerValue, int aiValue)
    {
        AddCell(table, label, dimTextColor, FontStyles.Normal);
        AddCell(table, playerValue.ToString(), textColor, FontStyles.Normal);
        AddCell(table, aiValue.ToString(), textColor, FontStyles.Normal);
    }

    private void AddCell(Transform table, string value, Color color, FontStyles style)
    {
        TextMeshProUGUI cell = CreateText(table, value, textFontSize, color, style, TextAlignmentOptions.Center);
        cell.name = "Cell";
    }

    // 16.3: EXP gained for every surviving unit; level-ups highlighted.
    private void AddExpLines(RectTransform panel, IReadOnlyList<VeteranProgression.Result> results)
    {
        AddText(panel, "Experience", headerFontSize, textColor, FontStyles.Bold, TextAlignmentOptions.Center);

        AddExpGroup(panel, results, ArmyFaction.Player, "Player");
        AddExpGroup(panel, results, ArmyFaction.Enemy, "AI");
    }

    private void AddExpGroup(
        RectTransform panel,
        IReadOnlyList<VeteranProgression.Result> results,
        ArmyFaction faction,
        string groupName)
    {
        bool any = false;

        foreach (VeteranProgression.Result result in results)
        {
            if (result.Unit == null || result.Unit.Faction != faction)
                continue;

            if (!any)
            {
                AddText(panel, groupName, textFontSize, dimTextColor, FontStyles.Italic, TextAlignmentOptions.Left);
                any = true;
            }

            string line = $"{result.Unit.Definition.UnitName}: +{result.ExpGained} EXP";

            if (result.LeveledUp)
            {
                line += $", Level {result.OldLevel}→{result.NewLevel}";

                if (!string.IsNullOrEmpty(result.NewBonuses))
                    line += $", {result.NewBonuses}";
            }

            AddText(panel, line, textFontSize,
                result.LeveledUp ? levelUpColor : textColor,
                result.LeveledUp ? FontStyles.Bold : FontStyles.Normal,
                TextAlignmentOptions.Left);
        }

        if (!any)
            AddText(panel, $"{groupName}: no surviving units", textFontSize, dimTextColor, FontStyles.Italic, TextAlignmentOptions.Left);
    }

    private void AddRestartButton(RectTransform panel)
    {
        GameObject buttonObject = CreateUIObject("RestartButton", panel);
        Image background = buttonObject.AddComponent<Image>();
        background.color = buttonColor;

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(OnRestartClicked);

        LayoutElement element = buttonObject.AddComponent<LayoutElement>();
        element.preferredHeight = textFontSize * 2.4f;

        TextMeshProUGUI label = CreateText(buttonObject.transform, restartLabel, headerFontSize,
            textColor, FontStyles.Bold, TextAlignmentOptions.Center);
        Stretch(label.rectTransform);
    }

    private void OnRestartClicked()
    {
        // 16.2: restart the battle with its initial state.
        if (battleEnd != null)
            battleEnd.RestartBattle();
    }

    // ==========================================
    // HELPERS
    // ==========================================

    private readonly struct Totals
    {
        public readonly int Healthy;
        public readonly int Wounded;
        public readonly int Casualty;

        public Totals(int healthy, int wounded, int casualty)
        {
            Healthy = healthy;
            Wounded = wounded;
            Casualty = casualty;
        }
    }

    // Every unit that took part, including eliminated and departed ones.
    private static Totals Sum(IReadOnlyList<ArmyController> units)
    {
        int healthy = 0, wounded = 0, casualty = 0;

        foreach (ArmyController unit in units)
        {
            if (unit == null)
                continue;

            healthy += unit.Healthy;
            wounded += unit.Wounded;
            casualty += unit.Casualty;
        }

        return new Totals(healthy, wounded, casualty);
    }

    private void AddText(
        RectTransform panel, string value, float size, Color color,
        FontStyles style, TextAlignmentOptions alignment)
    {
        TextMeshProUGUI text = CreateText(panel, value, size, color, style, alignment);
        LayoutElement element = text.gameObject.AddComponent<LayoutElement>();
        element.preferredHeight = size * 1.35f;
    }

    private static TextMeshProUGUI CreateText(
        Transform parent, string value, float size, Color color,
        FontStyles style, TextAlignmentOptions alignment)
    {
        TextMeshProUGUI text = CreateUIObject("Text", parent).AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.fontStyle = style;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    private static GameObject CreateUIObject(string objectName, Transform parent)
    {
        GameObject uiObject = new GameObject(objectName, typeof(RectTransform));
        uiObject.transform.SetParent(parent, false);
        return uiObject;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
