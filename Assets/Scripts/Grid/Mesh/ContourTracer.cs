using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public static class ContourTracer
{
    private static readonly Vector2Int[] Dirs =
    {
        new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(1, 0), new Vector2Int(1, -1),
        new Vector2Int(0, -1), new Vector2Int(-1, -1), new Vector2Int(-1, 0), new Vector2Int(-1, 1)
    };

    /// <summary>
    /// 点群内に含まれるすべての独立した図形の輪郭を検出します。
    /// </summary>
    public static List<List<Vector2Int>> TraceAll(HashSet<Vector2Int> pointSet)
    {
        var allContours = new List<List<Vector2Int>>();
        var pointsToProcess = new HashSet<Vector2Int>(pointSet);

        while (pointsToProcess.Count > 0)
        {
            Vector2Int startPoint = pointsToProcess.OrderBy(p => p.y).ThenBy(p => p.x).First();
            
            List<Vector2Int> singleContour = TraceSingle(pointsToProcess, startPoint);
            if (singleContour != null && singleContour.Count > 0)
            {
                allContours.Add(singleContour);
                // 検出した輪郭を処理対象から削除
                foreach (var point in singleContour)
                {
                    pointsToProcess.Remove(point);
                }
            }
            else
            {
                // 輪郭が見つからなかった場合（孤立点など）、その点を削除して続行
                pointsToProcess.Remove(startPoint);
            }
        }
        return allContours;
    }

    // 内部的に使用する単一輪郭の追跡メソッド
    private static List<Vector2Int> TraceSingle(HashSet<Vector2Int> pointSet, Vector2Int startPoint)
    {
        var contour = new List<Vector2Int> { startPoint };
        var currentPoint = startPoint;
        int dirIndex = 6;

        for(int i = 0; i < pointSet.Count + 2; i++) // 無限ループ防止
        {
            bool foundNext = false;
            for (int j = 0; j < 8; j++)
            {
                int nextDirIndex = (dirIndex + j) % 8;
                Vector2Int nextPoint = currentPoint + Dirs[nextDirIndex];

                if (pointSet.Contains(nextPoint))
                {
                    currentPoint = nextPoint;
                    dirIndex = (nextDirIndex + 6) % 8;
                    
                    if (currentPoint == startPoint)
                    {
                        return contour;
                    }

                    contour.Add(currentPoint);
                    foundNext = true;
                    break;
                }
            }
            if (!foundNext) return contour; // 開いた輪郭
        }
        return contour; // ループアウトした場合
    }
}