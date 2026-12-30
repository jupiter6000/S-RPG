using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Veteran Rank Indicator (Phase 1.5, 7.2): a Roman numeral on a bronze,
// silver or gold circle. Hidden for Recruits (Level 1). The same badge is
// used on Unit Cards and on the Battle Result screen, so they always match.
// Phase 1.5 placeholder look; it will be replaced in a later phase.
public sealed class VeteranRankBadge
{
    public static readonly Color Bronze = new(0.80f, 0.50f, 0.20f, 1f);
    public static readonly Color Silver = new(0.72f, 0.74f, 0.78f, 1f);
    public static readonly Color Gold = new(1f, 0.80f, 0.10f, 1f);

    private readonly Image circle;
    private readonly TextMeshProUGUI numeral;

    public RectTransform Rect => circle.rectTransform;
    public int ShownLevel { get; private set; } = -1;

    public VeteranRankBadge(Transform parent, float size)
    {
        circle = RuntimeUi.CreateImage("VeteranRank", parent, Bronze);
        circle.sprite = ProceduralSprites.Circle;
        circle.rectTransform.sizeDelta = new Vector2(size, size);

        Outline outline = circle.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.6f);
        outline.effectDistance = new Vector2(1f, -1f);

        numeral = RuntimeUi.CreateText("Numeral", circle.transform, "", size * 0.5f, Color.white, FontStyles.Bold);
        RuntimeUi.Stretch(numeral.rectTransform);

        circle.gameObject.SetActive(false);
    }

    public void SetLevel(int veteranLevel)
    {
        if (veteranLevel == ShownLevel)
            return;

        ShownLevel = veteranLevel;
        BattleResultFormulas.RankTier tier = BattleResultFormulas.GetRankTier(veteranLevel);

        circle.gameObject.SetActive(tier != BattleResultFormulas.RankTier.None);
        if (tier == BattleResultFormulas.RankTier.None)
            return;

        circle.color = tier switch
        {
            BattleResultFormulas.RankTier.Gold => Gold,
            BattleResultFormulas.RankTier.Silver => Silver,
            _ => Bronze
        };
        numeral.text = BattleResultFormulas.RankNumeral(veteranLevel);
    }

    public void SetVisible(bool visible)
    {
        circle.gameObject.SetActive(visible && BattleResultFormulas.GetRankTier(ShownLevel) != BattleResultFormulas.RankTier.None);
    }
}
