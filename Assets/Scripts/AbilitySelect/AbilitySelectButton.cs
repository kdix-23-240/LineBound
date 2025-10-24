using UnityEngine;

public class AbilitySelectButton : MonoBehaviour
{
    [SerializeField] private int addNum;
    [SerializeField] private MonoBehaviour abilityComponents;
    [SerializeField] private GameObject abilitySelectModal;
    public void OnClick()
    {
        Add();
        Deactivate();
    }

    private void Add()
    {
        if (abilityComponents is IAbility ability)
        {
            ability.Add(addNum);
        }
    }

    private void Deactivate()
    {
        abilitySelectModal.SetActive(false);
        Time.timeScale = 1;
    }

    void OnEnable()
    {
        Time.timeScale = 0;
    }
}