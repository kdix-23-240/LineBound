using R3;

public class HpModel
{
    private readonly ReactiveProperty<float> _hp;
    private readonly ReactiveProperty<float> _hpMax;


    public ReactiveProperty<float> Hp => _hp;
    public ReactiveProperty<float> HpMax => _hpMax;

    public HpModel(float initialHp)
    {
        // 初期値が負の数の場合は0に設定
        _hp = new ReactiveProperty<float>(initialHp < 0 ? 0 : initialHp);
        _hpMax = new ReactiveProperty<float>(initialHp < 0 ? 0 : initialHp);
    }
}