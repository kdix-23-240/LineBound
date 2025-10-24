using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 能力向上時の速度増加量データを格納するScriptableObject
/// SpeedUpクラスでデータを使用する
/// </summary>

[CreateAssetMenu(menuName = "SpeedUp_Data")]
public class SpeedUpData : ScriptableObject
{
    public int[] SpeedUpList;
}