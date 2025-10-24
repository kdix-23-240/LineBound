using UnityEngine;

public class AddButton : MonoBehaviour
{
    [SerializeField] private int addNum;
    [SerializeField] private MonoBehaviour abilityComponents;
    public void OnClick()
    {
        Add();
    }

    private void Add()
    {
        if (abilityComponents is IAbility ability)
        {
            ability.Add(addNum);
        }
    }
}