using UnityEngine;

// 螺旋槍スキル本体
// ボタンを押すと、レベルに応じた本数の槍を召喚する
// Lv1=1本 / Lv2=2本 / Lv3以降=3本
public class SpiralLanceSkill : SkillBase
{
    [Header("=== 螺旋槍 設定 ===")]
    [Tooltip("槍のPrefab\n" +
             "（SpiralLanceProjectileスクリプトを付けたもの）")]
    public GameObject lancePrefab;

    [Tooltip("公転半径（プレイヤーからどれだけ離れて回るか）\n" +
             "デフォルト：2.0")]
    public float orbitRadius = 2.0f;

    [Tooltip("公転速度（1秒あたり何度回転するか）\n" +
             "デフォルト：180（1秒で半周）")]
    public float orbitSpeed = 180f;

    [Tooltip("公転する時間（秒）。この後一番遠い敵に発射する\n" +
             "デフォルト：4.0")]
    public float orbitDuration = 4.0f;

    [Tooltip("発射時の飛ぶ速さ\n" +
             "デフォルト：12")]
    public float launchSpeed = 12f;

    [Tooltip("多段ヒットの間隔（秒）。小さいほど連続でヒットする\n" +
             "デフォルト：0.5")]
    public float hitInterval = 0.5f;

    [Header("=== 召喚演出：魔法陣（召喚時） ===")]
    [Tooltip("召喚時に使う魔法陣のスプライト")]
    public Sprite magicCircleSprite;

    [Tooltip("召喚時の魔法陣の色（水色〜青紫系）")]
    public Color magicCircleColor = new Color(0.6f, 0.8f, 1f, 0.85f);

    [Tooltip("魔法陣を何枚重ねるか")]
    public int magicCircleLayerCount = 2;

    [Tooltip("一番外側の魔法陣の直径")]
    public float magicCircleOuterSize = 1.6f;

    [Tooltip("内側にいくほどサイズをどれくらい小さくするか")]
    public float magicCircleLayerScaleStep = 0.7f;

    [Tooltip("魔法陣の回転速度（度/秒）。1枚ごとに逆回転させる")]
    public float magicCircleRotateSpeed = 130f;

    [Header("=== 発射演出：魔法陣（発射時、レーザーと同じ方式） ===")]
    [Tooltip("公転を終えて敵へ飛んでいく瞬間に出す魔法陣の直径")]
    public float launchCircleSize = 1.3f;

    [Tooltip("進行方向にどれくらいつぶすか（1なら正円）")]
    public float launchCircleSquish = 0.5f;

    [Tooltip("槍が出現する位置に出す、小さめの魔法陣の直径")]
    public float lanceSpawnCircleSize = 0.9f;

    // ★ 準備時間の開始時に呼ばれる（prepareDuration > 0のときだけ）
    // 光が集まって魔法陣が拡大・回転しながらフェードインする演出
    protected override void OnPrepareStart()
    {
        if (magicCircleSprite == null) return;

        Vector3 pos = CasterPosition;

        // ① プレイヤー中心の魔法陣（多重）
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

        // ② 槍が実際に出現する位置にも、それぞれ小さめの魔法陣を出す
        int lanceCount = GetLanceCount();
        for (int i = 0; i < lanceCount; i++)
        {
            float lanceStartAngle = (360f / lanceCount) * i;
            float rad = lanceStartAngle * Mathf.Deg2Rad;
            Vector3 spawnOffset = new Vector3(
                Mathf.Cos(rad) * orbitRadius,
                Mathf.Sin(rad) * orbitRadius,
                0f);

            MagicCircleEffectManager.Spawn(
                magicCircleSprite,
                pos + spawnOffset,
                new Vector2(lanceSpawnCircleSize, lanceSpawnCircleSize),
                rotateAngle: 0f,
                rotateSpeed: magicCircleRotateSpeed,
                color: magicCircleColor,
                growDuration: prepareDuration,
                holdDuration: 0f,
                fadeOutDuration: 0.15f,
                sortingOrder: 6);
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ボタンを押したときに呼ばれる処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    protected override void OnActivate()
    {
        if (lancePrefab == null)
        {
            Debug.Log("🌀 螺旋槍：Prefabが設定されていません！");
            return;
        }

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        // ① ダメージとレベルごとの本数を決める
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        float damage     = 30f;
        int   lanceCount = GetLanceCount(); // レベルに応じた本数
        float duration   = orbitDuration;

        if (skillData != null)
        {
            SkillLevelData lvData =
                skillData.GetLevelData(currentLevel);

            if (lvData != null)
            {
                damage   = CalculateDamage(lvData);
                duration = orbitDuration * lvData.durationMultiplier;
            }
        }

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        // ② プレイヤーの位置を取得する
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        Vector3 playerPos = CasterPosition;

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        // ③ 本数分だけ槍を召喚する
        //    複数本のときは円周上に均等に配置する
        //    例：2本なら 0度と180度、3本なら 0度/120度/240度
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        for (int i = 0; i < lanceCount; i++)
        {
            // 均等に角度をズラす（360 ÷ 本数 × 番号）
            float startAngle = (360f / lanceCount) * i;

            SpawnLance(playerPos, startAngle, damage, duration);
        }

        Debug.Log($"🌀 螺旋槍 発動！ " +
                  $"Lv{currentLevel} " +
                  $"{lanceCount}本 " +
                  $"ダメージ:{damage}");
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 現在レベルから槍の本数を決める
    // Lv1=1本、Lv2=2本、Lv3以降=3本
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    int GetLanceCount()
    {
        // currentLevel は SkillBase が持っている変数
        if (currentLevel >= 3) return 3;
        if (currentLevel == 2) return 2;
        return 1; // Lv1
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 槍を1本召喚するヘルパーメソッド
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void SpawnLance(
        Vector3 playerPos,
        float   startAngle,
        float   damage,
        float   duration)
    {
        // 開始角度の位置に槍を出現させる
        float rad = startAngle * Mathf.Deg2Rad;
        Vector3 spawnOffset = new Vector3(
            Mathf.Cos(rad) * orbitRadius,
            Mathf.Sin(rad) * orbitRadius,
            0f);

        Vector3 spawnPos = playerPos + spawnOffset;

        GameObject lanceObj = Instantiate(
            lancePrefab,
            spawnPos,
            Quaternion.identity);

        // 槍スクリプトに値を渡す
        SpiralLanceProjectile lance =
            lanceObj.GetComponent<SpiralLanceProjectile>();

        if (lance != null)
        {
            lance.damage        = damage;
            lance.orbitRadius   = orbitRadius;
            lance.orbitSpeed    = orbitSpeed;
            lance.orbitDuration = duration;
            lance.launchSpeed   = launchSpeed * projectileSpeedScale;
            lance.isEnemyLance  = IsEnemyCast;            // ★ 敵が使うとプレイヤーを狙う
            if (CasterAlive) lance.SetOrbitTarget(CasterTransform); // 使い手の周りを回る
            lance.hitInterval   = hitInterval;
            lance.startAngle    = startAngle; // ★ 開始角度を渡す

            // ★ 発射時（公転→直進へ切り替わる瞬間）の魔法陣演出
            lance.magicCircleSprite = magicCircleSprite;
            lance.magicCircleColor  = magicCircleColor;
            lance.magicCircleSize   = launchCircleSize;
            lance.magicCircleSquish = launchCircleSquish;
            lance.magicCircleRotateSpeed = magicCircleRotateSpeed;
        }
        else
        {
            Debug.Log("🌀 SpiralLanceProjectileスクリプトが" +
                      "Prefabに付いていません！");
        }
    }
}