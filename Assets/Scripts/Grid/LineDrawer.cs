using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using R3;

public class LineDrawer : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private GameObject _playerObject;
    [SerializeField] private GridManager _gridManager;
    [SerializeField] private FloodFill _floodFill;
    [SerializeField] private TrailController _trailController;

    [Header("サンプリング設定")]
    [SerializeField] private bool _markPathAsLine = false;
    [SerializeField] private bool _markStartGoal = false;

    [Header("描画制御")]
    [Tooltip("true のときだけ Line を置く。交差ブロック中は無効。")]
    [SerializeField] private bool canDraw = true;

    [Header("DP設定")]
    [SerializeField] private DrawPointPresenter _drawPointPresenter;

    public bool CanDraw
    {
        get { return canDraw; }
        set
        {
            if (canDraw == value)
            {
                return;
            }
            canDraw = value;
            // 実効値更新とトレイル反映
            SetCanDrawNow(canDraw && !_blockedUntilReenterArea);
        }
    }

    public IReadOnlyCollection<Vector2Int> SampledPositions => _sampledPositions;

    private readonly HashSet<Vector2Int> _sampledPositions = new HashSet<Vector2Int>();
    private readonly List<Vector2Int> _path = new List<Vector2Int>();
    private readonly HashSet<Vector2Int> _currentLineCells = new HashSet<Vector2Int>();

    private Vector2Int? _lastGridPos;
    private Vector2Int? _startPoint;
    private Vector2Int? _goalPoint;

    private bool _isOutsideArea = false;                 // Area 外にいる間 true
    private bool _blockedUntilReenterArea = false;       // 交差後に Area 再入まで停止
    private bool _drawPointDepleted = false;             // DrawPointが0になった時のフラグ

    public bool CanDrawNow { get; private set; } = true; // 実効描画可否（canDraw とブロックから導出）
    private bool _trailOn = false;

    private void Start()
    {
        // 初期状態の反映
        SetCanDrawNow(canDraw && !_blockedUntilReenterArea);
        if (_playerObject != null && _gridManager != null)
        {
            Vector2Int cur = _gridManager.WorldToGridPosition(_playerObject.transform.position);
            RefreshTrailState(cur);
        }
        else
        {
            // 参照未設定時はオフ＆クリア
            _trailController?.ToggleTrail(false);
            _trailController?.ClearTrail();
            _trailOn = false;
        }
    }

    private void Update()
    {
        // 実効描画可否を更新（DrawPoint枯渇時は描画不可）
        SetCanDrawNow(canDraw && !_blockedUntilReenterArea && !_drawPointDepleted);

        if (_playerObject == null || _gridManager == null)
        {
            _lastGridPos = null;
            return;
        }

        Vector3 worldPos = _playerObject.transform.position;
        Vector2Int current = _gridManager.WorldToGridPosition(worldPos);

        // DrawPointの状態チェック
        bool currentDrawPointEmpty = _drawPointPresenter.Model.DrawPoint.Value <= 0;

        if (currentDrawPointEmpty && !_drawPointDepleted)
        {
            // DrawPointが0になった瞬間の処理
            _drawPointDepleted = true;
            if (_currentLineCells.Count > 0)
            {
                Debug.LogWarning("ドローポイントが尽きました。現在の線を消去し、ライン描画を完全に停止します。");
                ClearCurrentLine();
                _drawPointPresenter.StopUse();
            }
            // 実効描画可否を更新
            SetCanDrawNow(canDraw && !_blockedUntilReenterArea && !_drawPointDepleted);
            RefreshTrailState(current);
        }

        // DrawPointが枯渇している間は線描画処理をスキップ
        if (_drawPointDepleted)
        {
            // エリアに入った時の回復処理
            if (_gridManager.IsArea(current))
            {
                _drawPointPresenter.Heal();
                _drawPointDepleted = false;
                Debug.Log("エリアに入りました。ドローポイントを回復します。");

                // 実効描画可否を更新
                SetCanDrawNow(canDraw && !_blockedUntilReenterArea && !_drawPointDepleted);
                RefreshTrailState(current);
            }
            _lastGridPos = current;
            return;
        }

        // Trail の状態はフレーム先頭で反映（Area内 or CanDrawNow false なら即オフ＋リセット）
        RefreshTrailState(current);

        // 交差後の停止フェーズ：Area に戻るまで何もしない
        if (_blockedUntilReenterArea)
        {
            if (_gridManager.IsArea(current))
            {
                _blockedUntilReenterArea = false;
                _isOutsideArea = false;
                _lastGridPos = null;
                _path.Clear();
                _sampledPositions.Clear();
                _currentLineCells.Clear();
                _startPoint = null;
                _goalPoint = null;
                _drawPointPresenter.StopUse();

                // エリアに入った時のHeal処理
                _drawPointPresenter.Heal();
                Debug.Log("エリアに戻りました。ドローポイントを回復します。");

                // 解除後のトレイル状態再評価
                RefreshTrailState(current);
            }
            else
            {
                _lastGridPos = null;
            }
            return;
        }

        if (_sampledPositions.Count == 0)
        {
            _lastGridPos = null;
        }

        if (_lastGridPos.HasValue)
        {
            AddSegmentAndDetectCross(_lastGridPos.Value, current);
        }
        else
        {
            // 新規シード
            _path.Clear();
            _path.Add(current);
            _sampledPositions.Add(current);

            _isOutsideArea = !_gridManager.IsArea(current);

            // Area 上では描かない（上書き禁止）
            // DrawPointが0より大きい場合のみ線を描画
            if (_markPathAsLine && CanDrawNow && !_gridManager.IsArea(current) && _drawPointPresenter.Model.DrawPoint.Value > 0)
            {
                _gridManager.SetCell(current, GridManager.CellType.Line);
                _currentLineCells.Add(current);
            }
        }

        _lastGridPos = current;
    }

    private void AddSegmentAndDetectCross(Vector2Int start, Vector2Int end)
    {
        // DrawPointが0以下なら線描画を停止
        if (_drawPointPresenter.Model.DrawPoint.Value <= 0)
        {
            if (!_drawPointDepleted)
            {
                _drawPointDepleted = true;
                Debug.LogWarning("ドローポイントが尽きました。現在の線を消去し、描画を停止します。");

                // 実効描画可否を更新
                SetCanDrawNow(canDraw && !_blockedUntilReenterArea && !_drawPointDepleted);
                RefreshTrailState(end);
            }

            if (_currentLineCells.Count > 0)
            {
                ClearCurrentLine();
                _drawPointPresenter.StopUse();
            }
            return;
        }

        // 安全策：パスが空なら start をシード
        if (_path.Count == 0)
        {
            _path.Add(start);
            _sampledPositions.Add(start);
            if (_markPathAsLine && CanDrawNow && !_gridManager.IsArea(start) && _drawPointPresenter.Model.DrawPoint.Value > 0)
            {
                _gridManager.SetCell(start, GridManager.CellType.Line);
                _currentLineCells.Add(start);
            }
        }

        bool crossed = false;
        bool skipFirst = true;

        foreach (Vector2Int p in GetGridLine(start, end))
        {
            if (skipFirst)
            {
                skipFirst = false;
                continue;
            }

            // 各点でDrawPointをチェック
            if (_drawPointPresenter.Model.DrawPoint.Value <= 0)
            {
                if (!_drawPointDepleted)
                {
                    _drawPointDepleted = true;
                    Debug.LogWarning("ドローポイントが尽きました。線描画を中止し、現在の線を消去します。");

                    // 実効描画可否を更新
                    SetCanDrawNow(canDraw && !_blockedUntilReenterArea && !_drawPointDepleted);
                    RefreshTrailState(p);
                }

                ClearCurrentLine();
                _drawPointPresenter.StopUse();
                return;
            }

            if (_path.Count == 0)
            {
                _path.Add(p);
                _sampledPositions.Add(p);
                if (_markPathAsLine && CanDrawNow && !_gridManager.IsArea(p) && _drawPointPresenter.Model.DrawPoint.Value > 0)
                {
                    _gridManager.SetCell(p, GridManager.CellType.Line);
                    _currentLineCells.Add(p);
                }
                continue;
            }

            Vector2Int prev = _path[_path.Count - 1];

            bool prevIsArea = _gridManager.IsArea(prev);
            bool curIsArea = _gridManager.IsArea(p);

            // Area -> 非Area
            if (prevIsArea && !curIsArea)
            {
                _isOutsideArea = true;
                _startPoint = p;
                _drawPointPresenter.Use();
                if (_markStartGoal)
                {
                    _gridManager.SetCell(p, GridManager.CellType.StartPoint);
                }
            }
            // 非Area -> Area（戻り）
            else if (!prevIsArea && curIsArea)
            {
                _goalPoint = prev;

                if (_markStartGoal)
                {
                    _gridManager.SetCell(prev, GridManager.CellType.GoalPoint);
                }

                _isOutsideArea = false;
                _drawPointPresenter.StopUse();

                if (_floodFill != null && _currentLineCells.Count > 0)
                {
                    // Line を境界に含めるため、消去前に実行
                    _floodFill.FillEnclosedArea(_gridManager, _currentLineCells);
                }

                ClearCurrentLine(); // Area に戻ったら Line は消す

                // Area に戻ったのでトレイル無効＋リセット
                RefreshTrailState(p);
                return;
            }

            // 自己交差検出
            for (int i = 0; i < _path.Count - 1; i++)
            {
                Vector2Int a = _path[i];
                Vector2Int b = _path[i + 1];

                if (a == prev || b == prev)
                {
                    continue;
                }

                if (SegmentsIntersect(prev, p, a, b))
                {
                    crossed = true;
                    break;
                }
            }

            _path.Add(p);
            _sampledPositions.Add(p);

            // Area 上では描かない（上書き禁止）
            // DrawPointが0より大きい場合のみ線を描画
            if (_markPathAsLine && CanDrawNow && !_gridManager.IsArea(p) && _drawPointPresenter.Model.DrawPoint.Value > 0)
            {
                _gridManager.SetCell(p, GridManager.CellType.Line);
                _currentLineCells.Add(p);
            }

            if (crossed)
            {
                Debug.LogWarning("Line crossed! Abandon all states and block until re-enter Area.");
                _blockedUntilReenterArea = true;
                _drawPointPresenter.Loss();

                // ブロック突入に伴いトレイル無効＋リセット
                RefreshTrailState(p);

                ClearCurrentLine();   // 描画中ラインを削除
                _lastGridPos = null;
                return;
            }
        }
    }

    private IEnumerable<Vector2Int> GetGridLine(Vector2Int start, Vector2Int end)
    {
        int x0 = start.x;
        int y0 = start.y;
        int x1 = end.x;
        int y1 = end.y;

        int dx = Mathf.Abs(x1 - x0);
        int dy = Mathf.Abs(y1 - y0);
        int sx = (x0 < x1) ? 1 : -1;
        int sy = (y0 < y1) ? 1 : -1;
        int err = dx - dy;

        while (true)
        {
            yield return new Vector2Int(x0, y0);
            if (x0 == x1 && y0 == y1)
            {
                break;
            }

            int e2 = err << 1;
            if (e2 > -dy)
            {
                err -= dy;
                x0 += sx;
            }
            if (e2 < dx)
            {
                err += dx;
                y0 += sy;
            }
        }
    }

    public void ClearSamples()
    {
        _sampledPositions.Clear();
        _path.Clear();
        _lastGridPos = null;
        _startPoint = null;
        _goalPoint = null;
        _isOutsideArea = false;

        ClearCurrentLine();

        // クリア時はトレイルを必ず無効＋リセット
        if (_playerObject != null && _gridManager != null)
        {
            Vector2Int cur = _gridManager.WorldToGridPosition(_playerObject.transform.position);
            RefreshTrailState(cur);
        }
        else
        {
            _trailController?.ToggleTrail(false);
            _trailController?.ClearTrail();
            _trailOn = false;
        }

        _blockedUntilReenterArea = false;
        SetCanDrawNow(canDraw && !_blockedUntilReenterArea);
    }

    private void ClearCurrentLine()
    {
        if (_currentLineCells.Count > 0)
        {
            _gridManager.RemoveCells(_currentLineCells);
            _currentLineCells.Clear();
        }

        _sampledPositions.Clear();
        _path.Clear();
        _lastGridPos = null;
        _startPoint = null;
        _goalPoint = null;
    }

    // 実効描画可否のみを更新（Trail の制御は RefreshTrailState が担当）
    private void SetCanDrawNow(bool newValue)
    {
        if (CanDrawNow == newValue)
        {
            return;
        }
        CanDrawNow = newValue;

        // 可能なら即トレイル状態も更新
        if (_playerObject != null && _gridManager != null)
        {
            Vector2Int cur = _gridManager.WorldToGridPosition(_playerObject.transform.position);
            RefreshTrailState(cur);
        }
    }

    // トレイルの有効・無効を現在位置から決定
    private void RefreshTrailState(Vector2Int current)
    {
        // 条件：Area外 && CanDrawNow == true && _markPathAsLine == true && DrawPoint > 0 のときだけ描く
        bool shouldTrail = (!_gridManager.IsArea(current)) && CanDrawNow && _markPathAsLine && _drawPointPresenter.Model.DrawPoint.Value > 0;

        if (shouldTrail)
        {
            if (!_trailOn)
            {
                _trailController?.ToggleTrail(true);
                _trailOn = true;
            }
        }
        else
        {
            if (_trailOn)
            {
                _trailController?.ToggleTrail(false);
                _trailController?.ClearTrail();
                _trailOn = false;
            }
            else
            {
                // 既にオフでも、仕様に忠実にクリア要求があるため明示的にクリア
                _trailController?.ClearTrail();
            }
        }
    }

    private static bool SegmentsIntersect(Vector2Int p1, Vector2Int p2, Vector2Int q1, Vector2Int q2)
    {
        int o1 = Orientation(p1, p2, q1);
        int o2 = Orientation(p1, p2, q2);
        int o3 = Orientation(q1, q2, p1);
        int o4 = Orientation(q1, q2, p2);

        if (o1 != o2 && o3 != o4)
        {
            return true;
        }
        if (o1 == 0 && OnSegment(p1, q1, p2))
        {
            return true;
        }
        if (o2 == 0 && OnSegment(p1, q2, p2))
        {
            return true;
        }
        if (o3 == 0 && OnSegment(q1, p1, q2))
        {
            return true;
        }
        if (o4 == 0 && OnSegment(q1, p2, q2))
        {
            return true;
        }

        return false;
    }

    private static int Orientation(Vector2Int a, Vector2Int b, Vector2Int c)
    {
        long abx = (long)b.x - a.x;
        long aby = (long)b.y - a.y;
        long acx = (long)c.x - a.x;
        long acy = (long)c.y - a.y;

        long cross = (abx * acy) - (aby * acx);
        if (cross == 0L)
        {
            return 0;
        }
        return (cross > 0L) ? 1 : -1;
    }

    private static bool OnSegment(Vector2Int a, Vector2Int b, Vector2Int c)
    {
        if (b.x < Mathf.Min(a.x, c.x) || b.x > Mathf.Max(a.x, c.x))
        {
            return false;
        }
        if (b.y < Mathf.Min(a.y, c.y) || b.y > Mathf.Max(a.y, c.y))
        {
            return false;
        }
        return true;
    }
}
