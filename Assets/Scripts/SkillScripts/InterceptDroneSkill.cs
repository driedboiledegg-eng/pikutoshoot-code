using UnityEngine;

// 迎撃ドローンスキル本体
// ボタンを押すと左右に2体のドローンを召喚する
public class InterceptDroneSkill : SkillBase
{
    [Header("=== 迎撃ドローン設定 ===")]
    [Tooltip("ドローンのPrefab\n" +
             "（DroneControllerスクリプトを付けたもの）")]
    public GameObject dronePrefab;

    [Tooltip("プレイヤーから左右に何mの位置に展開するか\n" +
             "デフォルト：2.0")]
    public float deployDistance = 2.0f;

    [Tooltip("展開するスピード（大きいほど素早く広がる）\n" +
             "デフォルト：10")]
    public float deploySpeed = 10f;

    [Tooltip("展開後、上へ浮かぶスピード\n" +
             "デフォルト：0.5")]
    public float floatSpeed = 0.5f;

    [Tooltip("ドローン1体の最大HP\n" +
             "デフォルト：100")]
    public float droneMaxHP = 100f;

    [Tooltip("秒間HP自然減少率（0.2 = 秒間20%減）\n" +
             "デフォルト：0.2")]
    public float hpDecayRate = 0.2f;

    [Tooltip("攻撃範囲の半径\n" +
             "デフォルト：2.5")]
    public float attackRange = 2.5f;

    [Tooltip("攻撃間隔（秒）\n" +
             "デフォルト：0.8")]
    public float attackCooldown = 0.8f;

    [Header("=== 召喚演出：魔法陣 ===")]
    [Tooltip("召喚時に使う魔法陣のスプライト")]
    public Sprite magicCircleSprite;

    [Tooltip("魔法陣の色（シアン〜青系、ドローンらしい機械的な色）")]
    public Color magicCircleColor = new Color(0.3f, 0.9f, 1f, 0.85f);

    [Tooltip("魔法陣を何枚重ねるか")]
    public int magicCircleLayerCount = 2;

    [Tooltip("プレイヤー中心の魔法陣の直径")]
    public float magicCircleOuterSize = 1.6f;

    [Tooltip("内側にいくほどサイズをどれくらい小さくするか")]
    public float magicCircleLayerScaleStep = 0.7f;

    [Tooltip("魔法陣の回転速度（度/秒）。1枚ごとに逆回転させる")]
    public float magicCircleRotateSpeed = 150f;

    [Tooltip("ドローンが出現する位置に出す、小さめの魔法陣の直径")]
    public float droneSpawnCircleSize = 1f;

    // ★ 準備時間の開始時に呼ばれる（prepareDuration > 0のときだけ）
    // 光が集まって魔法陣が拡大・回転しながらフェードインする演出
    protected override void OnPrepareStart()
    {
        if (magicCircleSprite == null) return;

        Vector3 pos = player != null ? player.transform.position : transform.position;

        for (int i = 0; i < Mathf.Max(1, magicCircleLayerCount); i++)
        {
            float layerSize =
                magicCircleOuterSize * Mathf.Pow(magicCircleLayerScaleStep, i);
            float layerRotateSpeed =
                magicCircleRotateSpeed * (i % 2 == 0 ? 1f : -1f);

            MagicCircleEffectManager.Spawn(
                magicCircleSprite,
                pos,
                new Vector2(layerSize, layerSize),
                rotateAngle: 0f,
                rotateSpeed: layerRotateSpeed,
                color: magicCircleColor,
                growDuration: prepareDuration,
                holdDuration: 0f,
                fadeOutDuration: 0.15f,
                sortingOrder: 4 + i);
        }
    }

    // 展開先1体分に、召喚バーストの魔法陣を出す
    void PlayDroneSpawnBurst(Vector3 pos)
    {
        if (magicCircleSprite == null) return;

        MagicCircleEffectManager.Spawn(
            magicCircleSprite,
            pos,
            new Vector2(droneSpawnCircleSize, droneSpawnCircleSize),
            rotateAngle: 0f,
            rotateSpeed: magicCircleRotateSpeed * 1.5f,
            color: magicCircleColor,
            growDuration: 0.15f,
            holdDuration: 0f,
            fadeOutDuration: 0.25f,
            sortingOrder: 8);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ボタンを押したときに呼ばれる処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    protected override void OnActivate()
    {
        if (dronePrefab == null)
        {
            Debug.Log("🤖 迎撃ドローン：Prefabが設定されていません！");
            return;
        }

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        // ① ダメージを計算する（Lv1〜5に対応）
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        float damage      = 30f;  // デフォルト値
        float rangeVal    = attackRange;
        float hpVal       = droneMaxHP;

        if (skillData != null)
        {
            SkillLevelData lvData =
                skillData.GetLevelData(currentLevel);

            if (lvData != null)
            {
                // ★ 統一ダメージ計算（基礎ダメージ + 攻撃力×参照率）
                damage   = CalculateDamage(lvData);

                // レベルが上がるほど範囲が広がる
                rangeVal = attackRange * lvData.rangeMultiplier;

                // レベルが上がるほどHPが増える（durationMultiplierで代用）
                hpVal    = droneMaxHP * lvData.durationMultiplier;
            }
        }

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        // ② プレイヤーの位置を取得する
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        // player は SkillBase が持っている変数
        Vector3 playerPos = player != null
            ? player.transform.position
            : transform.position;

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        // ③ 左のドローンを召喚する
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        SpawnDrone(
            playerPos,                          // 出現位置（プレイヤーと同じ位置から）
            playerPos + Vector3.left * deployDistance, // 展開先（左）
            damage, rangeVal, hpVal);

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        // ④ 右のドローンを召喚する
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        SpawnDrone(
            playerPos,                           // 出現位置（プレイヤーと同じ位置から）
            playerPos + Vector3.right * deployDistance, // 展開先（右）
            damage, rangeVal, hpVal);

        Debug.Log($"🤖 迎撃ドローン召喚！ " +
                  $"ダメージ:{damage}  範囲:{rangeVal}  HP:{hpVal}");
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ドローンを1体召喚するヘルパーメソッド
    // spawnPos  ：出現位置（プレイヤーの位置）
    // deployPos ：展開先（左 or 右の目標位置）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void SpawnDrone(
        Vector3 spawnPos,
        Vector3 deployPos,
        float damage,
        float range,
        float hp)
    {
        // ★ 出現位置に魔法陣のバーストを出す
        PlayDroneSpawnBurst(spawnPos);

        // Prefabからドローンを生成する
        GameObject droneObj = Instantiate(
            dronePrefab,
            spawnPos,           // プレイヤーの位置に出現
            Quaternion.identity);

        // ドローンのスクリプトに値を渡す
        DroneController drone =
            droneObj.GetComponent<DroneController>();

        if (drone != null)
        {
            drone.attackDamage   = damage;
            drone.attackRange    = range;
            drone.maxHP          = hp;
            drone.deploySpeed    = deploySpeed;
            drone.floatSpeed     = floatSpeed;
            drone.deployDistance = deployDistance;
            drone.hpDecayRate    = hpDecayRate;
            drone.attackCooldown = attackCooldown;

            // ★ 展開先の目標位置を伝える
            drone.SetDeployTarget(deployPos);
        }
        else
        {
            Debug.Log("🤖 DroneControllerスクリプトが" +
                      "Prefabに付いていません！");
        }
    }
}