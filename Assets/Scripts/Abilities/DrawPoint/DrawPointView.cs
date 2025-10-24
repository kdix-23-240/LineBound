using UnityEngine;
using UnityEngine.UI;

public class DrawPointView : MonoBehaviour
{
    [SerializeField] private Text drawPointText;

    public void UpdateDrawPoint(float newDrawPoint)
    {
        // 少数第一まで表示
        drawPointText.text = $"{newDrawPoint:F1}";
    }
}