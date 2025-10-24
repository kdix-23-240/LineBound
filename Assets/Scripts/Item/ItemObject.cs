using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class ItemObject : MonoBehaviour
{
    public enum ItemType
    {
        Heal,
    }
    
    [SerializeField] private ItemType _itemType;
    [Header("デスポーン設定")]
    [SerializeField] private float _despawnTime = 10f; // デスポ
    [SerializeField] private float _despawnDistance = 30f; // プレイヤーからの距離がこの値を超えたらデスポーン
    [Header("ヒールの場合の設定")]
    [SerializeField] private int _healAmount = 20;

    private HpPresenter _hpPresenter;
    
    private Action _onDisable;  // 非アクティブ化するためのコールバック
    private int _itemId;
    private CancellationTokenSource _cancellationTokenSource;

    #region Unity Methods

    private void OnEnable()
    {
        _cancellationTokenSource = new CancellationTokenSource();
        StartDespawnLoop(_despawnTime, _cancellationTokenSource.Token).Forget();
    }
    
    private void OnDisable()
    {
        _cancellationTokenSource.Cancel();
        _cancellationTokenSource.Dispose();
        _cancellationTokenSource = null;
    }

    private void OnCollisionEnter(Collision other)
    {
        Debug.Log("ItemObject: OnCollisionEnter");
        if (other.gameObject.CompareTag("Player"))
        {
            AffectPlayer(other.gameObject);
            _onDisable?.Invoke();
        }
    }

    #endregion

    #region Public Methods

    public void Initialize(Action onDisable, HpPresenter hpPresenter)
    {
        _onDisable = onDisable;
        _itemId = ItemTracker.GenerateItemId();
        _hpPresenter = hpPresenter;
        
        gameObject.name = $"Item_{_itemId}";
    }

    #endregion
    
    private async UniTask StartDespawnLoop(float delay, CancellationToken token = default)
    {
        while (true)
        {
            await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: token);
            _onDisable?.Invoke();
            
            token.ThrowIfCancellationRequested();
        }
    }
    
    private void AffectPlayer(GameObject player)
    {
        switch (_itemType)
        {
            case ItemType.Heal:
                // TODO ヒール処理
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }
}
