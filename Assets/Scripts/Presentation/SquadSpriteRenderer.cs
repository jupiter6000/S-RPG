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

    private SpriteRenderer body;
    private SpriteRenderer[] soldiers;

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

                soldier.transform.localPosition = GetOffset(row, column, size, step);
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
