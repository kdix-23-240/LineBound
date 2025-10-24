using UnityEngine;

public class ResetButton : MonoBehaviour
{
    [Header("IAbilityの実装クラス")]
    [SerializeField] private MonoBehaviour[] abilityComponents;
    
    public void OnClick()
    {
        ResetAllAbilities();
    }

    private void ResetAllAbilities()
    {
        foreach (var component in abilityComponents)
        {
            if (component is IAbility ability)
            {
                ability.Reset();
            }
        }
    }
}