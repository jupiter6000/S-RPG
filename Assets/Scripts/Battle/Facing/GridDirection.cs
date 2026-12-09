
using UnityEngine;

// The 8 directions a unit can face on the grid, in grid (cell) space:
// East = +x, North = +y. On the isometric map, East points up-right.
public enum GridDirection
{
    East,
    NorthEast,
    North,
    NorthWest,
    West,
    SouthWest,
    South,
    SouthEast
}

public static class GridDirections
{
    private static readonly Vector2Int[] Offsets =
    {
        new(1, 0),
        new(1, 1),
        new(0, 1),
        new(-1, 1),
        new(-1, 0),
        new(-1, -1),
        new(0, -1),
        new(1, -1)
    };

    public static Vector2Int ToOffset(GridDirection direction)
    {
        return Offsets[(int)direction];
    }

    // Nearest of the 8 directions to any cell-space vector.
    // Returns false for a zero vector (no direction).
    public static bool TryFromVector(Vector2 vector, out GridDirection direction)
    {
        direction = GridDirection.East;

        if (vector.sqrMagnitude < 0.0001f)
            return false;

        float angle = Mathf.Atan2(vector.y, vector.x) * Mathf.Rad2Deg;
        int index = Mathf.RoundToInt(angle / 45f);
        direction = (GridDirection)(((index % 8) + 8) % 8);
        return true;
    }
}
