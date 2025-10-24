using R3;

public class ExpModel
{
    private readonly ReactiveProperty<int> _exp;
    public ReactiveProperty<int> Exp => _exp;
    public readonly ReactiveProperty<int> _expWall;
    public ReactiveProperty<int> ExpWall => _expWall;
    private LevelPresenter _levelPresenter;
    private int _initialExpWall;

    public ExpModel(int initialExp, int initialExpWall, LevelPresenter levelPresenter)
    {
        _initialExpWall = initialExpWall;
        // 初期値が負の数の場合は0に設定
        _exp = new ReactiveProperty<int>(initialExp < 0 ? 0 : initialExp);
        _expWall = new ReactiveProperty<int>(initialExpWall < 0 ? 0 : initialExpWall);
        _levelPresenter = levelPresenter;
    }

    public void AddExp(int points)
    {
        if (points < 0) return; // 負の経験値は無視

        _exp.Value += points;

        // 経験値が経験値の壁を超えた場合、レベルアップ処理
        while (_exp.Value >= _expWall.Value)
        {
            _exp.Value -= _expWall.Value;
            _levelPresenter.Add(); // レベルアップを通知
            _expWall.Value += 3; // 経験値の壁を3増加させる
        }
    }

    public void ResetExp()
    {
        _exp.Value = 0;
        _expWall.Value = _initialExpWall; // 初期値にリセット
    }
}