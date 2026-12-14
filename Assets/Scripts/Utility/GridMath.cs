using UnityEngine;

/// <summary>Pure grid distance helpers.</summary>
public static class GridMath
{
    public static int ManhattanDistance(Vector2Int a, Vector2Int b) {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }
}
