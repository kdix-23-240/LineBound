using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

public class EnemySpawner : MonoBehaviour
{
    [Header("敵の設定")]
    [SerializeField] private EnemyController _enemy;
    [Header("出現ポイントの設定")]
    [SerializeField] private Transform[] _spawnPoints;
    [SerializeField] private float _spawnInterval = 2.0f;
    [SerializeField] private int _maxEnemyCount = 1000;
    [Header("参照")]
    [SerializeField] private GameObject _player;
    [SerializeField] private GameData _gameData;
    [SerializeField] private GridManager _gridManager;
    [SerializeField] private HpPresenter _hpPresenter;
    [SerializeField] private ExpPresenter _expPresenter;
    [SerializeField] private TimerPresenter _timerPresenter;
    
    private ObjectPool<EnemyController> _objectPool;
    
    private void Start()
    {
        InitializeSystem();
    }

    private void InitializeSystem()
    {
        _objectPool = new ObjectPool<EnemyController>(Create, OnGetFromPool, OnRelease, OnDestroyPooledObject, maxSize: _maxEnemyCount);
        SpawnLoop().Forget();
    }

    public EnemyController Instantiate(Vector3 position)
    {
        var enemy = _objectPool.Get();
        enemy.transform.position = position;
        
        // 敵のシステムを初期化
        enemy.Initialize(_player, _gridManager, _hpPresenter, _expPresenter, () => _objectPool.Release(enemy));

        return enemy;
    }

    private async UniTask SpawnLoop()
    {
        // UniTaskを使用して非同期でスポーンループを実行
        while (true)
        {
            // ゲーム時間からスポーン数を計算する
            var gameTime = _timerPresenter.Model.Time.Value /_gameData.GameTimeLimit ;
            var calculatedMaxEnemyCount = Mathf.Max(1, _spawnPoints.Length * gameTime);
            Debug.Log("calculatedMaxEnemyCount: " + calculatedMaxEnemyCount);
            // 場所の数からランダムでスポーンポイントを選択
            var randomSpawnCount = Random.Range(1, calculatedMaxEnemyCount);
            for (int i = 0; i < randomSpawnCount; i++)
            {
                if (EnemyTracker.GetActiveEnemyCount() < _maxEnemyCount)
                {
                    var spawnPoint = _spawnPoints[Random.Range(0, _spawnPoints.Length)];
                
                    // 領域内のみ出現するようにする
                    if (GridManager.StaticIsEmpty(GridManager.StaticWorldToGridPosition(spawnPoint.position)))
                    {
                        Instantiate(spawnPoint.position);
                    }
                }
            }
            
            await UniTask.Delay(System.TimeSpan.FromSeconds(_spawnInterval));
        }
    }

    private EnemyController Create()
    {
        var enemy = Object.Instantiate(_enemy);
        enemy.gameObject.SetActive(true);
        
        return enemy;
    }

    private void OnRelease(EnemyController enemy)
    {
        if (enemy.gameObject.activeSelf)
        {
            enemy.gameObject.SetActive(false);
        }
    }
    
    private void OnGetFromPool(EnemyController enemy)
    {
        enemy.gameObject.SetActive(true);
        Debug.Log("EnemySpawner: Enemy released from pool: " + enemy.gameObject.name);
    }
    
    private void OnDestroyPooledObject(EnemyController enemy)
    {
        Destroy(enemy.gameObject);
    }
}
