using R3;

public class ScoreModel
{
    private readonly ReactiveProperty<int> _score;
    public ReactiveProperty<int> Score => _score;

    public ScoreModel(int initialScore)
    {
        // 初期値が負の数の場合は0に設定
        _score = new ReactiveProperty<int>(initialScore < 0 ? 0 : initialScore);
    }

    public void AddScore(int points)
    {
        if (points < 0)
        {
            // 負のポイントは加算しない
            return;
        }
        _score.Value += points;
    }
}