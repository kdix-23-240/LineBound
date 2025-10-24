using UnityEngine;

public class DecreaseButton : MonoBehaviour
{
    [SerializeField] private int decreaseNum;
    [SerializeField] private MonoBehaviour abilityComponents;

    public void OnClick()
    {
        Decrease();
    }

    private void Decrease()
    {
        if (abilityComponents is IAbility ability)
        {
            ability.Decrease(decreaseNum);
        }
    }
}