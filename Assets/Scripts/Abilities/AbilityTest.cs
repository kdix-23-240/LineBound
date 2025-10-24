using UnityEngine;

public class AbilityTest : MonoBehaviour
{
    private SpeedUp _speedUp;
    [SerializeField] private SpeedUpData _speedUpData;
    private DrawPointUp _drawPointUp;
    [SerializeField] private DrawPointUpData _drawPointUpData;
    private HpUp _hpUp;
    [SerializeField] private HpUpData _hpUpData;

    void Awake()
    {
        _speedUp = new SpeedUp(_speedUpData);
        _drawPointUp = new DrawPointUp(_drawPointUpData);
        _hpUp = new HpUp(_hpUpData);
    }

    void Start()
    {
        Debug.Log("=== Ability Test ===");
        for (int i = 0; i < _speedUp.SpeedUpList.Length; i++)
        {
            Debug.Log($"SpeedUpList[{i}] = {_speedUp.SpeedUpList[i]}");
        }
        Debug.Log("-----");
        for (int i = 0; i < _drawPointUp.DrawPointUpList.Length; i++)
        {
            Debug.Log($"DrawPointUpList[{i}] = {_drawPointUp.DrawPointUpList[i]}");
        }
        Debug.Log("-----");
        for (int i = 0; i < _hpUp.HpUpList.Length; i++)
        {
            Debug.Log($"HpUpList[{i}] = {_hpUp.HpUpList[i]}");
        }
    }
}