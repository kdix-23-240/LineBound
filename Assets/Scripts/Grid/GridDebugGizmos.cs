using UnityEngine;

/// <summary>
/// GridManager のセル内容をギズモで可視化する。
/// Area は青、Line は赤の正方形として描画する。
/// </summary>
[ExecuteAlways]
public class GridDebugGizmos : MonoBehaviour
{
    [Header("参照")]
    [Tooltip("可視化対象の GridManager")]
    [SerializeField] private GridManager _gridManager;

    [Header("表示設定")]
    [Tooltip("再生中のみ描画する場合は有効にする")]
    [SerializeField] private bool _drawInPlayModeOnly = false;

    [Tooltip("描画する Z 深度（2D シーンでの重なり制御用）")]
    [SerializeField] private float _zDepth = 0.0f;

    [Tooltip("正方形の外周に余白を入れて格子目を見やすくする")]
    [SerializeField] private float _padding = 0.0f;

    [Tooltip("Area の塗りつぶし色")]
    [SerializeField] private Color _areaFill = new Color(0.0f, 0.5f, 1.0f, 0.35f);

    [Tooltip("Line の塗りつぶし色")]
    [SerializeField] private Color _lineFill = new Color(1.0f, 0.0f, 0.0f, 0.60f);

    [Tooltip("ワイヤ枠を描くか")]
    [SerializeField] private bool _drawWire = true;

    [Tooltip("ワイヤ枠の色")]
    [SerializeField] private Color _wireColor = new Color(0f, 0f, 0f, 0.25f);

    // インスペクタで有効無効をトグルするためのダミー
    private void Start() { }

    private void OnDrawGizmos()
    {
        return;
        if (_gridManager == null)
        {
            return;
        }
        if (_drawInPlayModeOnly && !Application.isPlaying)
        {
            return;
        }

        // マスの一辺長
        float cell = _gridManager._scale;
        if (cell <= 0f)
        {
            return;
        }

        // パディング適用後の塗りつぶしサイズ
        float pad = Mathf.Clamp(_padding, 0f, cell * 0.49f);
        Vector3 fillSize = new Vector3(cell - (pad * 2f), cell - (pad * 2f), 0.001f);
        Vector3 wireSize = new Vector3(cell, cell, 0.001f);

        foreach (Vector2Int gp in _gridManager.GetAllGridPositions())
        {
            GridManager.CellType? t = _gridManager.GetCellType(gp);
            if (!t.HasValue)
            {
                continue;
            }

            // Area と Line のみ描画
            bool isArea = (t.Value == GridManager.CellType.Area);
            bool isLine = (t.Value == GridManager.CellType.Line);
            if (!isArea && !isLine)
            {
                continue;
            }

            Vector3 center = _gridManager.GridToWorldPosition(gp, t.Value);
            center.z = _zDepth;

            Gizmos.color = isArea ? _areaFill : _lineFill;
            Gizmos.DrawCube(center, fillSize);

            if (_drawWire)
            {
                Gizmos.color = _wireColor;
                Gizmos.DrawWireCube(center, wireSize);
                Gizmos.DrawWireCube(center, fillSize);
            }
        }
    }
}
