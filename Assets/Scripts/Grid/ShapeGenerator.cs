using UnityEngine;

// publicの外に書くか、別のファイルに分けてもOK
public enum ShapeType
{
    Circle,
    Square
}

public class ShapeGenerator : MonoBehaviour
{
    [Header("図形設定")]
    [Tooltip("生成する図形の種類を選択")]
    [SerializeField] private ShapeType _shapeToGenerate = ShapeType.Circle;
    
    [Tooltip("図形の中心座標")]
    [SerializeField] private Vector2Int _centerPosition = new(0, 0);

    [Header("各種パラメータ")]
    [Tooltip("円の場合の半径（グリッド単位）")]
    [SerializeField] private int _circleRadius = 5;

    [Tooltip("正方形の場合の一辺の長さ（グリッド単位）")]
    [SerializeField] private int _squareSize = 7;



    // 図形の生成
    public void Generate(GridManager gridManager)
    {
        switch (_shapeToGenerate)
        {
            case ShapeType.Circle:
                CreateCircle(gridManager, _centerPosition, _circleRadius);
                break;
            case ShapeType.Square:
                CreateSquare(gridManager, _centerPosition, _squareSize);
                break;
            default:
                Debug.LogError("未対応の図形タイプです: " + _shapeToGenerate);
                break;
        }
    }

    /// <summary>
    /// 指定した中心と半径で円を生成する
    /// </summary>
    /// <param name="gridManager">GridManager</param>
    /// <param name="center">円の中心座標</param>
    /// <param name="radius">円の半径</param>
    private void CreateCircle(GridManager gridManager, Vector2Int center, int radius)
    {
        // 突起の原因となる円の境界ギリギリのセルを除外するため、
        // 半径から0.5を引いた値を判定に使用します。
        // これにより、見た目がより滑らかになります。
        float adjustedRadius = radius - 0.5f;

        // 半径が0の場合にadjustedRadiusが負にならないようにします。
        if (adjustedRadius < 0)
        {
            adjustedRadius = 0;
        }

        // 判定に使う半径の2乗を計算 (sqrtを避けて高速化)
        float radiusSq = adjustedRadius * adjustedRadius;

        // 円を囲む四角形の範囲でループする
        for (int x = -radius; x <= radius; x++)
        {
            for (int y = -radius; y <= radius; y++)
            {
                // 中心からの距離の2乗が、調整後の半径の2乗以下か判定
                if (x * x + y * y <= radiusSq)
                {
                    Vector2Int position = new Vector2Int(center.x + x, center.y + y);
                    gridManager.SetCell(position, GridManager.CellType.Area, false);
                }
            }
        }
    }

    /// <summary>
    /// 指定した中心とサイズで正方形を生成する
    /// </summary>
    /// <param name="gridManager">GridManager</param>
    /// <param name="center">正方形の中心座標</param>
    /// <param name="size">正方形の一辺の長さ</param>
    private void CreateSquare(GridManager gridManager, Vector2Int center, int size)
    {
        // 中心からの距離を計算
        int halfSize = size / 2;
        
        // ループの開始点と終了点を計算
        int startX = center.x - halfSize;
        int endX = center.x + halfSize;
        int startY = center.y - halfSize;
        int endY = center.y + halfSize;

        // 辺の長さが偶数の場合、1マスずれるのを補正
        if (size % 2 == 0)
        {
             endX--;
             endY--;
        }

        for (int x = startX; x <= endX; x++)
        {
            for (int y = startY; y <= endY; y++)
            {
                gridManager.SetCell(new Vector2Int(x, y), GridManager.CellType.Area, false);
            }
        }
    }
}