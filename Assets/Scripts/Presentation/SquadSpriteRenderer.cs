using UnityEngine;

// TEST ONLY (not Phase 1 scope): draws one unit as a small squad of
// identical soldiers, 3 rows x 3 columns, each overlapping the next by 50%.
//
// VISUAL ONLY. The unit is still one unit: one ArmyController, one cell,
// one collider, one HP bar. The soldiers are plain child SpriteRenderers
// with no colliders or logic; each frame they copy the unit's own sprite
// (set by UnitSpriteAnimator or UnitDefinition), flip and color (selection
// tint), and the unit's own renderer is hidden.
//
// The front row is drawn on top, so the frontmost soldier is fully visible
// and the ones behind it show only their uncovered half.
[DefaultExecutionOrder(100)] // after UnitSpriteAnimator has set this frame's sprite
[RequireComponent(typeof(SpriteRenderer))]
public class SquadSpriteRenderer : MonoBehaviour
{
    public enum SquadLayout
    {
        // Straight screen rows: the front row at the bottom, each row behind
        // it higher up. Soldiers in a row overlap sideways.
        ScreenRows,

        // Diamond following the isometric grid: one soldier in front,
        // the rest stepping back along the two grid axes.
        Isometric
    }

    [SerializeField] private SquadLayout layout = SquadLayout.ScreenRows;
    [SerializeField, Range(1, 5)] private int rows = 3;
    [SerializeField, Range(1, 5)] private int columns = 3;

    [Tooltip("Size of each soldier relative to the unit's original sprite. " +
             "0.5 keeps the whole 3x3 squad about the size of the old single sprite.")]
    [SerializeField, Range(0.1f, 1f)] private float soldierScale = 0.5f;

    [Tooltip("How much each soldier is covered by the one in front of / beside it (0.5 = 50%).")]
    [SerializeField, Range(0f, 0.9f)] private float overlap = 0.5f;

    [Header("Squad border (visual only)")]
    [Tooltip("Keep every soldier's feet inside the unit's tile diamond (plus the margin). " +
             "If the formation is too big, the spacing tightens; soldiers keep their size.")]
    [SerializeField] private bool keepInsideTile = true;
    [Tooltip("Tile size in world units (Grid cell size).")]
    [SerializeField] private Vector2 tileSize = new Vector2(1.5f, 0.75f);
    [Tooltip("How far feet may go past the tile edge (0.1 = 10%).")]
    [SerializeField, Range(0f, 1f)] private float overflowMargin = 0.1f;
    [Tooltip("Where the feet are, in sprite pixels below the sprite's pivot (Guard frames: 30).")]
    [SerializeField] private float feetPixelsBelowPivot = 30f;

    private SpriteRenderer body;
    private SpriteRenderer[] soldiers;
    private Vector3[] feetPoints;

    private void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        BuildSoldiers();
    }

    private void OnEnable()
    {
        if (body != null)
            body.enabled = false;
    }

    private void OnDisable()
    {
        // Turning the component off in the Inspector brings back the single sprite.
        if (body != null)
            body.enabled = true;

        if (soldiers == null)
            return;

        foreach (SpriteRenderer soldier in soldiers)
            if (soldier != null)
                soldier.enabled = false;
    }

    private void BuildSoldiers()
    {
        int count = rows * columns;
        soldiers = new SpriteRenderer[count];

        for (int i = 0; i < count; i++)
        {
            GameObject soldierObject = new GameObject($"Soldier_{i / columns}_{i % columns}");
            soldierObject.transform.SetParent(transform, false);
            soldiers[i] = soldierObject.AddComponent<SpriteRenderer>();
        }

        body.enabled = false;
    }

    private void LateUpdate()
    {
        if (soldiers == null || soldiers.Length != rows * columns)
        {
            DestroySoldiers();
            BuildSoldiers();
        }

        Sprite sprite = body.sprite;
        Vector2 size = sprite != null ? (Vector2)sprite.bounds.size * soldierScale : Vector2.one * soldierScale;
        float step = 1f - overlap;

        // Formation laid out by feet, centered on the unit (the tile center).
        int count = rows * columns;
        if (feetPoints == null || feetPoints.Length != count)
            feetPoints = new Vector3[count];

        for (int row = 0; row < rows; row++)
            for (int column = 0; column < columns; column++)
                feetPoints[row * columns + column] = GetOffset(row, column, size, step);

        if (keepInsideTile)
            FitInsideTile();

        // From a soldier's feet up to its sprite pivot.
        float pixelsPerUnit = sprite != null ? sprite.pixelsPerUnit : 100f;
        Vector3 feetToPivot = new Vector3(0f, feetPixelsBelowPivot / pixelsPerUnit * soldierScale, 0f);

        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                SpriteRenderer soldier = soldiers[row * columns + column];

                soldier.enabled = sprite != null;
                soldier.sprite = sprite;
                soldier.flipX = body.flipX;
                soldier.flipY = body.flipY;
                soldier.color = body.color;
                soldier.sortingLayerID = body.sortingLayerID;

                // Row 0 is the front. Nearer soldiers draw on top. Orders stay at
                // or below the body's, so the facing arrow (body + 1) and the HP
                // bar stay above the squad.
                int depth = layout == SquadLayout.Isometric ? row + column : row;
                soldier.sortingOrder = body.sortingOrder - depth;

                soldier.transform.localPosition = feetPoints[row * columns + column] + feetToPivot;
                soldier.transform.localScale = new Vector3(soldierScale, soldierScale, 1f);
            }
        }
    }

    // Local offset of one soldier, with the squad centered on the unit.
    private Vector3 GetOffset(int row, int column, Vector2 size, float step)
    {
        float centerRow = (rows - 1) * 0.5f;
        float centerColumn = (columns - 1) * 0.5f;

        if (layout == SquadLayout.Isometric)
        {
            // Rows and columns run along the two isometric grid axes (2:1).
            float x = (column - row) * size.x * step * 0.5f
                      - (centerColumn - centerRow) * size.x * step * 0.5f;
            float y = (row + column - centerRow - centerColumn) * size.y * step * 0.5f;
            return new Vector3(x, y, 0f);
        }

        return new Vector3(
            (column - centerColumn) * size.x * step,
            (row - centerRow) * size.y * step,
            0f);
    }

    // Shrinks the spacing (not the soldiers) until every foot is inside the
    // tile diamond grown by the overflow margin: |x| / a + |y| / b <= 1.
    private void FitInsideTile()
    {
        Vector2 half = GetBorderHalfExtentsLocal();
        if (half.x <= 0f || half.y <= 0f)
            return;

        float worst = 0f;
        foreach (Vector3 point in feetPoints)
            worst = Mathf.Max(worst, Mathf.Abs(point.x) / half.x + Mathf.Abs(point.y) / half.y);

        if (worst <= 1f)
            return;

        float fit = 1f / worst;
        for (int i = 0; i < feetPoints.Length; i++)
            feetPoints[i] *= fit;
    }

    // The border in this object's local space (the unit is scaled, the tile is not).
    private Vector2 GetBorderHalfExtentsLocal()
    {
        Vector3 scale = transform.lossyScale;
        if (Mathf.Approximately(scale.x, 0f) || Mathf.Approximately(scale.y, 0f))
            return Vector2.zero;

        Vector2 halfWorld = tileSize * (0.5f * (1f + overflowMargin));
        return new Vector2(halfWorld.x / Mathf.Abs(scale.x), halfWorld.y / Mathf.Abs(scale.y));
    }

    // Scene view: the squad border (yellow) and the tile (gray), when selected.
    private void OnDrawGizmosSelected()
    {
        Vector3 center = transform.position;
        DrawDiamond(center, tileSize * 0.5f, new Color(0.6f, 0.6f, 0.6f, 0.8f));
        DrawDiamond(center, tileSize * (0.5f * (1f + overflowMargin)), Color.yellow);
    }

    private static void DrawDiamond(Vector3 center, Vector2 half, Color color)
    {
        Gizmos.color = color;
        Vector3 top = center + new Vector3(0f, half.y, 0f);
        Vector3 right = center + new Vector3(half.x, 0f, 0f);
        Vector3 bottom = center + new Vector3(0f, -half.y, 0f);
        Vector3 left = center + new Vector3(-half.x, 0f, 0f);
        Gizmos.DrawLine(top, right);
        Gizmos.DrawLine(right, bottom);
        Gizmos.DrawLine(bottom, left);
        Gizmos.DrawLine(left, top);
    }

    private void DestroySoldiers()
    {
        if (soldiers == null)
            return;

        foreach (SpriteRenderer soldier in soldiers)
            if (soldier != null)
                Destroy(soldier.gameObject);

        soldiers = null;
    }
}
