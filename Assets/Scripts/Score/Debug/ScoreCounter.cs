using UnityEngine;


public class ScoreCounter : MonoBehaviour
{
    [SerializeField] private ScorePresenter _scorePresenter;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            // スペースキーが押されたらスコアを10点追加
            _scorePresenter.AddScore(10);
        }
    }
}