using UnityEngine;
using System.Collections.Generic;
using System.Threading;
using System.Diagnostics;
using System;
using Cysharp.Threading.Tasks; // UniTaskを使用
using System.Linq;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Chunk : MonoBehaviour
{
    public Vector2Int ChunkCoord { get; private set; }
    public IReadOnlyCollection<Vector2Int> Points => _points;
    private HashSet<Vector2Int> _points = new HashSet<Vector2Int>();
    private int _chunkSize;
    
    private CancellationTokenSource _cancellationSource;

    private float _simplificationEpsilon;
    private bool _useSmoothing;
    private int _curveSegments;
    private int _smoothingRange;
    private float _coordinateScale;

    public void Initialize(Vector2Int chunkCoord, int chunkSize)
    {
        ChunkCoord = chunkCoord;
        _chunkSize = chunkSize;
    }

    public bool AddPoints(IEnumerable<Vector2Int> pointsToAdd)
    {
        int initialCount = _points.Count;
        _points.UnionWith(pointsToAdd);
        return _points.Count > initialCount;
    }

    public bool RemovePoints(IEnumerable<Vector2Int> pointsToRemove)
    {
        int initialCount = _points.Count;
        _points.ExceptWith(pointsToRemove);
        return _points.Count < initialCount;
    }

    public async void RequestMeshUpdate(HashSet<Vector2Int> borderedPoints, ChunkSettings settings)
    {
        _simplificationEpsilon = settings.simplificationEpsilon;
        _useSmoothing = settings.useSmoothing;
        _curveSegments = settings.curveSegments;
        _smoothingRange = settings.smoothingRange;
        _coordinateScale = settings.coordinateScale;

        _cancellationSource?.Cancel();
        _cancellationSource = new CancellationTokenSource();
        
        // ★★★ LinkTokenの代わりにCancellationTokenSource.CreateLinkedTokenSourceを使用 ★★★
        var destroyToken = this.GetCancellationTokenOnDestroy();
        var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(_cancellationSource.Token, destroyToken);
        var token = linkedCts.Token;

        try
        {
            await UniTask.Delay(TimeSpan.FromSeconds(0.05f), cancellationToken: token);
            await GenerateMeshAsync(borderedPoints, token);
        }
        catch (OperationCanceledException) { }
        finally
        {
            linkedCts.Dispose(); // linkedCtsを破棄
        }
    }
    
    private async UniTask GenerateMeshAsync(HashSet<Vector2Int> pointsForCalculation, CancellationToken token)
    {
        if (_points.Count == 0)
        {
            GetComponent<MeshFilter>().mesh = null;
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        
        var meshData = await System.Threading.Tasks.Task.Run(() =>
        {
            List<List<Vector2Int>> allContours = ContourTracer.TraceAll(pointsForCalculation);
            if (allContours == null || allContours.Count == 0) return null;

            var finalVertices = new List<Vector2>();
            var finalTriangles = new List<int>();

            foreach (var contour in allContours)
            {
                var singleMeshData = CalculateMeshDataForContour(contour);
                if (singleMeshData != null)
                {
                    int vertexOffset = finalVertices.Count;
                    finalVertices.AddRange(singleMeshData.Vertices);
                    foreach (var tri in singleMeshData.Triangles)
                    {
                        finalTriangles.Add(tri + vertexOffset);
                    }
                }
            }
            return new CachedMeshData { Vertices = finalVertices, Triangles = finalTriangles };
        }, token);

        stopwatch.Stop();
        
        if (this == null || token.IsCancellationRequested || meshData == null) return;
        
        CreateMeshFromData(meshData);
    }

    private CachedMeshData CalculateMeshDataForContour(List<Vector2Int> contour)
    {
        if (contour == null || contour.Count < 3) return null;
        
        var contourFloat = contour.ConvertAll(p => new Vector2(p.x, p.y));
        List<Vector2> simplifiedContour = DouglasPeucker.Simplify(contourFloat, _simplificationEpsilon);
        
        // 処理を中断するのではなく、単純化前の元の輪郭データを使用するフォールバック処理を追加。
        List<Vector2> finalContour;
        if (simplifiedContour.Count < 3)
        {
            finalContour = contourFloat; // 単純化前の輪郭を使用
        }
        else
        {
            finalContour = simplifiedContour; // 正常に単純化できた輪郭を使用
        }
        
        if (_useSmoothing)
        {
            finalContour = CurveSmoother.SmoothWithCatmullRom(simplifiedContour, _curveSegments, _smoothingRange);
        }
        if (finalContour.Count < 3) return null;
        List<int> triangles = Triangulator.Triangulate(finalContour);
        if (triangles == null || triangles.Count == 0) return null;
        return new CachedMeshData { Vertices = finalContour, Triangles = triangles };
    }

    private void CreateMeshFromData(CachedMeshData meshData)
    {
        var mesh = new Mesh();
        var baseOffset = new Vector2(ChunkCoord.x * _chunkSize, ChunkCoord.y * _chunkSize);
        var localVertices = new Vector3[meshData.Vertices.Count];
        for (int i = 0; i < meshData.Vertices.Count; i++)
        {
            Vector2 localPos = meshData.Vertices[i] - baseOffset;
            localVertices[i] = new Vector3((localPos.x + 0.5f) * _coordinateScale, (localPos.y + 0.5f) * _coordinateScale, 0);
        }
        int[] trianglesArray = meshData.Triangles.ToArray();
        for (int i = 0; i < trianglesArray.Length; i += 3)
        {
            (trianglesArray[i], trianglesArray[i + 1]) = (trianglesArray[i + 1], trianglesArray[i]);
        }
        mesh.vertices = localVertices;
        mesh.triangles = trianglesArray;
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();
        GetComponent<MeshFilter>().mesh = mesh;
    }
}