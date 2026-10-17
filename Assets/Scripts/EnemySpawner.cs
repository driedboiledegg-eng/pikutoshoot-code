using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

public class EnemySpawner : MonoBehaviour
{
    [Tooltip("画面のどのくらい外から出すか")]
    public float spawnMargin = 6f;

    // Wave開始（StageScrollManagerから呼ばれる）
    public void StartWaveSpawn(
        WaveData waveData,
        Action onEnemySpawned)
    {
        StopAllCoroutines();
        StartCoroutine(SpawnLoop(waveData, onEnemySpawned));
    }

    IEnumerator SpawnLoop(
        WaveData waveData,
        Action onEnemySpawned)
    {
        // 敵のリストを順番通りに並べる
        // 例：EnemyA×3, EnemyB×2 → [A,A,A,B,B]
        List<GameObject> spawnList = new List<GameObject>();

        foreach (EnemySpawnEntry entry in waveData.enemyEntries)
        {
            if (entry.enemyPrefab == null) continue;
            for (int i = 0; i < entry.count; i++)
                spawnList.Add(entry.enemyPrefab);
        }

        // リスト順に出現させる
        foreach (GameObject prefab in spawnList)
        {
            // ★ チュートリアルで止めている間は出さない
            while (TutorialHold.SpawnStopped) yield return null;
            SpawnEnemy(prefab);
            onEnemySpawned?.Invoke();
            yield return new WaitForSeconds(
                waveData.spawnInterval);
        }
    }

    void SpawnEnemy(GameObject prefab)
    {
        if (prefab == null) return;

        float x = UnityEngine.Random.Range(-2.5f, 2.5f);
        // ★ 縦長の画面ではカメラが上下に広く写すので、広がった分だけ上から出す（画面の中に急に現れないように）
        float y = spawnMargin;
        CameraAutoZoom zoom = Camera.main != null ? Camera.main.GetComponent<CameraAutoZoom>() : null;
        if (zoom != null)
            y += zoom.baseOrthographicSize * (CameraAutoZoom.AspectScale(Camera.main) - 1f);

        Vector3 spawnPos = new Vector3(x, y, 0);
        Instantiate(prefab, spawnPos, Quaternion.identity);
    }
}