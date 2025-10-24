using UnityEngine;
using R3;

public class DrawPointPresenter : MonoBehaviour, IAbility
{
    private DrawPointModel model;
    public DrawPointModel Model => model;
    private DrawPointView view;
    [SerializeField] private InitialAbilityData initialAbilityData; // 初期値を設定するためのデータ
    [SerializeField] private GameData _gameData; // ゲーム全体のデータ
    [SerializeField] GaugeHandler _gaugeHandler;

    void Awake()
    {
        model = new DrawPointModel(initialAbilityData.InitialDrawPoint);
        view = GetComponent<DrawPointView>();
    }

    void Start()
    {
        if (view == null)
        {
            Debug.LogError("DrawPointPresenter: DrawPointView is not assigned in the inspector.");
            return;
        }
        if (model == null)
        {
            Debug.LogError("DrawPointPresenter: DrawPointModel is not initialized.");
            return;
        }
        Bind();
    }

    void OnDestroy()
    {
        model.Dispose();
    }

    /// <summary>
    /// ViewとModelを結びつける
    /// ModelのSpeedが変化したらViewのUpdateSpeedを呼び出す
    /// </summary>
    private void Bind()
    {
        model.MaxDrawPoint.Subscribe(drawPoint =>
        {
            Heal();
            _gaugeHandler.SetMaxDP(drawPoint);
        });
        model.DrawPoint.Subscribe(drawPoint =>
        {
            view.UpdateDrawPoint(drawPoint);
            _gaugeHandler.SetDP(drawPoint);
        });
    }

    /// <summary>
    /// 引数を足し合わせる
    /// </summary>
    public void Add(int num)
    {
        // model.DrawPoint.Value += num;
        Add();
    }

    public void Add()
    {
        model.MaxDrawPoint.Value *= _gameData.AddDrawPointRate;
    }

    /// <summary>
    /// 引数を引き算する
    /// 0未満にならないようにクランプする
    /// </summary>
    public void Decrease(int num)
    {
        var newValue = model.MaxDrawPoint.Value - num;
        model.MaxDrawPoint.Value = newValue < 0 ? 0 : newValue;
    }

    /// <summary>
    /// 初期値にリセットする
    /// </summary>
    public void Reset()
    {
        model.MaxDrawPoint.Value = initialAbilityData.InitialDrawPoint;
    }

    public void Use()
    {
        model.Use();
    }

    public void StopUse()
    {
        model.StopUse();
        Heal();
    }

    public void Heal()
    {
        model.Heal();
    }

    public void Loss()
    {
        model.Loss();
    }
}