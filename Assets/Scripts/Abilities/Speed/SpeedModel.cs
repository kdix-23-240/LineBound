using R3;

public class SpeedModel
{
    private readonly ReactiveProperty<float> _speed;

    public ReactiveProperty<float> Speed => _speed;

    public SpeedModel(float initialSpeed)
    {
        // 初期値が負の数の場合は0に設定
        _speed = new ReactiveProperty<float>(initialSpeed < 0 ? 0 : initialSpeed);
    }
}