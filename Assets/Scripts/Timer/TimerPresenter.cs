using UnityEngine;
using R3;

public class TimerPresenter : MonoBehaviour
{
    public TimerModel Model => _model;
    private TimerModel _model;
    private TimerView _view;
    [SerializeField] private GameData _gameData;
    [SerializeField] private GaugeHandler _gaugeHandler;
    
    void Awake()
    {
        _model = new TimerModel(_gameData.GameTimeLimit);
        _view = GetComponent<TimerView>();
    }
    
    void Start()
    {
        Bind();
        _model.StartTimer();
    }

    void OnDestroy()
    {
        _model?.Dispose();
    }

    private void Bind()
    {
        _model.Time.Subscribe(time =>
        {
            _view.UpdateTimer(time);
            _gaugeHandler.SetTime(time);
        });
    }
}