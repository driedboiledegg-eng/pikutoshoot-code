using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class StageScrollManager : MonoBehaviour
{
    [Header("=== ウェーブリスト ===")]
    public List<WaveData> waves = new List<WaveData>();

    [Header("=== デバッグ表示 ===")]
    public bool showDebugInfo = true;

    // 現在の状態
    private int currentWaveIndex = 0;
    private float currentScrollSpeed = 0f;
    private bool isFastForwarding = false;
    private bool stageFinished = false;

    // 敵の管理
    private int enemiesSpawned = 0;
    private int enemiesDefeated = 0;
    private bool allEnemiesSpawned = false;

    // EnemySpawnerへの参照
    private EnemySpawner enemySpawner;

    // ★ 2026-10-30 勝利条件（WaveData.goal）
    float surviveTimer;
    int objectivesTotal, objectivesBroken;
    bool goalReached;
    public WaveData CurrentWave => waves.Count > 0 && currentWaveIndex < waves.Count ? waves[currentWaveIndex] : null;
    public float SurviveLeft => CurrentWave != null ? Mathf.Max(0f, (CurrentWave.goal == WaveGoal.TimeLimit ? CurrentWave.timeLimitSeconds : CurrentWave.surviveSeconds) - surviveTimer) : 0f;
    public int ObjectivesTotal => objectivesTotal;
    public int ObjectivesBroken => objectivesBroken;
    public bool IsFastForwarding => isFastForwarding;

    // 外から読めるプロパティ
    public float CurrentScrollSpeed => currentScrollSpeed;
    public int CurrentWaveIndex => currentWaveIndex;
    public bool StageFinished => stageFinished;

    void Start()
    {
        enemySpawner = FindObjectOfType<EnemySpawner>();

        // ★ ステージのBGMを再生する
        if (AudioManager.Instance != null &&
            GameManager.Instance != null &&
            GameManager.Instance.currentStageData != null)
        {
            AudioClip bgm =
                GameManager.Instance
                    .currentStageData.battleBGM;

            // ★ 2026-10-26：名前の音（章ごと → 共通）があればそれ。無ければステージに設定してある物
            // ★ 2026-11-09：ステージ専用 → 章 → 共通の順（Sound.BattleBgmNames）
            Sound.PlayBattleBgm(bgm);
        }

        // ★ GameManagerから選択中ステージのWaveデータを取得
        if (GameManager.Instance != null &&
            GameManager.Instance.currentStageData != null)
        {
            StageData stage =
                GameManager.Instance.currentStageData;

            if (stage.waves.Count > 0)
            {
                waves = stage.waves;
                Debug.Log($"ステージ「{stage.stageName}」" +
                          $"Wave読み込み完了：{waves.Count}Wave");
            }

            // ★ ステージの背景・装飾を反映する
            ApplyStageVisuals(stage);
        }

        if (waves.Count > 0)
            StartWave(0);

        // ★ 0章のステージなら、チュートリアルの進行役を置く
        Chapter0Tutorial.StartIfNeeded();
        GateLesson.StartIfNeeded();   // ★ 2026-12-27 1 章 4 面：敵の大技を止める

        // ★ 2026-10-29 ステージごとの記録（挑戦した回数・時間）
        if (GameManager.Instance != null) StageStats.OnStart(GameManager.Instance.currentStageData);
        DefeatRecord.Begin(this);   // ★ 2026-11-19 やられた敵の記録（負けた画面）
        BattleRecord.Begin();       // ★ 2026-12-01 戦いの記録（ユニークの実績）
    }

    // ステージごとの背景・装飾設定を反映する
    void ApplyStageVisuals(StageData stage)
    {
        Debug.Log("ApplyStageVisuals呼ばれた！ ステージ="
            + stage.stageName
            + " 背景画像="
            + (stage.groundBackgroundSprite != null
                ? stage.groundBackgroundSprite.name
                : "未設定"));

        // 地面背景の差し替え（MidLayerのBG1/BG2）
        if (stage.groundBackgroundSprite != null)
        {
            SpriteRenderer[] midLayerRenderers =
                GameObject.FindObjectsOfType<SpriteRenderer>();

            int count = 0;
            foreach (SpriteRenderer sr in midLayerRenderers)
            {
                // MidLayerの子（BG1, BG2）だけ差し替える
                if (sr.transform.parent != null &&
                    sr.transform.parent.name == "MidLayer")
                {
                    sr.sprite = stage.groundBackgroundSprite;
                    count++;
                }
            }

            Debug.Log("背景画像を差し替えた数：" + count);
        }

        // 側面装飾レイヤーのセットアップ
        SideDecorationLayer decoLayer =
            FindObjectOfType<SideDecorationLayer>();

        if (decoLayer != null)
        {
            decoLayer.Setup(
                stage.sideDecorationSprite,
                stage.sideDecorationSpeedMultiplier,
                this);
        }
    }

    void Update()
    {
        if (stageFinished || isFastForwarding) return;
        if (waves.Count == 0) return;

        WaveData current = waves[currentWaveIndex];
        UpdateScrollSpeed(current);
        CheckWaveClear();
    }

    void UpdateScrollSpeed(WaveData wave)
    {
        // ★ チュートリアルで止めている間は流さない
        if (TutorialHold.ScrollStopped || StageScenery.AtLast)   // ★ 2026-12-26 終わりの 1 枚（0 章 3 面の岸）に着いたら、もう進まない
        {
            currentScrollSpeed = 0f;
            return;
        }

        // ★ 壊す Wave は、置物が画面の外へ流れていかないよう止める
        if (wave.goal == WaveGoal.Destroy && objectivesTotal > 0)
        {
            currentScrollSpeed = 0f;
            return;
        }

        switch (wave.scrollMode)
        {
            case ScrollMode.Constant:
                currentScrollSpeed = wave.scrollSpeed;
                break;
            case ScrollMode.Stopped:
                currentScrollSpeed = 0f;
                break;
            default:
                currentScrollSpeed = wave.scrollSpeed;
                break;
        }
    }

    // Wave開始
    // ★ 2026-10-26：ボス・中ボスが出る Wave か（ボス・章のボス、または体力の大きい中ボス：門番・村長・魔物使い）
    static bool IsBossWave(WaveData wave)
    {
        foreach (EnemySpawnEntry e in wave.enemyEntries)
        {
            EnemyController ec = e.enemyPrefab != null ? e.enemyPrefab.GetComponent<EnemyController>() : null;
            if (ec == null || ec.profile == null) continue;
            EnemyClass c = ec.profile.enemyClass;
            if (Threat.IsBoss(c)) return true;   // ★ 2026-12-25 S・A・SSS だけ（前は B で HP 200 以上も。中ボスは A になった）
        }
        return false;
    }

    void StartWave(int index)
    {
        // ★ 最終WaveになったらBGMを切り替える
        if (AudioManager.Instance != null &&
            GameManager.Instance != null &&
            GameManager.Instance.currentStageData != null)
        {
            StageData stage =
                GameManager.Instance.currentStageData;

            bool isFinalWave =
            index == waves.Count - 1;

            // ★ 2026-10-26：ボス・中ボスの Wave（特別な Wave）は bgm_boss があればそれ
            WaveData startWave = index < waves.Count ? waves[index] : null;
            // ★ 2026-11-09：今の曲に重ねる音（<曲>_boss）があれば上げて重厚にする。無ければ bgm_boss に切り替える（Sound.StartBossBgm）
            if (startWave != null && (startWave.isSpecialWave || IsBossWave(startWave)) && Sound.StartBossBgm())
            {
            }
            else if (isFinalWave &&
                stage.finalWaveBGM != null)
            {
                // 最終Wave用BGMに切り替え
                AudioManager.Instance.PlayBGM(
                    stage.finalWaveBGM);
                Debug.Log("🎵 最終Wave BGMに切り替え！");
            }
        }
        // ★ 2026-11-09：ボス・中ボスの Wave は、旗が降りてくる時にボスの登場の音（無ければふつうの Wave の音）
        bool bossWaveSound = index < waves.Count && (waves[index].isSpecialWave || IsBossWave(waves[index]));
        if (bossWaveSound) Sound.PlayFirst(Sound.BossAppear, Sound.WaveStart);
        else Sound.Play(Sound.WaveStart);
        currentWaveIndex = index;
        enemiesSpawned   = 0;
        enemiesDefeated  = 0;
        extraEnemies     = 0;
        allEnemiesSpawned = false;

        WaveData wave = waves[index];

        if (showDebugInfo)
            Debug.Log($"=== Wave開始：{wave.waveName} " +
                      $"（敵{wave.GetTotalEnemyCount()}体）===");

        // ★ 2026-10-30 勝利条件
        surviveTimer = 0f;
        goalReached = false;
        SpawnObjectives(wave);

        // ★ WaveData丸ごと渡す
        bool loop = wave.goal == WaveGoal.Survive || (wave.goal == WaveGoal.Destroy && wave.spawnUntilGoal);
        if (enemySpawner != null)
            enemySpawner.StartWaveSpawn(wave, OnEnemySpawned, loop);
        WaveGoalHUD.Show(this);
    }

    // ━━━ 勝利条件（2026-10-30）━━━
    void SpawnObjectives(WaveData wave)
    {
        ObjectiveTarget.OnBroken -= OnObjectiveBroken;
        objectivesTotal = 0;
        objectivesBroken = 0;
        if (wave.goal != WaveGoal.Destroy && wave.goal != WaveGoal.TimeLimit) return;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        Vector3 origin = player != null ? player.transform.position : Vector3.zero;
        origin.z = 0f;
        int i = 0;
        foreach (WaveObjective o in wave.objectives)
            if (ObjectiveTarget.Spawn(o, origin + (Vector3)o.position, i) != null) { i++; objectivesTotal++; }
        if (objectivesTotal > 0) ObjectiveTarget.OnBroken += OnObjectiveBroken;
    }

    void OnObjectiveBroken(ObjectiveTarget t)
    {
        objectivesBroken++;
        WaveGoalHUD.Pulse();
        // ★ 2026-11-02 時間内に倒す：置物（瓦礫）を壊すと時間が延びる
        WaveData w = currentWaveIndex >= 0 && currentWaveIndex < waves.Count ? waves[currentWaveIndex] : null;
        if (w != null && w.goal == WaveGoal.TimeLimit) surviveTimer = Mathf.Max(0f, surviveTimer - w.timeExtendPerObjective);
    }

    void OnDestroy() => ObjectiveTarget.OnBroken -= OnObjectiveBroken;

    // Wave の勝利条件の文（始まりの演出と画面の上に出す）
    public string GoalText(int index)
    {
        if (index < 0 || index >= waves.Count) return "";
        WaveData w = waves[index];
        if (!string.IsNullOrEmpty(w.goalTextOverride)) return w.goalTextOverride;
        switch (w.goal)
        {
            case WaveGoal.Survive:
                return $"{Mathf.RoundToInt(w.surviveSeconds)}秒間 生き残れ";
            case WaveGoal.TimeLimit:
                return $"{(string.IsNullOrEmpty(w.goalTargetName) ? "敵" : w.goalTargetName)}を{Mathf.RoundToInt(w.timeLimitSeconds)}秒以内に倒せ";
            case WaveGoal.Destroy:
            {
                int n = 0;
                foreach (WaveObjective o in w.objectives) if (o != null && o.sprite != null) n++;
                string name = string.IsNullOrEmpty(w.goalTargetName) ? "標的" : w.goalTargetName;
                if (n <= 1) return $"{name}を破壊せよ";
                return $"{name}を{n}{(n <= 9 ? "つ" : "個")}破壊せよ";
            }
            default:
                string boss = BossName(w);
                return boss != null ? $"{boss}を討て" : "敵を殲滅せよ";
        }
    }

    static string BossName(WaveData wave)
    {
        if (!IsBossWave(wave)) return null;
        foreach (EnemySpawnEntry e in wave.enemyEntries)
        {
            EnemyController ec = e.enemyPrefab != null ? e.enemyPrefab.GetComponent<EnemyController>() : null;
            if (ec == null || ec.profile == null) continue;
            EnemyClass c = ec.profile.enemyClass;
            if (Threat.IsBoss(c))   // ★ 2026-12-25 S・A・SSS だけ
                return string.IsNullOrEmpty(ec.profile.jobName) ? null : ec.profile.jobName;
        }
        return null;
    }

    // 敵が1体出現するたびに呼ばれる
    void OnEnemySpawned()
    {
        enemiesSpawned++;
        WaveData current = waves[currentWaveIndex];

        // ★ GetTotalEnemyCount()で合計数を取得
        if (enemiesSpawned >= current.GetTotalEnemyCount())
            allEnemiesSpawned = true;
    }

    // ★ 2026-12-26 この Wave に、一覧のほかの敵を足した（0 章①：囲む敵の補充）。足した分も倒すまで Wave は終わらない
    int extraEnemies;
    public void AddEnemies(int count) => extraEnemies += count;

    // 敵が倒されたら呼ぶ（EnemyControllerから呼ばれる）
    public void OnEnemyDefeated()
    {
        enemiesDefeated++;

        if (showDebugInfo)
            Debug.Log($"撃破数：{enemiesDefeated}/" +
                $"{waves[currentWaveIndex].GetTotalEnemyCount()}");
    }

    // Waveクリア確認
    void CheckWaveClear()
    {
        if (goalReached) return;
        WaveData w = waves[currentWaveIndex];
        if (w.goal == WaveGoal.Survive)
        {
            if (!TutorialHold.SpawnStopped && !PlayerController.Downed) surviveTimer += Time.deltaTime;
            if (surviveTimer >= w.surviveSeconds) ReachGoal(w);
            return;
        }
        if (w.goal == WaveGoal.Destroy && objectivesTotal > 0)
        {
            if (objectivesBroken >= objectivesTotal) ReachGoal(w);
            return;
        }
        // ★ 2026-11-02 時間内に倒す：時間が過ぎたら負け（土星の自爆）
        if (w.goal == WaveGoal.TimeLimit)
        {
            if (!TutorialHold.SpawnStopped && !PlayerController.Downed) surviveTimer += Time.deltaTime;
            if (surviveTimer >= w.timeLimitSeconds && PlayerController.Current != null)
            {
                CameraShake.Shake(0.3f, 0.6f);
                PlayerController.Current.ForceDown();
                return;
            }
        }

        if (!allEnemiesSpawned) return;

        // ★ GetTotalEnemyCount()で合計数を取得
        if (enemiesDefeated >=
            waves[currentWaveIndex].GetTotalEnemyCount() + extraEnemies)
            OnWaveEnd(waves[currentWaveIndex]);
    }

    // 「生き残れ」「壊せ」を満たした：残っている敵を消して、「達成」の判子を押してから次へ
    void ReachGoal(WaveData wave)
    {
        if (PlayerController.Downed) return;
        goalReached = true;
        ObjectiveTarget.OnBroken -= OnObjectiveBroken;
        if (enemySpawner != null) enemySpawner.DismissWaveEnemies();
        WaveGoalHUD.Complete();
        StartCoroutine(AfterGoal(wave));
    }

    IEnumerator AfterGoal(WaveData wave)
    {
        currentScrollSpeed = 0f;
        isFastForwarding = true;   // 判子の間は Update を止める
        yield return new WaitForSeconds(0.9f);
        isFastForwarding = false;
        OnWaveEnd(wave);
    }

    void OnWaveEnd(WaveData wave)
    {
        if (PlayerController.Downed) return;   // ★ 2026-10-28：ゲームオーバーの後は、次の波にもクリアにも進まない
        if (showDebugInfo)
            Debug.Log($"=== Wave終了：{wave.waveName} ===");
        if (enemySpawner != null) enemySpawner.StopReinforcements();   // ★ 2026-10-28 増援を止めて消す

        int nextIndex = currentWaveIndex + 1;

        WaveGoalHUD.Hide();
        if (nextIndex < waves.Count)
        {
            StartCoroutine(
                FastForwardThenNextWave(wave, nextIndex));
        }
        else
        {
            currentScrollSpeed = 0f;
            stageFinished = true;
            Debug.Log("=== ステージクリア！ ===");

            if (ResultManager.Instance != null)
                ResultManager.Instance.ShowClearResult();
        }
    }

    IEnumerator FastForwardThenNextWave(
        WaveData wave, int nextIndex)
    {
        isFastForwarding = true;
        currentScrollSpeed = wave.fastForwardSpeed;

        // ★ 2026-12-26 終わりの 1 枚がある面：最後の波の前は、そこまで一気に進んで、ゆっくり止まる
        if (nextIndex == waves.Count - 1 && StageScenery.HasLast)
        {
            StageScenery.PlaceLast();
            GroundTileGenerator tiles = FindObjectOfType<GroundTileGenerator>();
            float rate = tiles != null ? Mathf.Max(0.05f, tiles.speedMultiplier) : 1f;   // 地面は、流れる速さのこの倍率で動く
            float fast = StageScenery.ToLast / 1.5f;
            for (float t = 0f; !StageScenery.AtLast && t < 6f; t += Time.deltaTime)
            {
                currentScrollSpeed = Mathf.Clamp(StageScenery.ToLast * 3.2f, 0.7f, fast) / rate;
                yield return null;
            }
            currentScrollSpeed = 0f;
            isFastForwarding = false;
            StartWave(nextIndex);
            yield break;
        }

        float moved = 0f;
        while (moved < wave.fastForwardDistance)
        {
            moved += wave.fastForwardSpeed * Time.deltaTime;
            yield return null;
        }

        isFastForwarding = false;
        StartWave(nextIndex);
    }

    public void ForceNextWave()
    {
        StopAllCoroutines();
        OnWaveEnd(waves[currentWaveIndex]);
    }
}