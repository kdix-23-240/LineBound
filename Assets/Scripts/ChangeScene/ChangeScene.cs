using UnityEngine;
using UnityEngine.SceneManagement;
using DG.Tweening;
using UnityEngine.UI;

public class ChangeScene : MonoBehaviour
{
    [SerializeField] private string mainSceneName = "MainTest";
    [SerializeField] private string titleSceneName = "Title";
    [SerializeField] private Image changeSceneMask;

    public void TitleToGame()
    {


        SceneManager.LoadScene(mainSceneName);

    }

    public void GameToTitle()
    {

        SceneManager.LoadScene(titleSceneName);

    }

    public void gameToRetry()
    {

        SceneManager.LoadScene(mainSceneName);

    }
}