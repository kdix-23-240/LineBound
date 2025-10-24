using R3;
using Cysharp.Threading.Tasks;
using System.Threading;
using System;

public class DrawPointModel : IDisposable
{
    private readonly ReactiveProperty<float> _drawPoint;
    private readonly ReactiveProperty<float> _maxDrawPoint;
    private readonly CancellationTokenSource _cancellationTokenSource;

    public ReactiveProperty<float> DrawPoint => _drawPoint;
    public ReactiveProperty<float> MaxDrawPoint => _maxDrawPoint;
    private bool _isUse = false;
    public bool IsUse => _isUse;

    public DrawPointModel(float initialDrawPoint)
    {
        _drawPoint = new ReactiveProperty<float>(initialDrawPoint);
        _maxDrawPoint = new ReactiveProperty<float>(initialDrawPoint);
        _cancellationTokenSource = new CancellationTokenSource();
    }

    public void Heal()
    {
        _drawPoint.Value = _maxDrawPoint.Value;
    }

    /// <summary>
    /// ドローポイントを消費するメソッド
    /// _isUseがtrueの間はドローポイントを消費し続ける(非同期でループする)
    /// _isUseがfalseになったらドローポイントの消費を停止する(非同期のループを抜ける)
    /// </summary>
    public void Use()
    {
        _ = ConsumeDrawPointAsync();
    }

    public void StopUse()
    {
        _isUse = false;
    }

    private async UniTaskVoid ConsumeDrawPointAsync()
    {
        _isUse = true;
        while (_isUse && _drawPoint.Value > 0)
        {
            await UniTask.Delay(100, cancellationToken: _cancellationTokenSource.Token);
            _drawPoint.Value -= 1;
            if (_drawPoint.Value < 0)
            {
                _drawPoint.Value = 0;
            }
        }
        _isUse = false;
    }

    public void Dispose()
    {
        _isUse = false;
        _cancellationTokenSource?.Cancel();
        _cancellationTokenSource?.Dispose();
        _drawPoint?.Dispose();
        _maxDrawPoint?.Dispose();
    }

    public void Loss()
    {
        _drawPoint.Value = 0;
    }
}