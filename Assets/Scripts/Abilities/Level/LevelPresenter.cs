using UnityEngine;
using R3;

public class LevelPresenter : MonoBehaviour, IAbility
{
    private LevelModel model;
    public LevelModel Model => model;
    private LevelView view;

    void Awake()
    {
        model = new LevelModel(1);
        view = GetComponent<LevelView>();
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

    /// <summary>
    /// ViewとModelを結びつける
    /// ModelのSpeedが変化したらViewのUpdateSpeedを呼び出す
    /// </summary>
    private void Bind()
    {
        model.Level.Subscribe(level => view.UpdateLevel(level));
    }

    /// <summary>
    /// 引数を足し合わせる
    /// テスト用
    /// </summary>
    public void Add(int num)
    {
        // model.Level.Value += num;
        Add();
    }

    public void Add()
    {
        model.Level.Value += 1;
    }

    /// <summary>
    /// 引数を引き算する
    /// 0未満にならないようにクランプする
    /// </summary>
    public void Decrease(int num)
    {
        var newValue = model.Level.Value - num;
        model.Level.Value = newValue < 0 ? 0 : newValue;
    }

    /// <summary>
    /// 初期値にリセットする
    /// </summary>
    public void Reset()
    {
        model.Level.Value = 1;
    }
}