using UnityEngine;
using System.Collections.Generic;

public static class CurveSmoother
{
    /// <summary>
    /// Catmull-Romスプラインを使用して、ポリゴンの輪郭を滑らかにします。
    /// </summary>
    /// <param name="points">単純化された輪郭の頂点リスト</param>
    /// <param name="segmentsPerCurve">1つのカーブあたりの分割数</param>
    /// <param name="range">曲線の計算で参照する隣接点までの距離（1が標準）</param>
    /// <returns>滑らかになった輪郭の頂点リスト</returns>
    public static List<Vector2> SmoothWithCatmullRom(List<Vector2> points, int segmentsPerCurve, int range)
    {
        // 制御点の最小数は range * 2 + 2 となるが、単純化のため最低4点とする
        if (points == null || points.Count < 4)
        {
            return points;
        }

        var smoothedPoints = new List<Vector2>();
        int pointCount = points.Count;
        
        // rangeは現実的な範囲に収める
        range = Mathf.Clamp(range, 1, pointCount / 2 - 1);
        if (range < 1) range = 1;

        for (int i = 0; i < pointCount; i++)
        {
            // ★★★ 参照する点のインデックスをrangeに応じて変更 ★★★
            Vector2 p0 = points[(i + pointCount - range) % pointCount]; // 'range'個前の点
            Vector2 p1 = points[i];
            Vector2 p2 = points[(i + 1) % pointCount];
            Vector2 p3 = points[(i + 1 + range) % pointCount]; // p2から'range'個先の点

            for (int j = 0; j < segmentsPerCurve; j++)
            {
                float t = (float)j / segmentsPerCurve;
                Vector2 newPoint = CalculateCatmullRomPoint(t, p0, p1, p2, p3);
                smoothedPoints.Add(newPoint);
            }
        }

        return smoothedPoints;
    }

    private static Vector2 CalculateCatmullRomPoint(float t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3)
    {
        float t2 = t * t;
        float t3 = t2 * t;

        float b1 = 0.5f * (-t3 + 2f * t2 - t);
        float b2 = 0.5f * (3f * t3 - 5f * t2 + 2f);
        float b3 = 0.5f * (-3f * t3 + 4f * t2 + t);
        float b4 = 0.5f * (t3 - t2);

        return (p0 * b1 + p1 * b2 + p2 * b3 + p3 * b4);
    }
}