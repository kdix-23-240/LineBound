using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Area と Line を壁とみなし、外側から到達不能な空きセルを Area に塗る。
/// 外枠は GridManager.AreaGridBounds を使用する。
/// </summary>
public class FloodFill : MonoBehaviour
{
    /// <summary>
    /// 現在引いている Line（境界に含める）を考慮して塗りつぶす。
    /// </summary>
    public void FillEnclosedArea(GridManager grid, IReadOnlyCollection<Vector2Int> currentLine)
    {
        if (grid == null)
        {
            return;
        }

        var bounds = grid.AreaGridBounds;
        if (bounds.MinX == int.MaxValue || bounds.MaxX == int.MinValue ||
            bounds.MinY == int.MaxValue || bounds.MaxY == int.MinValue)
        {
            return;
        }

        int minX = bounds.MinX - 1;
        int maxX = bounds.MaxX + 1;
        int minY = bounds.MinY - 1;
        int maxY = bounds.MaxY + 1;

        int width = (maxX - minX + 1);
        int height = (maxY - minY + 1);
        if (width <= 0 || height <= 0)
        {
            return;
        }

        bool[,] outside = new bool[width, height];

        HashSet<Vector2Int> lineSet = null;
        if (currentLine != null)
        {
            lineSet = (currentLine as HashSet<Vector2Int>) ?? new HashSet<Vector2Int>(currentLine);
        }

        bool IsBlocked(int gx, int gy)
        {
            Vector2Int gp = new Vector2Int(gx, gy);

            if (grid.IsArea(gp))
            {
                return true;
            }

            if (lineSet != null && lineSet.Contains(gp))
            {
                return true;
            }

            var t = grid.GetCellType(gp);
            if (t.HasValue && t.Value == GridManager.CellType.Line)
            {
                return true;
            }

            return false;
        }

        Queue<Vector2Int> q = new Queue<Vector2Int>();

        void TryEnqueue(int gx, int gy)
        {
            int ix = gx - minX;
            int iy = gy - minY;
            if (ix < 0 || ix >= width || iy < 0 || iy >= height)
            {
                return;
            }
            if (outside[ix, iy])
            {
                return;
            }
            if (IsBlocked(gx, gy))
            {
                return;
            }
            outside[ix, iy] = true;
            q.Enqueue(new Vector2Int(gx, gy));
        }

        for (int x = minX; x <= maxX; x++)
        {
            TryEnqueue(x, minY);
            TryEnqueue(x, maxY);
        }
        for (int y = minY; y <= maxY; y++)
        {
            TryEnqueue(minX, y);
            TryEnqueue(maxX, y);
        }

        int[] dx = new int[] { 1, -1, 0, 0 };
        int[] dy = new int[] { 0, 0, 1, -1 };

        while (q.Count > 0)
        {
            Vector2Int p = q.Dequeue();
            for (int k = 0; k < 4; k++)
            {
                int nx = p.x + dx[k];
                int ny = p.y + dy[k];
                TryEnqueue(nx, ny);
            }
        }

        HashSet<Vector2Int> fillTargets = new HashSet<Vector2Int>();
        for (int gx = minX; gx <= maxX; gx++)
        {
            for (int gy = minY; gy <= maxY; gy++)
            {
                int ix = gx - minX;
                int iy = gy - minY;

                if (IsBlocked(gx, gy))
                {
                    continue;
                }
                if (outside[ix, iy])
                {
                    continue;
                }

                fillTargets.Add(new Vector2Int(gx, gy));
            }
        }

        if (fillTargets.Count > 0)
        {
            // 塗りつぶし
            grid.SetCells(fillTargets, GridManager.CellType.Area, isDraw: true);
            
            // 敵の削除
            foreach (var fillPos in fillTargets)
            {
                var enemies = EnemyTracker.GetAllActiveEnemies()
                    .Where(kv => kv.Value == fillPos)
                    .ToList();
                
                foreach (var enemy in enemies)
                {
                    enemy.Key.Death(selfDestruct: false);
                }
            }
        }
    }

    /// <summary>
    /// 既存 Line のみを境界に使って塗りつぶす簡易版。
    /// 必要に応じて LineDrawer 側の呼び出しを書き換えずに使える。
    /// </summary>
    public void FillEnclosedArea(GridManager grid)
    {
        FillEnclosedArea(grid, currentLine: null);
    }
}
