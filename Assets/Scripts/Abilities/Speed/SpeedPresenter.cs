using UnityEngine;
using R3;
using Proto.Input.Examples;

public class SpeedPresenter : MonoBehaviour, IAbility
{
    private SpeedModel model;
    public SpeedModel Model => model;
    private SpeedView view;
    [SerializeField] private InitialAbilityData initialAbilityData; // 初期値を設定するためのデータ
    [SerializeField] private GameData _gameData; // ゲーム全体のデータ
    [SerializeField] private ProtoJoystickExample _joystickExample; // ジョイスティックの参照

    void Awake()
    {
        model = new SpeedModel(initialAbilityData.InitialSpeed);
        view = GetComponent<SpeedView>();
        if (_joystickExample != null)
        {
            _joystickExample.MovementSpeed = model.Speed.Value;
            Debug.Log($"{_joystickExample.name}のMovementSpeedを{model.Speed.Value}に設定しました。");
        }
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
        model.Speed.Subscribe(speed =>
        {
            view.UpdateSpeed(speed);
            if (_joystickExample != null)
            {
                _joystickExample.MovementSpeed = speed;
            }
        });
    }

    /// <summary>
    /// 引数を足し合わせる
    /// テスト用
    /// </summary>
    public void Add(int num)
    {
        // 整数を浮動小数点数に変換してから加算
        // model.Speed.Value += (float)num;
        Add();
    }

    public void Add()
    {
        model.Speed.Value *= _gameData.AddSpeedRate;
    }

    /// <summary>
    /// 引数を引き算する
    /// 0未満にならないようにクランプする
    /// </summary>
    public void Decrease(int num)
    {
        var newValue = model.Speed.Value - (float)num;
        model.Speed.Value = newValue < 0 ? 0 : newValue;
    }

    /// <summary>
    /// 初期値にリセットする
    /// </summary>
    public void Reset()
    {
        model.Speed.Value = initialAbilityData.InitialSpeed;
    }
}