using UnityEngine;
using UnityEngine.UI;

public class ResultScore : MonoBehaviour
{
    [SerializeField] private Text _scoreText;
    [SerializeField] private ScorePresenter _scorePresenter;

    void OnEnable()
    {
        Time.timeScale = 0f; // ゲームを一時停止
        if (_scorePresenter == null)
        {
            Debug.LogError("ResultScore: ScorePresenter is not assigned in the inspector.");
            return;
        }
        DisplayFinalScore();
    }

    void OnDestroy()
    {
        Time.timeScale = 1f; // ゲームを再開
    }

    private void DisplayFinalScore()
    {
        int finalScore = _scorePresenter != null ? _scorePresenter.Model.Score.Value : 0;
        _scoreText.text = $"{finalScore} pt";
    }
}