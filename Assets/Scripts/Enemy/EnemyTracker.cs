using System;
using System.Collections.Generic;
using System.Linq;
using R3;
using R3.Triggers;
using UnityEngine;

public class EnemyTracker
{
    private static Dictionary<EnemyController, Vector2Int> ActiveEnemyLocations = new();
    // Subscriptionを解除するための辞書
    private static Dictionary<EnemyController, IDisposable> EnemyDisposables = new();
    
    public static Dictionary<EnemyController, Vector2Int>.ValueCollection GetAllActiveEnemyPositions()
    {
        return ActiveEnemyLocations.Values;
    }
    
    public static Dictionary<EnemyController, Vector2Int> GetAllActiveEnemies()
    {
        return ActiveEnemyLocations;
    }
    
    public static int GetActiveEnemyCount()
    {
        return ActiveEnemyLocations.Count;
    }
    
    public static void RegisterEnemy(EnemyController enemy)
    {
        if (!ActiveEnemyLocations.ContainsKey(enemy))
        {
            ActiveEnemyLocations[enemy] = enemy.NowGridPosition.Value;
            var disposable = enemy.NowGridPosition.Subscribe(pos => ActiveEnemyLocations[enemy] = pos);
            EnemyDisposables[enemy] = disposable;
        }
    }
    
    public static void UnregisterEnemy(EnemyController enemy)
    {
        if (ActiveEnemyLocations.ContainsKey(enemy))
        {
            ActiveEnemyLocations.Remove(enemy);
        }
        
        if (EnemyDisposables.ContainsKey(enemy))
        {
            EnemyDisposables[enemy].Dispose();
            EnemyDisposables.Remove(enemy);
        }
    }
}