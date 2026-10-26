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

        // ★ 2026-10-26：武器もスキルも持たない敵（名もなき民・弱い動物など）は、続いている分を最大3体まとめて一度に出す
        //   （以前は1体ずつ。集団というより1体ずつ相手をしている感じだった）。武器・スキル持ちは今までどおり1体ずつ
        //   0章はチュートリアルの段取りがあるので、今までどおり1体ずつ
        List<List<GameObject>> groups = new List<List<GameObject>>();
        foreach (GameObject prefab in spawnList)
        {
            List<GameObject> last = groups.Count > 0 ? groups[groups.Count - 1] : null;
            bool pack = !Chapter0.IsPlaying && IsUnarmed(prefab);
            if (pack && last != null && last.Count < PackSize && IsUnarmed(last[0])) last.Add(prefab);
            else groups.Add(new List<GameObject> { prefab });
        }

        foreach (List<GameObject> group in groups)
        {
            // ★ チュートリアルで止めている間は出さない
            while (TutorialHold.SpawnStopped) yield return null;
            int side = PickSide();   // まとめて出す分は、同じ方向から
            for (int i = 0; i < group.Count; i++)
            {
                SpawnEnemy(group[i], i, group.Count, side);
                onEnemySpawned?.Invoke();
            }
            yield return new WaitForSeconds(
                waveData.spawnInterval);
        }
    }

    const int PackSize = 3;

    static bool IsUnarmed(GameObject prefab) =>
        prefab != null && prefab.GetComponentInChildren<EnemyWeapon>(true) == null
        && prefab.GetComponentInChildren<EnemyMeleeWeapon>(true) == null
        && prefab.GetComponent<EnemySkillController>() == null;

    // ★ 2026-10-26：出てくる所を広げた。上は横に広く（±2.5 → ±4）、3割ほどは左右の画面の外から。0章は今までどおり上だけ
    [Tooltip("左右から出てくる割合（0〜1）")]
    public float sideSpawnRate = 0.3f;
    [Tooltip("上から出る時の横の広さ（片側）")]
    public float topHalfWidth = 4f;

    // 0＝上、-1＝左、1＝右
    int PickSide()
    {
        if (Chapter0.IsPlaying || UnityEngine.Random.value >= sideSpawnRate) return 0;
        return UnityEngine.Random.value < 0.5f ? -1 : 1;
    }

    // index / count：まとめて出す時の何体目か（散らして、重ならないように）
    void SpawnEnemy(GameObject prefab, int index = 0, int count = 1, int side = 0)
    {
        if (prefab == null) return;
        Camera cam = Camera.main;
        CameraAutoZoom zoom = cam != null ? cam.GetComponent<CameraAutoZoom>() : null;
        float aspectScale = cam != null ? CameraAutoZoom.AspectScale(cam) : 1f;
        float baseSize = (zoom != null ? zoom.baseOrthographicSize : 5f) * aspectScale;
        float halfWidth = baseSize * (cam != null ? cam.aspect : 0.5625f);
        float halfW = Chapter0.IsPlaying ? 2.5f : topHalfWidth;

        Vector3 spawnPos;
        if (side == 0)
        {
            float x = UnityEngine.Random.Range(-halfW, halfW);
            if (count > 1)
            {
                float lane = halfW * 2f / count;
                x = -halfW + lane * (index + 0.5f) + UnityEngine.Random.Range(-lane * 0.3f, lane * 0.3f);
            }
            // ★ 縦長の画面ではカメラが上下に広く写すので、広がった分だけ上から出す（画面の中に急に現れないように）
            float y = spawnMargin;
            if (zoom != null)
                y += zoom.baseOrthographicSize * (aspectScale - 1f);
            if (count > 1) y += UnityEngine.Random.Range(0f, 0.8f);   // 横一列にならないよう少しずらす
            spawnPos = new Vector3(x, y, 0);
        }
        else
        {
            // 左右：画面の外から。高さはプレイヤーより上の範囲で散らす
            float x = side * (halfWidth + 1.2f + UnityEngine.Random.Range(0f, 0.6f));
            float y = UnityEngine.Random.Range(0f, baseSize * 0.7f);
            if (count > 1) y += (index - (count - 1) * 0.5f) * 1.1f;
            spawnPos = new Vector3(x, y, 0);
        }
        Instantiate(prefab, spawnPos, Quaternion.identity);
    }
}