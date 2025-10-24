using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// プレイヤーの初期能力値データを格納するScriptableObject
/// 各Abilityクラスで使用する
/// </summary>

[CreateAssetMenu(menuName = "Level_Data")]
public class LevelData : ScriptableObject
{
    public int AbilitySelectIntervalLevel = 3; // 能力選択のインターバルレベル
}