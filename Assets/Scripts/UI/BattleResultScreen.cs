using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Battle Result screen (Phase 1.5, 7.3; UI wireframe page 6_BATTLE_RESULT):
//   RESULT.TITLE        VICTORY (gold) / DEFEAT (red)
//   RESULT.SUMMARY      remaining Healthy of each side, all participating units (7.3.1)
//   RESULT.UNITS.*      Player | Enemy columns, identical rows (7.3.2):
//                       rank badge, name, Healthy | Wounded | Casualty bar (card style),
//                       K / D, final status (Survived / Routed / Eliminated)
//   RESULT.PROGRESSION  surviving player units: EXP progress, or LEVEL UP! with the
//                       bonus from VeteranConfig (7.3.3)
//   RESULT.RESTART      restart the battle
// Shown once, after EXP is awarded. Reads finalized battle data only: the
// battle is locked, so the values cannot change while the screen is up.
public class BattleResultScreen : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BattleEndController battleEnd;
    [SerializeField] private VeteranProgression veteranProgression;

    [Header("Canvas")]
    [SerializeField] private int canvasSortingOrder = 100;

    [Header("Layout (reference pixels, wireframe 6_BATTLE_RESULT)")]
    [SerializeField] private Vector2 panelSize = new(1400f, 960f);
    [SerializeField] private float titleFontSize = 56f;
    [SerializeField] private float summaryFontSize = 26f;
    [SerializeField] private float headerFontSize = 24f;
    [SerializeField] private float rowFontSize = 20f;
    [SerializeField] private float progressionFontSize = 22f;
    [SerializeField] private float rowHeight = 60f;
    [SerializeField] private float rowSpacing = 64f;
    [SerializeField] private float rankBadgeSize = 30f;
    [Tooltip("Same rank art as the Unit Card (pentagon + rank icon), so both match (7.4).")]
    [SerializeField] private VeteranRankArt rankArt;

    [Header("HP bar (same colors as the Unit Card bar, 7.3.2)")]
    [SerializeField] private ManpowerBarColors hpBarColors = ManpowerBarColors.Default;
    [SerializeField] private Color hpBarBackground = new(0.15f, 0.15f, 0.15f, 1f);

    [Header("Colors")]
    [SerializeField] private Color backdropColor = new(0f, 0f, 0f, 0.6f);
    [SerializeField] private Color panelColor = new(0.08f, 0.08f, 0.1f, 0.95f);
    [SerializeField] private Color sectionColor = new(0.14f, 0.15f, 0.19f, 1f);
    [SerializeField] private Color rowColor = new(0.2f, 0.21f, 0.26f, 1f);
    [SerializeField] private Color victoryColor = new(1f, 0.85f, 0.2f, 1f);
    [SerializeField] private Color defeatColor = new(0.9f, 0.25f, 0.2f, 1f);
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color dimTextColor = new(0.75f, 0.75f, 0.75f, 1f);
    [SerializeField] private Color levelUpColor = new(1f, 0.85f, 0.2f, 1f);
    [SerializeField] private Color survivedColor = new(0.45f, 0.85f, 0.45f, 1f);
    [SerializeField] private Color routedColor = new(0.85f, 0.85f, 0.85f, 1f);
    [SerializeField] private Color eliminatedColor = new(0.9f, 0.3f, 0.25f, 1f);
    [SerializeField] private Color buttonColor = new(0.25f, 0.45f, 0.75f, 1f);

    [Header("Labels")]
    [SerializeField] private string victoryTitle = "VICTORY";
    [SerializeField] private string defeatTitle = "DEFEAT";
    [SerializeField] private string playerHealthyLabel = "Player Total Healthy";
    [SerializeField] private string enemyHealthyLabel = "Enemy Total Healthy";
    [SerializeField] private string playerUnitsLabel = "Player Units";
    [SerializeField] private string enemyUnitsLabel = "Enemy Units";
    [SerializeField] private string progressionLabel = "Unit Progression";
    [SerializeField] private string survivedLabel = "Survived";
    [SerializeField] private string routedLabel = "Routed";
    [SerializeField] private string eliminatedLabel = "Eliminated";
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
        // Show after EXP is awarded, so the progression section is complete.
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

    private void OnExpAwarded(IReadOnlyList<VeteranProgression.Result> results) => Show(results);

    private void OnBattleEnded(BattleResult result) => Show(null);

    // ---- Build -----------------------------------------------------------

    private void Show(IReadOnlyList<VeteranProgression.Result> expResults)
    {
        if (screenRoot != null || battleEnd == null)
            return;

        bool victory = battleEnd.Result == BattleResult.Victory;

        screenRoot = RuntimeUi.CreateCanvas("BattleResultScreen", transform, canvasSortingOrder, receivesClicks: true);

        // Backdrop: dims the battlefield and blocks clicks on it.
        Image backdrop = RuntimeUi.CreateImage("Backdrop", screenRoot.transform, backdropColor, raycastTarget: true);
        RuntimeUi.Stretch(backdrop.rectTransform);

        Image panel = RuntimeUi.CreateImage("Panel", screenRoot.transform, panelColor, raycastTarget: true);
        RuntimeUi.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, panelSize);

        // RESULT.TITLE
        AddText(panel.transform, "Title", victory ? victoryTitle : defeatTitle, titleFontSize,
            victory ? victoryColor : defeatColor, FontStyles.Bold, TextAlignmentOptions.Center,
            new Vector2(0f, 10f), new Vector2(600f, 80f), topCenter: true);

        AddSummary(panel.transform);
        AddUnitColumn(panel.transform, playerUnitsLabel, battleEnd.PlayerArmies, new Vector2(40f, 200f));
        AddUnitColumn(panel.transform, enemyUnitsLabel, battleEnd.EnemyArmies, new Vector2(720f, 200f));
        AddProgression(panel.transform, expResults);

        // RESULT.RESTART
        Button restart = RuntimeUi.CreateButton("RestartButton", panel.transform, restartLabel, headerFontSize,
            buttonColor, textColor, OnRestartClicked);
        PlaceTopLeft((RectTransform)restart.transform, new Vector2((panelSize.x - 220f) * 0.5f, 880f), new Vector2(220f, 60f));
    }

    // RESULT.SUMMARY (7.3.1): final Healthy of all participating units,
    // routed ones included; Wounded and Casualty are not counted.
    private void AddSummary(Transform panel)
    {
        int player = SumHealthy(battleEnd.PlayerArmies);
        int enemy = SumHealthy(battleEnd.EnemyArmies);
        float width = 800f;
        float x = (panelSize.x - width) * 0.5f;

        AddText(panel, "PlayerHealthy", $"{playerHealthyLabel}: {player}", summaryFontSize, textColor,
            FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(x, 110f), new Vector2(width * 0.5f, 60f));
        AddText(panel, "EnemyHealthy", $"{enemyHealthyLabel}: {enemy}", summaryFontSize, textColor,
            FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(x + width * 0.5f, 110f), new Vector2(width * 0.5f, 60f));
    }

    // RESULT.UNITS.PLAYER / RESULT.UNITS.ENEMY (7.3.2): identical layouts.
    private void AddUnitColumn(Transform panel, string header, IReadOnlyList<ArmyController> units, Vector2 position)
    {
        Image column = RuntimeUi.CreateImage(header, panel, sectionColor);
        PlaceTopLeft(column.rectTransform, position, new Vector2(640f, 440f));

        AddText(column.transform, "Header", header, headerFontSize, textColor, FontStyles.Bold,
            TextAlignmentOptions.Left, new Vector2(20f, 10f), new Vector2(600f, 32f));

        int index = 0;
        foreach (ArmyController unit in units)
        {
            if (unit == null)
                continue;

            AddUnitRow(column.transform, unit, new Vector2(20f, 50f + index * rowSpacing));
            index++;
        }
    }

    private void AddUnitRow(Transform column, ArmyController unit, Vector2 position)
    {
        Image row = RuntimeUi.CreateImage("Row", column, rowColor);
        PlaceTopLeft(row.rectTransform, position, new Vector2(600f, rowHeight));

        float middle = (rowHeight - rankBadgeSize) * 0.5f;

        // Veteran rank, same badge as the Unit Card (7.4).
        if (unit.Veteran != null)
        {
            VeteranRankBadge badge = new VeteranRankBadge(row.transform, rankBadgeSize, rankArt);
            PlaceTopLeft(badge.Rect, new Vector2(8f, middle), new Vector2(rankBadgeSize, rankBadgeSize));
            badge.SetLevel(unit.Veteran.Level);
        }

        string unitName = unit.Definition != null ? unit.Definition.UnitName : unit.name;
        AddText(row.transform, "Name", unitName, rowFontSize, textColor, FontStyles.Bold,
            TextAlignmentOptions.Left, new Vector2(40f, 0f), new Vector2(100f, rowHeight));

        // Final Healthy | Wounded | Casualty, card styling (7.3.2).
        AddHpBar(row.transform, unit, new Vector2(145f, (rowHeight - 20f) * 0.5f), new Vector2(200f, 20f));

        int inflicted = unit.Veteran != null ? unit.Veteran.CasualtiesInflicted : 0;
        AddText(row.transform, "KD", BattleResultFormulas.FormatKillDeath(inflicted, unit.Casualty),
            rowFontSize, dimTextColor, FontStyles.Normal, TextAlignmentOptions.Center,
            new Vector2(352f, 0f), new Vector2(130f, rowHeight));

        UnitFinalStatus status = BattleResultFormulas.GetFinalStatus(unit.IsDead, unit.MoraleState == MoraleState.Routed);
        AddText(row.transform, "Status", GetStatusLabel(status), rowFontSize, GetStatusColor(status),
            FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(485f, 0f), new Vector2(110f, rowHeight));
    }

    private void AddHpBar(Transform row, ArmyController unit, Vector2 position, Vector2 size)
    {
        Image background = RuntimeUi.CreateImage("HpBar", row, hpBarBackground);
        PlaceTopLeft(background.rectTransform, position, size);

        Image healthy = RuntimeUi.CreateImage("Healthy", background.transform, Color.white);
        healthy.sprite = ProceduralSprites.White;
        healthy.type = Image.Type.Filled;
        healthy.fillMethod = Image.FillMethod.Horizontal;
        healthy.fillOrigin = (int)Image.OriginHorizontal.Left;
        RuntimeUi.Stretch(healthy.rectTransform);

        // Same bar component as the Unit Card, values set at once (final data).
        ManpowerBarView view = new ManpowerBarView(healthy, hpBarColors);
        view.Refresh(unit.Healthy, unit.Wounded, unit.Casualty, unit.MaxHP);
    }

    // RESULT.PROGRESSION (7.3.3): surviving player units only.
    private void AddProgression(Transform panel, IReadOnlyList<VeteranProgression.Result> results)
    {
        Image section = RuntimeUi.CreateImage("Progression", panel, sectionColor);
        PlaceTopLeft(section.rectTransform, new Vector2(40f, 670f), new Vector2(1320f, 190f));

        AddText(section.transform, "Header", progressionLabel, headerFontSize, textColor, FontStyles.Bold,
            TextAlignmentOptions.Left, new Vector2(20f, 10f), new Vector2(600f, 32f));

        if (results == null)
            return;

        VeteranConfig config = veteranProgression != null ? veteranProgression.Config : null;
        int line = 0;

        foreach (VeteranProgression.Result result in results)
        {
            if (result.Unit == null || result.Unit.Faction != ArmyFaction.Player)
                continue;

            string unitName = result.Unit.Definition != null ? result.Unit.Definition.UnitName : result.Unit.name;
            string text;
            Color color;

            if (result.LeveledUp)
            {
                text = BattleResultFormulas.FormatLevelUp(unitName, result.OldLevel, result.NewLevel, result.NewBonuses);
                color = levelUpColor;
            }
            else
            {
                int level = result.Unit.Veteran.Level;
                int next = config != null && level < config.LevelCount ? config.GetLevel(level + 1).totalExp : 0;
                text = BattleResultFormulas.FormatProgress(unitName, level, result.Unit.Veteran.Exp, next, result.ExpGained);
                color = textColor;
            }

            AddText(section.transform, "Unit", text, progressionFontSize, color,
                result.LeveledUp ? FontStyles.Bold : FontStyles.Normal, TextAlignmentOptions.Left,
                new Vector2(20f, 50f + line * 34f), new Vector2(1280f, 32f));
            line++;
        }
    }

    private void OnRestartClicked()
    {
        if (battleEnd != null)
            battleEnd.RestartBattle();
    }

    // ---- Helpers ---------------------------------------------------------

    private static int SumHealthy(IReadOnlyList<ArmyController> units)
    {
        int total = 0;
        foreach (ArmyController unit in units)
            if (unit != null)
                total += unit.Healthy;
        return total;
    }

    private string GetStatusLabel(UnitFinalStatus status) => status switch
    {
        UnitFinalStatus.Eliminated => eliminatedLabel,
        UnitFinalStatus.Routed => routedLabel,
        _ => survivedLabel
    };

    private Color GetStatusColor(UnitFinalStatus status) => status switch
    {
        UnitFinalStatus.Eliminated => eliminatedColor,
        UnitFinalStatus.Routed => routedColor,
        _ => survivedColor
    };

    // Positions like the wireframe: from the parent's top-left corner, y down.
    private static void PlaceTopLeft(RectTransform rect, Vector2 topLeft, Vector2 size)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(topLeft.x, -topLeft.y);
        rect.sizeDelta = size;
    }

    private static TextMeshProUGUI AddText(Transform parent, string name, string text, float fontSize, Color color,
        FontStyles style, TextAlignmentOptions alignment, Vector2 position, Vector2 size, bool topCenter = false)
    {
        TextMeshProUGUI label = RuntimeUi.CreateText(name, parent, text, fontSize, color, style, alignment);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;

        if (topCenter)
            RuntimeUi.Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -position.y), size);
        else
            PlaceTopLeft(label.rectTransform, position, size);

        return label;
    }
}
