using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Veteran Rank Indicator, hidden for Recruits (Level 1). The same badge is
// used on Unit Cards and on the Battle Result screen, so they always match (7.4).
//   With VeteranRankArt (Unit Card Overhaul Addendum): pentagon frame + rank icon.
//   Without it (fallback, Phase 1.5 7.2): Roman numeral on a bronze / silver / gold circle.
public sealed class VeteranRankBadge
{
    public static readonly Color Bronze = new(0.80f, 0.50f, 0.20f, 1f);
    public static readonly Color Silver = new(0.72f, 0.74f, 0.78f, 1f);
    public static readonly Color Gold = new(1f, 0.80f, 0.10f, 1f);

    private readonly VeteranRankArt art;
    private readonly Image background;
    private readonly Image icon;
    private readonly TextMeshProUGUI numeral;

    public RectTransform Rect => background.rectTransform;
    public int ShownLevel { get; private set; } = -1;

    public VeteranRankBadge(Transform parent, float size, VeteranRankArt rankArt = null)
    {
        art = rankArt != null && rankArt.Frame != null ? rankArt : null;

        background = RuntimeUi.CreateImage("VeteranRank", parent, art != null ? Color.white : Bronze);
        background.sprite = art != null ? art.Frame : ProceduralSprites.Circle;
        background.preserveAspect = true;
        background.rectTransform.sizeDelta = new Vector2(size, size);

        if (art != null)
        {
            icon = RuntimeUi.CreateImage("RankIcon", background.transform, Color.white);
            icon.preserveAspect = true;
            float iconSize = size * art.IconScale;
            RuntimeUi.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), art.IconOffset * size,
                new Vector2(iconSize, iconSize));
        }
        else
        {
            Outline outline = background.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.6f);
            outline.effectDistance = new Vector2(1f, -1f);

            numeral = RuntimeUi.CreateText("Numeral", background.transform, "", size * 0.5f, Color.white, FontStyles.Bold);
            RuntimeUi.Stretch(numeral.rectTransform);
        }

        background.gameObject.SetActive(false);
    }

    public void SetLevel(int veteranLevel)
    {
        if (veteranLevel == ShownLevel)
            return;

        ShownLevel = veteranLevel;
        BattleResultFormulas.RankTier tier = BattleResultFormulas.GetRankTier(veteranLevel);
        bool visible = tier != BattleResultFormulas.RankTier.None;

        // Frame and icon are both hidden for Recruits.
        background.gameObject.SetActive(visible);
        if (!visible)
            return;

        if (art != null)
        {
            icon.sprite = art.GetIcon(veteranLevel);
            icon.enabled = icon.sprite != null;
            return;
        }

        background.color = tier switch
        {
            BattleResultFormulas.RankTier.Gold => Gold,
            BattleResultFormulas.RankTier.Silver => Silver,
            _ => Bronze
        };
        numeral.text = BattleResultFormulas.RankNumeral(veteranLevel);
    }

    public void SetVisible(bool visible)
    {
        background.gameObject.SetActive(visible && BattleResultFormulas.GetRankTier(ShownLevel) != BattleResultFormulas.RankTier.None);
    }
}
