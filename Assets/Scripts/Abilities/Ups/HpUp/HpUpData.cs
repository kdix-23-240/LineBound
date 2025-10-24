using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 能力向上時のHP増加量データを格納するScriptableObject
/// HpUpクラスでデータを使用する
/// </summary>
[CreateAssetMenu(menuName = "HpUp_Data")]
public class HpUpData : ScriptableObject
{
    public int[] HpUpList;
}