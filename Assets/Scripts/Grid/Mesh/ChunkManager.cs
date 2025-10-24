using UnityEngine;
using System.Collections.Generic;
using System.Threading;
using System;
using Cysharp.Threading.Tasks; // UniTaskを使用
using System.Linq;

// メッシュ生成の設定をまとめるための構造体
public struct ChunkSettings
{
    public float simplificationEpsilon;
    public bool useSmoothing;
    public int curveSegments;
    public int smoothingRange;
    public float coordinateScale;
}

public class ChunkManager : MonoBehaviour
{
    [SerializeField] private GameObject chunkPrefab; 
    [SerializeField] private int chunkSize = 16;

    [Header("Coordinate Settings")]
    [SerializeField] private float coordinateScale = 0.25f;

    [Header("Detail Settings")]
    [SerializeField] private float simplificationEpsilon = 1.5f;
    [SerializeField] private bool useSmoothing = true;
    [Range(1, 40)]
    [SerializeField] private int curveSegments = 20;
    [Range(1, 10)]
    [SerializeField] private int smoothingRange = 1;
    
    private Dictionary<Vector2Int, Chunk> _chunks = new Dictionary<Vector2Int, Chunk>();

    public void AddPoints(List<Vector2Int> points)
    {
        var pointsByChunk = GroupPointsByChunk(points);
        var dirtyChunks = new HashSet<Chunk>();

        foreach (var entry in pointsByChunk)
        {
            if (!_chunks.TryGetValue(entry.Key, out Chunk chunk))
            {
                chunk = CreateNewChunk(entry.Key);
            }
            if (chunk.AddPoints(entry.Value))
            {
                MarkChunkAndNeighborsAsDirty(chunk, dirtyChunks);
            }
        }
        RequestUpdateForDirtyChunks(dirtyChunks);
    }
    
    public void RemovePoints(List<Vector2Int> points)
    {
        var pointsByChunk = GroupPointsByChunk(points);
        var dirtyChunks = new HashSet<Chunk>();
        foreach(var entry in pointsByChunk)
        {
            if (_chunks.TryGetValue(entry.Key, out Chunk chunk))
            {
                if(chunk.RemovePoints(entry.Value))
                {
                    MarkChunkAndNeighborsAsDirty(chunk, dirtyChunks);
                }
            }
        }
        RequestUpdateForDirtyChunks(dirtyChunks);
    }

    private void MarkChunkAndNeighborsAsDirty(Chunk centerChunk, HashSet<Chunk> dirtyChunks)
    {
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                if (_chunks.TryGetValue(centerChunk.ChunkCoord + new Vector2Int(x, y), out Chunk neighbor))
                {
                    dirtyChunks.Add(neighbor);
                }
            }
        }
    }
    
    private void RequestUpdateForDirtyChunks(HashSet<Chunk> dirtyChunks)
    {
        var settings = new ChunkSettings
        {
            simplificationEpsilon = this.simplificationEpsilon,
            useSmoothing = this.useSmoothing,
            curveSegments = this.curveSegments,
            smoothingRange = this.smoothingRange,
            coordinateScale = this.coordinateScale
        };

        foreach (var chunk in dirtyChunks)
        {
            HashSet<Vector2Int> borderedPoints = GetPointsWithBorder(chunk.ChunkCoord);
            chunk.RequestMeshUpdate(borderedPoints, settings);
        }
    }

    private HashSet<Vector2Int> GetPointsWithBorder(Vector2Int chunkCoord)
    {
        var collectedPoints = new HashSet<Vector2Int>();
        int minX = chunkCoord.x * chunkSize - 1;
        int maxX = (chunkCoord.x + 1) * chunkSize;
        int minY = chunkCoord.y * chunkSize - 1;
        int maxY = (chunkCoord.y + 1) * chunkSize;

        Vector2Int minChunk = GetChunkCoordFromPoint(new Vector2Int(minX, minY));
        Vector2Int maxChunk = GetChunkCoordFromPoint(new Vector2Int(maxX, maxY));

        for (int x = minChunk.x; x <= maxChunk.x; x++)
        {
            for (int y = minChunk.y; y <= maxChunk.y; y++)
            {
                if (_chunks.TryGetValue(new Vector2Int(x, y), out Chunk neighbor))
                {
                    collectedPoints.UnionWith(neighbor.Points);
                }
            }
        }
        
        var finalPoints = new HashSet<Vector2Int>();
        foreach (var point in collectedPoints)
        {
            if (point.x >= minX && point.x <= maxX && point.y >= minY && point.y <= maxY)
            {
                finalPoints.Add(point);
            }
        }
        return finalPoints;
    }
    
    private Chunk CreateNewChunk(Vector2Int chunkCoord)
    {
        Vector3 position = new Vector3(chunkCoord.x * chunkSize * coordinateScale, chunkCoord.y * chunkSize * coordinateScale, 0);
        GameObject newChunkObject = Instantiate(chunkPrefab, position, Quaternion.identity, this.transform);
        newChunkObject.name = $"Chunk_{chunkCoord.x}_{chunkCoord.y}";
        Chunk newChunk = newChunkObject.GetComponent<Chunk>();
        newChunk.Initialize(chunkCoord, chunkSize); 
        _chunks[chunkCoord] = newChunk;
        return newChunk;
    }

    private Vector2Int GetChunkCoordFromPoint(Vector2Int point)
    {
        return new Vector2Int(Mathf.FloorToInt((float)point.x / chunkSize), Mathf.FloorToInt((float)point.y / chunkSize));
    }

    // ★★★ 不足していたGroupPointsByChunkメソッドを追加 ★★★
    private Dictionary<Vector2Int, List<Vector2Int>> GroupPointsByChunk(List<Vector2Int> points)
    {
        var groupedPoints = new Dictionary<Vector2Int, List<Vector2Int>>();
        foreach (var point in points)
        {
            Vector2Int chunkCoord = GetChunkCoordFromPoint(point);
            if (!groupedPoints.ContainsKey(chunkCoord))
            {
                groupedPoints[chunkCoord] = new List<Vector2Int>();
            }
            groupedPoints[chunkCoord].Add(point);
        }
        return groupedPoints;
    }
}