using UnityEngine;
using System.Collections.Generic;

public static class Triangulator
{
    /// <summary>
    /// Ear Clippingアルゴリズムで単純なポリゴンを三角形分割します。
    /// </summary>
    public static List<int> Triangulate(List<Vector2> points)
    {
        var triangles = new List<int>();
        if (points == null || points.Count < 3) return triangles;

        var indices = new List<int>();
        for (int i = 0; i < points.Count; i++)
        {
            indices.Add(i);
        }

        // ポリゴンの向き（巻順）を反時計回りに揃える
        if (IsClockwise(points))
        {
            indices.Reverse();
        }

        int maxIterations = indices.Count;
        while (indices.Count > 2 && maxIterations-- > 0)
        {
            bool earFound = false;
            for (int i = 0; i < indices.Count; i++)
            {
                int prev = indices[(i + indices.Count - 1) % indices.Count];
                int curr = indices[i];
                int next = indices[(i + 1) % indices.Count];

                if (IsEar(prev, curr, next, points, indices))
                {
                    triangles.Add(prev);
                    triangles.Add(curr);
                    triangles.Add(next);
                    indices.RemoveAt(i);
                    earFound = true;
                    break;
                }
            }
            if (!earFound)
            {
                // 耳が見つからない場合、処理を中断して無限ループを防ぐ
                break;
            }
        }
        return triangles;
    }

    // ポリゴンが時計回りかどうかを判定
    private static bool IsClockwise(List<Vector2> points)
    {
        float sum = 0;
        for (int i = 0; i < points.Count; i++)
        {
            Vector2 p1 = points[i];
            Vector2 p2 = points[(i + 1) % points.Count];
            sum += (p2.x - p1.x) * (p2.y + p1.y);
        }
        return sum > 0;
    }

    // 3頂点が「耳」であるか（凸頂点であり、内部に他の頂点を含まないか）を判定
    private static bool IsEar(int p, int c, int n, List<Vector2> points, List<int> indices)
    {
        Vector2 p_v = points[p], c_v = points[c], n_v = points[n];

        // 反時計回りのポリゴンにおいて、Z成分が負になる角は「凹み」なので、それは耳ではない
        if (Vector3.Cross(c_v - p_v, n_v - c_v).z < 0)
        {
            return false;
        }

        // 三角形の内部に他の頂点が含まれている場合は耳ではない
        for (int i = 0; i < indices.Count; i++)
        {
            int otherIndex = indices[i];
            if (otherIndex == p || otherIndex == c || otherIndex == n) continue;
            if (IsPointInTriangle(points[otherIndex], p_v, c_v, n_v))
            {
                return false;
            }
        }
        return true;
    }

    // 点が三角形の内部にあるかを判定
    private static bool IsPointInTriangle(Vector2 pt, Vector2 v1, Vector2 v2, Vector2 v3)
    {
        float d1 = Sign(pt, v1, v2);
        float d2 = Sign(pt, v2, v3);
        float d3 = Sign(pt, v3, v1);
        bool has_neg = (d1 < 0) || (d2 < 0) || (d3 < 0);
        bool has_pos = (d1 > 0) || (d2 > 0) || (d3 > 0);
        return !(has_neg && has_pos);
    }

    private static float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
    {
        return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
    }
}