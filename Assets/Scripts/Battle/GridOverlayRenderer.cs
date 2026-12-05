
using UnityEngine;

[RequireComponent(typeof(Grid))]
public class GridOverlayRenderer : MonoBehaviour
{
    [SerializeField] private int width = 20;
    [SerializeField] private int height = 15;

    [SerializeField] private Color gridColor =
        new Color(0f, 0f, 0f, 0.25f);

    private Grid grid;

    private void Awake()
    {
        grid = GetComponent<Grid>();
    }

    private void OnDrawGizmos()
    {
        if (grid == null)
            grid = GetComponent<Grid>();

        if (grid == null)
            return;

        Gizmos.color = gridColor;

        for (int x = 0; x <= width; x++)
        {
            for (int y = 0; y <= height; y++)
            {
                Vector3 p = grid.CellToWorld(
                    new Vector3Int(x, y, 0)
                );

                Vector3 right = grid.CellToWorld(
                    new Vector3Int(x + 1, y, 0)
                );

                Vector3 up = grid.CellToWorld(
                    new Vector3Int(x, y + 1, 0)
                );

                Vector3 upRight = grid.CellToWorld(
                    new Vector3Int(x + 1, y + 1, 0)
                );

                Gizmos.DrawLine(p, right);
                Gizmos.DrawLine(p, up);
            }
        }
    }
}
