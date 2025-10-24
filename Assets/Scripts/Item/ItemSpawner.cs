using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Pool;

public class ItemSpawner : MonoBehaviour
{
    [Header("アイテムのプレハブ")]
    [SerializeField] ItemObject _itemPrefab;
    
    [Header("スポーン設定")]
    [SerializeField] private Transform[] _spawnPoints;
    [SerializeField] int _maxItemCount = 5;
    [SerializeField] float _spawnInterval = 3f;
    
    [Header("参照")]
    [SerializeField] HpPresenter _hpPresenter;
    
    private ObjectPool<ItemObject> _objectPool;
    
    private void OnEnable()
    {
        InitializeSystem();
    }
    
    private void InitializeSystem()
    {
        _objectPool = new ObjectPool<ItemObject>(Create, OnGetFromPool, OnRelease, OnDestroyPooledObject, maxSize: _maxItemCount);
        SpawnLoop().Forget();
    }
    
    public ItemObject Instantiate(Vector3 position)
    {
        var item = _objectPool.Get();
        item.transform.position = position;
        
        // アイテムのシステムを初期化
        item.Initialize(() => _objectPool.Release(item), _hpPresenter);

        return item;
    }
    
    private async UniTask SpawnLoop()
    {
        // UniTaskを使用して非同期でスポーンループを実行
        while (true)
        {
            if (ItemTracker.GetActiveItemCount() < _maxItemCount)
            {
                var spawnPoint = _spawnPoints[Random.Range(0, _spawnPoints.Length)];
                Instantiate(spawnPoint.position);
            }
            
            await UniTask.Delay(System.TimeSpan.FromSeconds(_spawnInterval));
        }
    }
    
    private ItemObject Create()
    {
        var item = Instantiate(_itemPrefab);
        item.gameObject.SetActive(true);
        
        return item;
    }
    
    private void OnGetFromPool(ItemObject item)
    {
        item.gameObject.SetActive(true);
        ItemTracker.RegisterItem(item);
    }
    
    private void OnRelease(ItemObject item)
    {
        item.gameObject.SetActive(false);
        ItemTracker.UnregisterItem(item);
    }
    
    private void OnDestroyPooledObject(ItemObject item)
    {
        Destroy(item.gameObject);
    }
}
