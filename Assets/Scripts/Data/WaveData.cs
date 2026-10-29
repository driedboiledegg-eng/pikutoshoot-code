using UnityEngine;
using System.Collections.Generic;

// 1種類の敵の出現設定
[System.Serializable]
public class EnemySpawnEntry
{
    [Tooltip("出現する敵のPrefab")]
    public GameObject enemyPrefab;

    [Tooltip("この敵の出現数")]
    public int count = 3;
}

[System.Serializable]
public class WaveData
{
    [Header("このウェーブの名前（メモ用）")]
    public string waveName = "Wave1";

    [Header("=== 出現する敵 ===")]
    [Tooltip("敵の種類と数を設定する")]
    public List<EnemySpawnEntry> enemyEntries =
        new List<EnemySpawnEntry>();

    // ★ 2026-10-28：増援。この Wave の間、ここの敵が一定の間隔で出続ける（ボスとの1対1にしないため）。
    //   増援は Wave の撃破数・奪取・お金に数えず、Wave が終わると消える
    [Header("=== 増援（Wave の間、出続ける） ===")]
    [Tooltip("増援の敵（この中から毎回1体を選ぶ）。空なら増援なし")]
    public List<GameObject> reinforcements = new List<GameObject>();
    [Tooltip("増援が出る間隔（秒）")]
    public float reinforceInterval = 7f;
    [Tooltip("増援が同時にいられる数")]
    public int reinforceMax = 3;
    [Tooltip("Wave が始まってから最初の増援までの秒数")]
    public float reinforceDelay = 6f;

    [Header("敵の出現間隔（秒）")]
    public float spawnInterval = 2f;

    [Header("スクロールの種類")]
    public ScrollMode scrollMode = ScrollMode.Constant;

    [Header("スクロール速度")]
    public float scrollSpeed = 0.5f;

    [Header("ウェーブ終了後に一気に進む距離")]
    public float fastForwardDistance = 5f;

    [Header("一気に進む速度")]
    public float fastForwardSpeed = 20f;

    [Header("=== Wave開始演出 ===")]
    [Tooltip("ONにすると特別な演出になる（ボスWave等）")]
    public bool isSpecialWave = false;

    [Tooltip("特別演出時に表示する文字\n" +
             "未設定の場合は通常のWave番号を表示")]
    public string specialWaveText = "";

    [Tooltip("特別演出時の文字色")]
    public Color specialWaveColor = Color.red;

    // 全敵の合計数を返す
    public int GetTotalEnemyCount()
    {
        int total = 0;
        foreach (EnemySpawnEntry entry in enemyEntries)
            total += entry.count;
        return total;
    }
}

public enum ScrollMode
{
    Constant,
    Stopped,
    FastForward,
    Custom
}