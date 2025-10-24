using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// プレイヤーの初期能力値データを格納するScriptableObject
/// 各Abilityクラスで使用する
/// </summary>

[CreateAssetMenu(menuName = "Game_Data")]
public class GameData : ScriptableObject
{
    public int GameTimeLimit = 120; // ゲームの制限時間（秒）
    public float AddSpeedRate = 1.1f; // スピードの増加率
    public float AddHpRate = 1.3f; // 体力の増加率
    public float AddDrawPointRate = 1.2f; // ドローポイントの増加率
    public float HealRate = 0.2f; // 回復率
}