using UnityEngine;

// Art for the Veteran Rank Indicator (Phase 1.5 Unit Card Overhaul Addendum):
// a pentagon frame with a rank icon (stars, then fleur-de-lis and crown) inside.
// Used by the Unit Card and the Battle Result rows, so both always match (7.4).
[CreateAssetMenu(menuName = "S-RPG/Presentation/Veteran Rank Art", fileName = "VeteranRankArt")]
public class VeteranRankArt : ScriptableObject
{
    [Tooltip("Pentagon frame behind the rank icon (Level_Frame).")]
    [SerializeField] private Sprite frame;

    [Tooltip("Rank icons for Veteran Level 2, 3, 4, 5, 6 (Veteran_Rank_2 ... 6). Level 1 shows nothing.")]
    [SerializeField] private Sprite[] rankIcons = new Sprite[5];

    [Tooltip("Icon size relative to the frame.")]
    [SerializeField, Range(0.2f, 1f)] private float iconScale = 0.6f;

    [Tooltip("Icon offset inside the frame, relative to the frame size (the pentagon's center sits a little low).")]
    [SerializeField] private Vector2 iconOffset = new(0f, -0.04f);

    public Sprite Frame => frame;
    public float IconScale => iconScale;
    public Vector2 IconOffset => iconOffset;

    // Null for Level 1 (Recruit) or a missing icon.
    public Sprite GetIcon(int veteranLevel)
    {
        int index = veteranLevel - 2;
        if (rankIcons == null || index < 0)
            return null;

        return rankIcons[Mathf.Min(index, rankIcons.Length - 1)];
    }
}
