using UnityEngine;

// Player / Enemy marker (Phase 1.5 9.2: "Player and Enemy units must be
// visually distinguishable"): a colored ring on the tile under the unit, so
// the unit art keeps its own colors. Its inside gets brighter while the unit
// is selected. Visual only; ArmyController sets the side on Initialize.
[RequireComponent(typeof(SpriteRenderer))]
public class UnitSideMarker : MonoBehaviour
{
    [SerializeField] private Color playerColor = new(0.25f, 0.6f, 1f, 1f);
    [SerializeField] private Color enemyColor = new(1f, 0.28f, 0.22f, 1f);

    [Tooltip("Ring size relative to the tile (1 = as wide and tall as the tile).")]
    [SerializeField, Range(0.3f, 1.2f)] private float sizeOfTile = 0.8f;
    [Tooltip("Tile size in world units (Grid cell size).")]
    [SerializeField] private Vector2 tileSize = new(1.5f, 0.75f);

    [SerializeField, Range(0f, 1f)] private float edgeOpacity = 0.9f;
    [SerializeField, Range(0f, 1f)] private float fillOpacity = 0.18f;
    [SerializeField, Range(0f, 1f)] private float selectedFillOpacity = 0.45f;

    [Tooltip("Drawn this many orders below the unit sprite (the squad goes down to body - 4).")]
    [SerializeField] private int sortingOffset = -6;

    private SpriteRenderer edge;
    private SpriteRenderer fill;
    private Color sideColor = Color.white;
    private bool selected;

    private void Awake()
    {
        SpriteRenderer body = GetComponent<SpriteRenderer>();
        fill = CreateRenderer("SideFill", ProceduralSprites.EllipseFill, body, sortingOffset - 1);
        edge = CreateRenderer("SideRing", ProceduralSprites.EllipseRing, body, sortingOffset);
    }

    private SpriteRenderer CreateRenderer(string objectName, Sprite sprite, SpriteRenderer body, int offset)
    {
        GameObject child = new GameObject(objectName);
        child.transform.SetParent(transform, false);
        SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerID = body.sortingLayerID;
        renderer.sortingOrder = body.sortingOrder + offset;
        renderer.enabled = false;
        return renderer;
    }

    public void SetSide(ArmyFaction faction)
    {
        sideColor = faction == ArmyFaction.Player ? playerColor : enemyColor;
        edge.enabled = true;
        fill.enabled = true;
        Refresh();
    }

    public void SetSelected(bool value)
    {
        selected = value;
        Refresh();
    }

    private void LateUpdate()
    {
        // The unit is scaled; the ring is sized in world units.
        Vector3 scale = transform.lossyScale;
        if (Mathf.Approximately(scale.x, 0f) || Mathf.Approximately(scale.y, 0f))
            return;

        Resize(edge, scale);
        Resize(fill, scale);
    }

    private void Resize(SpriteRenderer renderer, Vector3 parentScale)
    {
        if (renderer.sprite == null)
            return;

        Vector2 spriteSize = renderer.sprite.bounds.size;
        Vector2 target = tileSize * sizeOfTile;
        renderer.transform.localScale = new Vector3(
            target.x / spriteSize.x / Mathf.Abs(parentScale.x),
            target.y / spriteSize.y / Mathf.Abs(parentScale.y),
            1f);
    }

    private void Refresh()
    {
        if (edge == null || fill == null)
            return;

        edge.color = new Color(sideColor.r, sideColor.g, sideColor.b, edgeOpacity);
        fill.color = new Color(sideColor.r, sideColor.g, sideColor.b, selected ? selectedFillOpacity : fillOpacity);
    }
}
