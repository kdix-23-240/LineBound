using UnityEngine;
using UnityEngine.UI;

public class ExpView : MonoBehaviour
{
    [SerializeField] private Text expText;

    public void UpdateExpText(int newExp, int expWall)
    {
        expText.text = $"{newExp} / {expWall}";
    }
}