using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;

public class EnemyController : MonoBehaviour
{
    private static int _idCounter = 0;

    private static int GetNextId()
    {
        return _idCounter++;
    }
    
    public enum EnemyTargetType
    {
        Player,
        Area
    }
    
    [Header("詳細設定")]
    [SerializeField] private EnemyTargetType _targetType = EnemyTargetType.Player;
    [SerializeField] private float _moveSpeed = 2.0f;
    [SerializeField] private float _attackPower = 10f;
    [SerializeField] private int _attackPowerToArea = 1;
    [SerializeField] private float _despawnDelay = 30f; // デスポーンまでの時間（秒）
    [SerializeField] private float _despawnDistance = 50f; // プレイヤーからの距離がこの値を超えたらデスポーン
    
    public ReactiveProperty<Vector2Int> NowGridPosition = new();
    private GameObject _player;
    private HpPresenter _hpPresenter;
    private ExpPresenter _expPresenter;
    private GridManager _gridManager;
    private Vector3 _areaPosition; // エリアへの移動先
    private Action _onDisable;  // 非アクティブ化するためのコールバック
    
    private int _enemyId;
    private CancellationTokenSource _cancellationTokenSource;

    #region Unity Methods

    private void OnEnable()
    {
        EnemyTracker.RegisterEnemy(this);
        
        _cancellationTokenSource = new CancellationTokenSource();
        _enemyId = GetNextId();
        gameObject.name = $"Enemy_{_enemyId}";
        StartDespawnLoop(_despawnDelay).Forget();
    }
    
    private void OnDisable()
    {
        EnemyTracker.UnregisterEnemy(this);
        
        _cancellationTokenSource.Cancel();
        _cancellationTokenSource.Dispose();
        _cancellationTokenSource = null;
    }

    private void Update()
    {
        if (_targetType == EnemyTargetType.Player)
        {
            MoveToPlayer();
        }
        else if (_targetType == EnemyTargetType.Area)
        {
            MoveToArea();
            
            // 領域に振れていたら攻撃
            if (_gridManager != null && _gridManager.GetCellType(NowGridPosition.CurrentValue) == GridManager.CellType.Area)
            {
                AttackArea(NowGridPosition.CurrentValue);
                Death(selfDestruct: true);
            }
        }
    }

    private void OnCollisionEnter(Collision other)
    {
        Debug.Log("EnemyController: OnCollisionEnter with " + other.gameObject.name);
        if (other.gameObject.CompareTag("Player"))
        {
            AttackPlayer();
            Death(selfDestruct: true);
        }
    }

    #endregion

    #region Public Methods

    public void Initialize(GameObject player, GridManager gridManager, HpPresenter hpPresenter,
        ExpPresenter expPresenter, Action onDisable = null)
    {
        _player = player;
        _gridManager = gridManager;
        _hpPresenter = hpPresenter;
        _expPresenter = expPresenter;
        _areaPosition = _gridManager.GetAreaCenterInWorld();
        _onDisable = onDisable;
        NowGridPosition.Value = GridManager.StaticWorldToGridPosition(transform.position);
    }
    
    public void Death(bool selfDestruct = false)
    {
        // 敵の自己破壊を記述
        _onDisable?.Invoke();
        
        if (!selfDestruct)
        {
            _expPresenter.Add(1); // 経験値を1追加
        }
    }

    #endregion
    
    private async UniTask StartDespawnLoop(float delay, CancellationToken token = default)
    {
        // UniTaskを使用して非同期でデスポーンループを作成する

        while (true)
        {
            // 指定された遅延時間を待つ
            await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: token);
            
            // デスポーン処理を実行
            if (_player == null) continue;
            // Sqrtを使わずに距離の二乗を比較してパフォーマンスを向上
            float distanceSqr = (_player.transform.position - transform.position).sqrMagnitude;
            if (distanceSqr > _despawnDistance * _despawnDistance)
            {
                Death(selfDestruct: true);
            }
            
            // キャンセル
            token.ThrowIfCancellationRequested();
        }
    }

    private void MoveToPlayer()
    {
        // プレイヤーへの移動を記述
        if (_player == null) return;
        
        MoveTo(_player.transform.position);
        
        // グリッドが領域内なら死ぬように
        if (!GridManager.StaticIsEmpty(NowGridPosition.CurrentValue))
        {
            Death(selfDestruct: true);
        }
    }

    private void MoveToArea()
    {
        // エリアへの移動を記述
        MoveTo(_areaPosition);
        
        // 目的地に到達したら停止
        if (Vector3.Distance(transform.position, _areaPosition) < 0.1f)
        {
            Death(selfDestruct: true);
        }
    }
    
    private void MoveTo(Vector3 targetPosition)
    {
        Vector3 direction = (targetPosition - transform.position).normalized;
        
        //場所
        transform.position += direction * _moveSpeed * Time.deltaTime;
        // 方向
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(new Vector3(0, 0, angle - 90)); // -90度のオフセットを追加して調整
        
        // グリッド位置の更新
        NowGridPosition.Value = GridManager.StaticWorldToGridPosition(transform.position);
    }
    
    private void AttackPlayer()
    {
        _hpPresenter.Model.Hp.Value -= _attackPower;
    }
    
    private void AttackArea(Vector2Int targetPosition)
    {
        if (_gridManager == null) return;
        
        // エリアへの攻撃を記述
        var gridPos = targetPosition;
        
        // Cellを消す範囲を決める
        List<Vector2Int> areaCells = new List<Vector2Int>();
        int range = _attackPowerToArea;
        
        for (int x = -range; x <= range; x++)
        {
            for (int y = -range; y <= range; y++)
            {
                Vector2Int checkPos = new Vector2Int(gridPos.x + x, gridPos.y + y);
                if (_gridManager.GetCellType(checkPos) == GridManager.CellType.Area)
                {
                    areaCells.Add(checkPos);
                }
            }
        }
        
        // Cellを消す
        _gridManager.RemoveCells(areaCells);
    }
}
