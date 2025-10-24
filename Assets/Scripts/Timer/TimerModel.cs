using R3;
using Cysharp.Threading.Tasks;
using System.Threading;

public class TimerModel
{
    private readonly ReactiveProperty<int> _time;
    public ReactiveProperty<int> Time => _time;
    private CancellationTokenSource _cancellationTokenSource;

    public TimerModel(int initialTime)
    {
        _time = new ReactiveProperty<int>(initialTime);
        _cancellationTokenSource = new CancellationTokenSource();
    }

    public void StartTimer()
    {
        StartTimerAsync().Forget();
    }

    public void StopTimer()
    {
        _cancellationTokenSource?.Cancel();
    }

    private async UniTaskVoid StartTimerAsync()
    {
        while (_time.Value > 0 && !_cancellationTokenSource.Token.IsCancellationRequested)
        {
            await UniTask.Delay(1000, cancellationToken: _cancellationTokenSource.Token);
            if (_time.Value > 0)
            {
                DecreaseTime(1);
            }
        }
    }

    public void DecreaseTime(int amount)
    {
        _time.Value -= amount;
        if (_time.Value < 0)
        {
            _time.Value = 0;
        }
    }

    public void Dispose()
    {
        _cancellationTokenSource?.Cancel();
        _cancellationTokenSource?.Dispose();
    }
}