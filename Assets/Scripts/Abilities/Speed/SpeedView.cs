using UnityEngine;
using UnityEngine.UI;

public class SpeedView : MonoBehaviour
{
    [SerializeField] private Text speedText;

    public void UpdateSpeed(float speed)
    {
        speedText.text = $"{speed:F1}";
    }
}