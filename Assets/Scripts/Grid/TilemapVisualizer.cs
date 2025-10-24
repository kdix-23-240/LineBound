using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// 描画は最後に行いたいので、実行順序を遅くする
[DefaultExecutionOrder(1000)]
public class TilemapVisualizer : MonoBehaviour
{
    [SerializeField] private bool _isEnable = false;
    [Header("参照")]
    [SerializeField] private Tilemap _tilemap;

    [Header("タイル設定")]
    [SerializeField] private TileBase _defaultTile; // デフォルトのタイル

    public void Initialize(GridManager gridManager)
    {
        if (!_isEnable || _tilemap == null) return;
        
        // 初期化処理が必要な場合はここに記述
        var scale = gridManager != null ? gridManager.transform.localScale.x : 0.25f;
        _tilemap.transform.localScale = new Vector3(scale, scale, 1);
        // 初期描画
        DrawAllGrid(gridManager != null ? new HashSet<Vector2Int>(gridManager.GetAllGridPositions()) : null);
    }

    // ゲーム開始時に全てのグリッドデータを描画する
    public void DrawAllGrid(HashSet<Vector2Int> allGridData = null)
    {
        if (!_isEnable) return;
        if (_tilemap == null || allGridData == null) return;

        _tilemap.ClearAllTiles(); // 念のためタイルマップをクリア
        foreach (var cell in allGridData)
        {
            DrawTile(cell);
        }
        _tilemap.RefreshAllTiles();
    }

    // 指定した座標にタイルを描画する
    public void DrawTile(Vector2Int gridPosition)
    {
        if (!_isEnable) return;
        // GridManagerのVector2IntをTilemapのVector3Intに変換
        Vector3Int tilePosition = new Vector3Int(gridPosition.x, gridPosition.y, 0);
        _tilemap.SetTile(tilePosition, _defaultTile);
        _tilemap.RefreshAllTiles();
    }

    public void DrawTiles(HashSet<Vector2Int> gridPositions)
    {
        if (!_isEnable) return;
        foreach (var pos in gridPositions)
        {
            DrawTile(pos);
        }
    }

    // 指定した座標のタイルを削除する
    public void ClearTile(Vector2Int gridPosition)
    {
        if (!_isEnable) return;
        Vector3Int tilePosition = new Vector3Int(gridPosition.x, gridPosition.y, 0);
        _tilemap.SetTile(tilePosition, null);
    }
}