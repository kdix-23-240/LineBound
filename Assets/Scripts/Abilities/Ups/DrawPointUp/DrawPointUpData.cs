using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 能力向上時のドローポイント増加量データを格納するScriptableObject
/// DrawPointUpクラスでデータを使用する
/// </summary>
[CreateAssetMenu(menuName = "DrawPointUp_Data")]
public class DrawPointUpData : ScriptableObject
{
    public int[] DrawPointUpList;
}