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
        DismissReinforcements();
        StartCoroutine(SpawnLoop(waveData, onEnemySpawned));
        if (waveData.reinforcements != null && waveData.reinforcements.Exists(p => p != null))
            StartCoroutine(ReinforceLoop(waveData));
    }

    // ━━━ 増援（2026-10-28）━━━
    //   Wave の間、一定の間隔で弱い敵を出し続ける。同時にいられる数まで。
    //   呼ばれた敵と同じ扱い（Wave の撃破数・奪取・お金に数えない）
    readonly List<GameObject> reinforced = new List<GameObject>();

    IEnumerator ReinforceLoop(WaveData wave)
    {
        yield return new WaitForSeconds(Mathf.Max(0f, wave.reinforceDelay));
        while (true)
        {
            while (TutorialHold.SpawnStopped || PlayerController.Downed) yield return null;
            reinforced.RemoveAll(g => g == null);
            if (reinforced.Count < Mathf.Max(1, wave.reinforceMax))
            {
                GameObject prefab = wave.reinforcements[UnityEngine.Random.Range(0, wave.reinforcements.Count)];
                GameObject obj = SpawnEnemy(prefab);
                if (obj != null)
                {
                    EnemyController e = obj.GetComponent<EnemyController>();
                    if (e != null) { e.isSummoned = true; e.goldDrop = 0; }
                    reinforced.Add(obj);
                }
            }
            yield return new WaitForSeconds(Mathf.Max(1f, wave.reinforceInterval));
        }
    }

    // Wave が終わったら増援を止め、残っている増援は消す（倒した扱いにはしない）
    public void StopReinforcements()
    {
        StopAllCoroutines();
        DismissReinforcements();
    }

    void DismissReinforcements()
    {
        foreach (GameObject g in reinforced)
        {
            if (g == null) continue;
            HitEffectManager.PlayKillEffect(g.transform.position);
            Destroy(g);
        }
        reinforced.Clear();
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
            for (int i = 0; i < group.Count; i++)
            {
                SpawnEnemy(group[i], i, group.Count);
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

    // index / count：まとめて出す時の何体目か（横に散らして、重ならないように）
    GameObject SpawnEnemy(GameObject prefab, int index = 0, int count = 1)
    {
        if (prefab == null) return null;

        float x = UnityEngine.Random.Range(-2.5f, 2.5f);
        if (count > 1)
        {
            float lane = 5f / count;
            x = -2.5f + lane * (index + 0.5f) + UnityEngine.Random.Range(-lane * 0.3f, lane * 0.3f);
        }
        // ★ 縦長の画面ではカメラが上下に広く写すので、広がった分だけ上から出す（画面の中に急に現れないように）
        float y = spawnMargin;
        CameraAutoZoom zoom = Camera.main != null ? Camera.main.GetComponent<CameraAutoZoom>() : null;
        if (zoom != null)
            y += zoom.baseOrthographicSize * (CameraAutoZoom.AspectScale(Camera.main) - 1f);

        if (count > 1) y += UnityEngine.Random.Range(0f, 0.8f);   // 横一列にならないよう少しずらす
        Vector3 spawnPos = new Vector3(x, y, 0);
        return Instantiate(prefab, spawnPos, Quaternion.identity);
    }
}