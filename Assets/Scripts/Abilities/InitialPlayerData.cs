using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// プレイヤーの初期能力値データを格納するScriptableObject
/// 各Abilityクラスで使用する
/// </summary>

[CreateAssetMenu(menuName = "Initial_Ability_Data")]
public class InitialAbilityData : ScriptableObject
{
    public int InitialSpeed;
    public int InitialHp;
    public int InitialDrawPoint;
}