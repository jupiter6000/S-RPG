
using System.Collections.Generic;
using UnityEngine;

public static class GridPathfinder
{
    private static readonly Vector3Int[] Directions =
    {
        new Vector3Int( 1,  0, 0),
        new Vector3Int(-1,  0, 0),
        new Vector3Int( 0,  1, 0),
        new Vector3Int( 0, -1, 0),

        new Vector3Int( 1,  1, 0),
        new Vector3Int( 1, -1, 0),
        new Vector3Int(-1,  1, 0),
        new Vector3Int(-1, -1, 0)
    };

    public static List<Vector3Int> FindPath(
        GridManager gridManager,
        Vector3Int start,
        Vector3Int target,
        HashSet<Vector3Int> blockedCells)
    {
        if (gridManager == null)
            return null;

        if (!gridManager.IsWalkable(start) ||
            !gridManager.IsWalkable(target))
        {
            return null;
        }

        if (blockedCells != null && blockedCells.Contains(target))
            return null;

        if (start == target)
            return new List<Vector3Int> { start };

        var openSet = new List<Vector3Int> { start };

        var cameFrom = new Dictionary<Vector3Int, Vector3Int>();

        var gScore = new Dictionary<Vector3Int, float>
        {
            [start] = 0f
        };

        var fScore = new Dictionary<Vector3Int, float>
        {
            [start] = Heuristic(start, target)
        };

        var closedSet = new HashSet<Vector3Int>();

        while (openSet.Count > 0)
        {
            Vector3Int current = GetLowestScoreCell(
                openSet,
                fScore
            );

            if (current == target)
                return ReconstructPath(cameFrom, current);

            openSet.Remove(current);
            closedSet.Add(current);

            foreach (Vector3Int direction in Directions)
            {
                Vector3Int neighbor = current + direction;

                if (closedSet.Contains(neighbor))
                    continue;

                if (!gridManager.IsWalkable(neighbor))
                    continue;

                if (blockedCells != null &&
                    blockedCells.Contains(neighbor))
                {
                    continue;
                }

                bool isDiagonal =
                    direction.x != 0 && direction.y != 0;

                // Prevent diagonal movement through the corner
                // of two blocked orthogonal cells.
                if (isDiagonal)
                {
                    Vector3Int sideA = current +
                        new Vector3Int(direction.x, 0, 0);

                    Vector3Int sideB = current +
                        new Vector3Int(0, direction.y, 0);

                    if (!gridManager.IsWalkable(sideA) ||
                        !gridManager.IsWalkable(sideB))
                    {
                        continue;
                    }

                    if (blockedCells != null &&
                        (blockedCells.Contains(sideA) ||
                         blockedCells.Contains(sideB)))
                    {
                        continue;
                    }
                }

                float movementCost = isDiagonal
                    ? 1.41421356f
                    : 1f;

                float tentativeGScore =
                    gScore[current] + movementCost;

                if (!gScore.ContainsKey(neighbor) ||
                    tentativeGScore < gScore[neighbor])
                {
                    cameFrom[neighbor] = current;
                    gScore[neighbor] = tentativeGScore;

                    fScore[neighbor] =
                        tentativeGScore +
                        Heuristic(neighbor, target);

                    if (!openSet.Contains(neighbor))
                        openSet.Add(neighbor);
                }
            }
        }

        // No valid route was found.
        return null;
    }

    private static float Heuristic(
        Vector3Int a,
        Vector3Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dy = Mathf.Abs(a.y - b.y);

        // Octile distance for 8-direction movement.
        int min = Mathf.Min(dx, dy);
        int max = Mathf.Max(dx, dy);

        return (max - min) + min * 1.41421356f;
    }

    private static Vector3Int GetLowestScoreCell(
        List<Vector3Int> openSet,
        Dictionary<Vector3Int, float> fScore)
    {
        Vector3Int best = openSet[0];
        float bestScore = fScore.ContainsKey(best)
            ? fScore[best]
            : float.PositiveInfinity;

        foreach (Vector3Int cell in openSet)
        {
            float score = fScore.ContainsKey(cell)
                ? fScore[cell]
                : float.PositiveInfinity;

            if (score < bestScore)
            {
                best = cell;
                bestScore = score;
            }
        }

        return best;
    }

    private static List<Vector3Int> ReconstructPath(
        Dictionary<Vector3Int, Vector3Int> cameFrom,
        Vector3Int current)
    {
        var path = new List<Vector3Int> { current };

        while (cameFrom.ContainsKey(current))
        {
            current = cameFrom[current];
            path.Add(current);
        }

        path.Reverse();
        return path;
    }
}
