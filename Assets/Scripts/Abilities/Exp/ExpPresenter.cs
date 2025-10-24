using UnityEngine;
using R3;

public class ExpPresenter : MonoBehaviour, IAbility
{
    private ExpModel _model;
    public ExpModel Model => _model;
    private ExpView _view;
    [SerializeField] private int _initialExpWall = 1;
    [SerializeField] private LevelPresenter _levelPresenter;
    [SerializeField] private GaugeHandler _gaugeHandler;

    void Awake()
    {
        _model = new ExpModel(0, _initialExpWall, _levelPresenter);
        _view = GetComponent<ExpView>();
    }

    void Start()
    {
        if (_view == null)
        {
            Debug.LogError("ExpPresenter: ExpView is not assigned in the inspector.");
            return;
        }
        if (_model == null)
        {
            Debug.LogError("ExpPresenter: ExpModel is not initialized.");
            return;
        }
        Bind();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            Add(1);
        }
    }

    private void Bind()
    {
        _model.ExpWall.Subscribe(expWall =>
        {
            _view.UpdateExpText(_model.Exp.Value, expWall);
            _gaugeHandler.SetMaxEXP(expWall);
        });
        _model.Exp.Subscribe(exp =>
        {
            _view.UpdateExpText(exp, _model.ExpWall.Value);
            _gaugeHandler.SetEXP(exp);
        });
    }

    public void Add(int num)
    {
        _model.AddExp(1);
    }
    public void Decrease(int num)
    {
    }
    public void Reset()
    {
        _model.ResetExp();
    }
}
