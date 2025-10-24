using R3;

public class LevelModel
{
    private readonly ReactiveProperty<int> _level;

    public ReactiveProperty<int> Level => _level;

    public LevelModel(int initialLevel)
    {
        // 初期値が負の数の場合は0に設定
        _level = new ReactiveProperty<int>(initialLevel < 0 ? 0 : initialLevel);
    }
}