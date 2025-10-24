using UnityEngine;
using R3;

public class ScorePresenter : MonoBehaviour
{
    private ScoreModel _model;
    public ScoreModel Model => _model;
    private ScoreView _view;
    [SerializeField] private GaugeHandler _gaugeHandler;

    void Awake()
    {
        _model = new ScoreModel(0);
        _view = GetComponent<ScoreView>();
    }

    void Start()
    {
        if (_view == null)
        {
            Debug.LogError("ScorePresenter: ScoreView is not assigned in the inspector.");
            return;
        }
        if (_model == null)
        {
            Debug.LogError("ScorePresenter: ScoreModel is not initialized.");
            return;
        }
        Bind();
    }

    private void Bind()
    {
        _model.Score.Subscribe(score =>
        {
            _view.UpdateScoreText(score);
            _gaugeHandler.SetScore(score);
        });
    }

    public void AddScore(int points)
    {
        _model.AddScore(points);
    }
}