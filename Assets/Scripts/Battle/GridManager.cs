
using UnityEngine;
using UnityEngine.Tilemaps;

public class GridManager : MonoBehaviour
{
    [Header("Grid References")]
    [SerializeField] private Grid grid;
    [SerializeField] private Tilemap groundTilemap;

    [Header("Map Settings")]
    [SerializeField] private int width = 30;
    [SerializeField] private int height = 20;

    [SerializeField] private Vector3Int origin = Vector3Int.zero;

    public int Width => width;
    public int Height => height;
    public Vector3Int Origin => origin;

    // Convert world position to grid coordinate
    public Vector3Int WorldToCell(Vector3 worldPosition)
    {
        return grid.WorldToCell(worldPosition);
    }

    // Get the center world position of a grid cell
    public Vector3 CellToWorld(Vector3Int cellPosition)
    {
        return grid.GetCellCenterWorld(cellPosition);
    }

    // Check whether a cell is inside the map boundaries
    public bool IsInsideBounds(Vector3Int cell)
    {
        return cell.x >= origin.x &&
               cell.x < origin.x + width &&
               cell.y >= origin.y &&
               cell.y < origin.y + height;
    }

    // Check whether a cell contains ground
    public bool HasGround(Vector3Int cell)
    {
        return groundTilemap != null &&
               groundTilemap.HasTile(cell);
    }

    // Check whether an army can move to this cell
    public bool IsWalkable(Vector3Int cell)
    {
        return IsInsideBounds(cell) && HasGround(cell);
    }

    // Convert a world position and validate the target cell
    public bool TryGetWalkableCell(
        Vector3 worldPosition,
        out Vector3Int cell)
    {
        cell = WorldToCell(worldPosition);

        return IsWalkable(cell);
    }

    // Debug test from the Inspector component menu
    [ContextMenu("Debug/Test Grid")]
    private void DebugTestGrid()
    {
        if (grid == null || groundTilemap == null)
        {
            Debug.LogError("GridManager references are missing!");
            return;
        }

        Debug.Log($"Map size: {width} x {height}");

        Vector3Int testCell = origin;

        Debug.Log($"Test cell: {testCell}");
        Debug.Log($"Has ground: {HasGround(testCell)}");
        Debug.Log($"World position: {CellToWorld(testCell)}");
    }

    private void OnValidate()
    {
        width = Mathf.Max(1, width);
        height = Mathf.Max(1, height);
    }

    // Map boundary = the map's edge tiles (10.7).
    public bool IsOnMapEdge(Vector3Int cell)
    {
        if (!IsInsideBounds(cell))
            return false;

        return cell.x == origin.x ||
               cell.y == origin.y ||
               cell.x == origin.x + width - 1 ||
               cell.y == origin.y + height - 1;
    }

    // All walkable edge tiles of the map.
    public System.Collections.Generic.List<Vector3Int> GetMapEdgeCells()
    {
        var cells = new System.Collections.Generic.List<Vector3Int>();

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector3Int cell = origin + new Vector3Int(x, y, 0);

                if (IsOnMapEdge(cell) && IsWalkable(cell))
                    cells.Add(cell);
            }
        }

        return cells;
    }
}
