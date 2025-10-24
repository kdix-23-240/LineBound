using UnityEngine;

public class FinishButton : MonoBehaviour
{
    [SerializeField] private GameObject _gameOverModal;

    public void OnClick()
    {
        _gameOverModal.SetActive(true);
    }
}