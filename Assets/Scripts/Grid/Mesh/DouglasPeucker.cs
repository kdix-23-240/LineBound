using UnityEngine;
using System.Collections.Generic;

public static class DouglasPeucker
{
    /// <summary>
    /// Ramer-Douglas-Peuckerアルゴリズムで点のリストを単純化します。
    /// </summary>
    public static List<Vector2> Simplify(List<Vector2> points, float epsilon)
    {
        if (points == null || points.Count < 3) return points;

        int firstIndex = 0;
        int lastIndex = points.Count - 1;
        var resultList = new List<Vector2> { points[firstIndex] };

        SimplifyRecursive(points, firstIndex, lastIndex, epsilon, resultList);

        resultList.Add(points[lastIndex]);
        return resultList;
    }

    private static void SimplifyRecursive(List<Vector2> points, int firstIndex, int lastIndex, float epsilon, List<Vector2> resultList)
    {
        float maxDistance = 0f;
        int index = 0;

        // 始点と終点を結ぶ線分から最も遠い点を探す
        for (int i = firstIndex + 1; i < lastIndex; i++)
        {
            float distance = PerpendicularDistance(points[i], points[firstIndex], points[lastIndex]);
            if (distance > maxDistance)
            {
                maxDistance = distance;
                index = i;
            }
        }

        // 最大距離が閾値(epsilon)より大きい場合、その点を頂点として採用し、再帰的に処理を分割する
        if (maxDistance > epsilon)
        {
            if (index > firstIndex)
            {
                SimplifyRecursive(points, firstIndex, index, epsilon, resultList);
            }
            resultList.Add(points[index]);
            if (index < lastIndex)
            {
                SimplifyRecursive(points, index, lastIndex, epsilon, resultList);
            }
        }
    }

    // 点と線分の垂直距離を計算する
    private static float PerpendicularDistance(Vector2 point, Vector2 lineStart, Vector2 lineEnd)
    {
        float dx = lineEnd.x - lineStart.x;
        float dy = lineEnd.y - lineStart.y;

        if (dx == 0 && dy == 0)
        {
            return Vector2.Distance(point, lineStart);
        }

        float t = ((point.x - lineStart.x) * dx + (point.y - lineStart.y) * dy) / (dx * dx + dy * dy);
        t = Mathf.Clamp01(t);

        Vector2 closestPoint = new Vector2(lineStart.x + t * dx, lineStart.y + t * dy);
        return Vector2.Distance(point, closestPoint);
    }
}