using UnityEngine;
using R3;

public class HpPresenter : MonoBehaviour, IAbility
{
    private HpModel model;
    public HpModel Model => model;
    private HpView view;
    [SerializeField] private InitialAbilityData initialAbilityData; // 初期値を設定するためのデータ
    [SerializeField] private GameData gameData; // ゲーム全体のデータ
    [SerializeField] GaugeHandler gaugeHandler;

    void Awake()
    {
        model = new HpModel(initialAbilityData.InitialHp);
        view = GetComponent<HpView>();
    }

    void Start()
    {
        if (view == null)
        {
            Debug.LogError("SpeedPresenter: SpeedView is not assigned in the inspector.");
            return;
        }
        if (model == null)
        {
            Debug.LogError("SpeedPresenter: SpeedModel is not initialized.");
            return;
        }
        Bind();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.H))
        {
            Heal();
        }
    }

    /// <summary>
    /// ViewとModelを結びつける
    /// ModelのSpeedが変化したらViewのUpdateSpeedを呼び出す
    /// </summary>
    private void Bind()
    {
        model.HpMax.Subscribe(hpMax =>
        {
            view.UpdateHp(model.Hp.Value, hpMax);
            gaugeHandler.SetMaxHP(hpMax);
        });
        model.Hp.Subscribe(hp =>
        {
            view.UpdateHp(hp, model.HpMax.Value);
            gaugeHandler.SetHP(hp);
        });
    }

    /// <summary>
    /// 引数を足し合わせる
    /// </summary>
    public void Add(int num)
    {
        // model.Hp.Value += num;
        Add();
    }

    public void Add()
    {
        model.Hp.Value *= gameData.AddHpRate;
        model.HpMax.Value *= gameData.AddHpRate;
    }

    /// <summary>
    /// 引数を引き算する
    /// 0未満にならないようにクランプする
    /// </summary>
    public void Decrease(int num)
    {
        var newValue = model.Hp.Value - num;
        model.Hp.Value = newValue < 0 ? 0 : newValue;
    }

    /// <summary>
    /// 初期値にリセットする
    /// </summary>
    public void Reset()
    {
        model.Hp.Value = initialAbilityData.InitialHp;
        model.HpMax.Value = initialAbilityData.InitialHp;
    }

    public void Heal()
    {
        var healAmount = model.HpMax.Value * gameData.HealRate;
        model.Hp.Value += healAmount;
        if (model.Hp.Value > model.HpMax.Value)
        {
            model.Hp.Value = model.HpMax.Value;
        }
    }
}