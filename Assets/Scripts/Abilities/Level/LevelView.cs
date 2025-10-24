using UnityEngine;
using UnityEngine.UI;

partial class LevelView : MonoBehaviour
{
    [SerializeField] private Text _levelText;
    [SerializeField] private GameObject _abilitySelectModal;
    [SerializeField] private LevelData _levelData;

    public void UpdateLevel(int newLevel)
    {
        _levelText.text = $"{newLevel}";
        if (newLevel % _levelData.AbilitySelectIntervalLevel == 0 && newLevel != 1)
        {
            _abilitySelectModal.SetActive(true);
        }
    }
}