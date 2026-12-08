
using UnityEngine;

// Draws the battle grid in the Scene view (editor only).
// When a GridManager is assigned or found, the overlay matches the
// real map size and origin, so the two can never disagree.
[RequireComponent(typeof(Grid))]
public class GridOverlayRenderer : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;

    [Tooltip("Used only when no GridManager is available.")]
    [SerializeField] private int width = 30;

    [Tooltip("Used only when no GridManager is available.")]
    [SerializeField] private int height = 20;

    [SerializeField] private Color gridColor =
        new Color(0f, 0f, 0f, 0.25f);

    private Grid grid;

    private void OnDrawGizmos()
    {
        if (grid == null)
            grid = GetComponent<Grid>();

        if (grid == null)
            return;

        if (gridManager == null)
            gridManager = FindAnyObjectByType<GridManager>();

        Vector3Int origin = gridManager != null
            ? gridManager.Origin
            : Vector3Int.zero;

        int mapWidth = gridManager != null ? gridManager.Width : width;
        int mapHeight = gridManager != null ? gridManager.Height : height;

        Gizmos.color = gridColor;

        // Lines of constant x.
        for (int x = 0; x <= mapWidth; x++)
        {
            Gizmos.DrawLine(
                grid.CellToWorld(origin + new Vector3Int(x, 0, 0)),
                grid.CellToWorld(origin + new Vector3Int(x, mapHeight, 0))
            );
        }

        // Lines of constant y.
        for (int y = 0; y <= mapHeight; y++)
        {
            Gizmos.DrawLine(
                grid.CellToWorld(origin + new Vector3Int(0, y, 0)),
                grid.CellToWorld(origin + new Vector3Int(mapWidth, y, 0))
            );
        }
    }
}
