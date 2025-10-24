using UnityEngine;
using UnityEngine.UI;

public class ScoreView : MonoBehaviour
{
    [SerializeField] private Text _scoreText;

    public void UpdateScoreText(int score)
    {
        _scoreText.text = $"Score: {score}";
    }
}