using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class GridManager : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private ShapeGenerator _shapeGenerator;
    [SerializeField] private TilemapVisualizer _tilemapVisualizer;
    [SerializeField] private ChunkManager _chunkManager;
    [SerializeField] private ScorePresenter _scorePresenter;

    [Header("１マスのワールド座標の大きさ")]
    public float _scale = 1f;

    private Dictionary<Vector2Int, CellType> _gridData = new();

    [HideInInspector] public GridBounds AreaGridBounds { get; private set; } = new GridBounds();

    public class GridBounds
    {
        public int MinX = int.MaxValue;
        public int MaxX = int.MinValue;
        public int MinY = int.MaxValue;
        public int MaxY = int.MinValue;
    }

    public enum CellType : byte
    {
        Area = 0,
        StartPoint = 1,
        GoalPoint = 2,
        Line = 3,
    }

    #region Static Mthods

    // ワールド座標変換
    private static float StaticScale = 1f;
    private static Dictionary<Vector2Int, CellType> StaticGridRef;
    
    // ワールド座標をグリッド座標に変換
    public static Vector2Int StaticWorldToGridPosition(Vector3 worldPosition)
    {
        int x = Mathf.FloorToInt(worldPosition.x / StaticScale);
        int y = Mathf.FloorToInt(worldPosition.y / StaticScale);
        return new Vector2Int(x, y);
    }
    
    // グリッド座標をワールド座標に変換
    public static Vector3 StaticGridToWorldPosition(Vector2Int gridPosition)
    {
        float x = gridPosition.x * StaticScale + StaticScale * 0.5f;
        float y = gridPosition.y * StaticScale + StaticScale * 0.5f;
        return new Vector3(x, y, 0f);
    }
    
    public static CellType? StaticGetCellType(Vector2Int gridPosition)
    {
        if (StaticGridRef != null && StaticGridRef.TryGetValue(gridPosition, out CellType cellType))
        {
            return cellType;
        }
        return null;
    }
    
    public static bool StaticIsEmpty(Vector2Int gridPosition)
    {
        return StaticGridRef == null || !StaticGridRef.ContainsKey(gridPosition);
    }

    #endregion

    private void OnEnable()
    {
        if (_shapeGenerator != null)
        {
            _shapeGenerator.Generate(this);
        }

        if (_tilemapVisualizer != null)
        {
            _tilemapVisualizer.Initialize(this);
        }
        
        if (_chunkManager != null)
        {
            _chunkManager.AddPoints(new List<Vector2Int>(GetAllGridPositions()));
        }
        
        // スケールをStaticに設定
        StaticScale = _scale;
        // グリッドデータ参照をStaticに設定
        StaticGridRef = _gridData;
    }

    public Vector2Int WorldToGridPosition(Vector3 worldPosition)
    {
        int x = Mathf.FloorToInt(worldPosition.x / _scale);
        int y = Mathf.FloorToInt(worldPosition.y / _scale);
        return new Vector2Int(x, y);
    }

    public Vector3 GridToWorldPosition(Vector2Int gridPosition, CellType cellType)
    {
        float x = gridPosition.x * _scale + _scale * 0.5f;
        float y = gridPosition.y * _scale + _scale * 0.5f;
        return new Vector3(x, y, 0f);
    }

    public IEnumerable<Vector2Int> GetAllGridPositions()
    {
        return _gridData.Keys;
    }
    
    /// <summary>
    /// 登録されているセルの領域全体の中心をワールド座標で取得します。
    /// </summary>
    /// <returns>領域の中心ワールド座標。セルが存在しない場合は Vector3.zero を返します。</returns>
    public Vector3 GetAreaCenterInWorld()
    {
        // セルが一つも登録されていない場合は、計算不可としてゼロを返す
        if (_gridData.Count == 0)
        {
            Debug.LogWarning("グリッドにセルが存在しないため、中心座標を計算できません。");
            return Vector3.zero;
        }

        // 境界ボックスの中心をグリッド座標で計算（floatで精密に）
        float centerXGrid = (AreaGridBounds.MinX + AreaGridBounds.MaxX) / 2.0f;
        float centerYGrid = (AreaGridBounds.MinY + AreaGridBounds.MaxY) / 2.0f;

        // GridToWorldPositionの計算ロジックを使い、ワールド座標に変換
        float worldX = centerXGrid * _scale + _scale * 0.5f;
        float worldY = centerYGrid * _scale + _scale * 0.5f;

        return new Vector3(worldX, worldY, 0f);
    }

    public void SetCell(Vector2Int gridPosition, CellType cellType, bool isDraw = true)
    {
        _gridData[gridPosition] = cellType;
        if (isDraw && _tilemapVisualizer != null)
        {
            //_tilemapVisualizer.DrawTile(gridPosition);
        }

        if (gridPosition.x < AreaGridBounds.MinX) { AreaGridBounds.MinX = gridPosition.x; }
        if (gridPosition.x > AreaGridBounds.MaxX) { AreaGridBounds.MaxX = gridPosition.x; }
        if (gridPosition.y < AreaGridBounds.MinY) { AreaGridBounds.MinY = gridPosition.y; }
        if (gridPosition.y > AreaGridBounds.MaxY) { AreaGridBounds.MaxY = gridPosition.y; }
        
        // 描画更新処理
        // _chunkManager.AddPoints(new List<Vector2Int>(new[] { gridPosition }));
    }

    public void SetCells(HashSet<Vector2Int> gridPositions, CellType cellType, bool isDraw = true)
    {
        foreach (var pos in gridPositions)
        {
            SetCell(pos, cellType, isDraw);
        }
        _scorePresenter.Model.Score.Value = gridPositions.Count;
        
        // 描画更新処理
        _chunkManager.AddPoints(new List<Vector2Int>(gridPositions));
    }

    public void RemoveCell(Vector2Int gridPosition, bool recalculateBounds = true)
    {
        if (_gridData.Remove(gridPosition))
        {
            
            _scorePresenter.Model.Score.Value = _gridData.Count;
            if (_tilemapVisualizer != null)
            {
                _tilemapVisualizer.ClearTile(gridPosition);
            }

            if (!recalculateBounds) return;
            
            if (gridPosition.x == AreaGridBounds.MinX || gridPosition.x == AreaGridBounds.MaxX ||
                gridPosition.y == AreaGridBounds.MinY || gridPosition.y == AreaGridBounds.MaxY)
            {
                
                RecalculateBounds();
            }
        }
    }

    // 追加：複数セル削除（IEnumerable）
    public void RemoveCells(IEnumerable<Vector2Int> positions)
    {
        if (positions == null)
        {
            return;
        }

        var vector2Ints = positions.ToList();
        foreach (var pos in vector2Ints)
        {
            RemoveCell(pos, recalculateBounds: false);
        }

        RecalculateBounds();
        _chunkManager.RemovePoints(vector2Ints);
    }

    private void RecalculateBounds()
    {
        AreaGridBounds.MinX = int.MaxValue;
        AreaGridBounds.MaxX = int.MinValue;
        AreaGridBounds.MinY = int.MaxValue;
        AreaGridBounds.MaxY = int.MinValue;

        foreach (var key in _gridData.Keys)
        {
            if (key.x < AreaGridBounds.MinX) { AreaGridBounds.MinX = key.x; }
            if (key.x > AreaGridBounds.MaxX) { AreaGridBounds.MaxX = key.x; }
            if (key.y < AreaGridBounds.MinY) { AreaGridBounds.MinY = key.y; }
            if (key.y > AreaGridBounds.MaxY) { AreaGridBounds.MaxY = key.y; }
        }

        if (_gridData.Count == 0)
        {
            AreaGridBounds.MinX = int.MaxValue;
            AreaGridBounds.MaxX = int.MinValue;
            AreaGridBounds.MinY = int.MaxValue;
            AreaGridBounds.MaxY = int.MinValue;
        }
    }

    public CellType? GetCellType(Vector2Int gridPosition)
    {
        if (_gridData.TryGetValue(gridPosition, out CellType cellType))
        {
            return cellType;
        }
        return null;
    }

    public bool IsEmpty(Vector2Int gridPosition)
    {
        return !_gridData.ContainsKey(gridPosition);
    }

    public bool IsArea(Vector2Int gridPosition)
    {
        return _gridData.TryGetValue(gridPosition, out CellType cellType) && cellType == CellType.Area;
    }

    public bool IsStartPoint(Vector2Int gridPosition)
    {
        return _gridData.TryGetValue(gridPosition, out CellType cellType)
               && (cellType == CellType.StartPoint
                   || cellType == CellType.Line
                   || cellType == CellType.GoalPoint);
    }
}
