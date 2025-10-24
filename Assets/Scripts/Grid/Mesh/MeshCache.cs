using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// キャッシュに保存するためのデータ構造
public class CachedMeshData
{
    public List<Vector2> Vertices;
    public List<int> Triangles;
}

public static class MeshCache
{
    // キャッシュ本体。キーは設定から計算したハッシュ値、値は計算済みのメッシュデータ
    private static readonly Dictionary<int, CachedMeshData> _cache = new Dictionary<int, CachedMeshData>();

    /// <summary>
    /// キャッシュからメッシュデータを取得しようと試みます。
    /// </summary>
    public static bool TryGet(int key, out CachedMeshData data)
    {
        return _cache.TryGetValue(key, out data);
    }

    /// <summary>
    /// 計算済みのメッシュデータをキャッシュに追加します。
    /// </summary>
    public static void Add(int key, CachedMeshData data)
    {
        _cache[key] = data;
    }

    /// <summary>
    /// メッシュの形状を決定する全ての要素からユニークなハッシュキーを計算します。
    /// </summary>
    public static int CalculateKey(HashSet<Vector2Int> points, float epsilon, bool useSmoothing, int segments)
    {
        unchecked // オーバーフローを許可
        {
            int hash = 17;
            hash = hash * 23 + epsilon.GetHashCode();
            hash = hash * 23 + useSmoothing.GetHashCode();
            hash = hash * 23 + segments.GetHashCode();

            // 点群は順序を保証してハッシュ値を計算
            foreach (var point in points.OrderBy(p => p.x).ThenBy(p => p.y))
            {
                hash = hash * 23 + point.GetHashCode();
            }
            return hash;
        }
    }
    
    /// <summary>
    /// キャッシュをクリアします。
    /// </summary>
    public static void Clear()
    {
        _cache.Clear();
    }
}