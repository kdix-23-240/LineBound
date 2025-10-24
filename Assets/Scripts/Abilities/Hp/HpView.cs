using UnityEngine;
using UnityEngine.UI;
using R3;

public class HpView : MonoBehaviour
{
    [SerializeField] private Text hpText;

    public void UpdateHp(float newHp, float hpMax)
    {
        hpText.text = $"{newHp:F1} / {hpMax:F1}";
    }
}