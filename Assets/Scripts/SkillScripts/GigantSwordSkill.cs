using UnityEngine;

// ギガントソードのスキル本体
// SkillBase（ボタン発動）を継承する
public class GigantSwordSkill : SkillBase
{
    [Header("=== ギガントソード設定 ===")]
    [Tooltip("ギガントソードのPrefab\n" +
             "（Inspector でドラッグして設定してください）")]
    public GameObject gigantSwordPrefab;

    [Tooltip("飛ぶ速さ（デフォルト：6）")]
    public float projectileSpeed = 6f;

    [Tooltip("消えるまでの時間・秒（デフォルト：3）")]
    public float swordLifetime = 3f;

    [Tooltip("回転速度・1秒あたり何度回るか（デフォルト：360）")]
    public float rotateSpeed = 360f;

    [Tooltip("召喚直後、回転がゆっくり始まってrotateSpeedに達するまでの時間\n" +
             "この間は移動・攻撃判定を行わない（デフォルト：0.5）")]
    public float spinUpDuration = 0.5f;

    [Header("=== 召喚演出：魔法陣 ===")]
    [Tooltip("召喚時に使う魔法陣のスプライト")]
    public Sprite magicCircleSprite;

    [Tooltip("魔法陣の色（金〜オレンジ系）")]
    public Color magicCircleColor = new Color(1f, 0.8f, 0.3f, 0.85f);

    [Tooltip("魔法陣を何枚重ねるか")]
    public int magicCircleLayerCount = 2;

    [Tooltip("一番外側の魔法陣の直径")]
    public float magicCircleOuterSize = 1.8f;

    [Tooltip("内側にいくほどサイズをどれくらい小さくするか")]
    public float magicCircleLayerScaleStep = 0.7f;

    [Tooltip("魔法陣の回転速度（度/秒）。1枚ごとに逆回転させる")]
    public float magicCircleRotateSpeed = 140f;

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

    // 魔法陣から光のリングとともに剣が召喚される瞬間のバースト
    void PlayReleaseBurst(Vector3 pos)
    {
        if (magicCircleSprite == null) return;

        float size = magicCircleOuterSize * 1.4f;

        MagicCircleEffectManager.Spawn(
            magicCircleSprite,
            pos,
            new Vector2(size, size),
            rotateAngle: 0f,
            rotateSpeed: magicCircleRotateSpeed * 2f,
            color: magicCircleColor,
            growDuration: 0.15f,
            holdDuration: 0f,
            fadeOutDuration: 0.3f,
            sortingOrder: 8);
    }

    // ボタンを押したときに呼ばれる（SkillBaseの決まり）
    protected override void OnActivate()
    {
        // Prefabが設定されていない場合は何もしない
        if (gigantSwordPrefab == null)
        {
            Debug.Log("⚔️ ギガントソード：Prefabが設定されていません！");
            return;
        }

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        // ① ダメージを計算する（Lv1〜5に対応）
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        float damage = 100f; // デフォルト値

        if (skillData != null)
        {
            SkillLevelData lvData =
                skillData.GetLevelData(currentLevel);

            if (lvData != null)
            {
                // ★ SkillBase.CalculateDamage を使う
                // （基礎ダメージ + 攻撃力 × 参照率）の計算式
                damage = CalculateDamage(lvData);

                // レベルに応じて速さ・持続時間も変わる
                swordLifetime   = 3f * lvData.durationMultiplier;
            }
        }

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        // ② プレイヤーの位置に剣を生成する
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        // player は SkillBase が持っている変数（すでに見つけてある）
        Vector3 spawnPos = player != null
            ? player.transform.position
            : transform.position;

        // ★ 魔法陣から光のリングとともに召喚されるバースト演出
        PlayReleaseBurst(spawnPos);

        GameObject sword = Instantiate(
            gigantSwordPrefab,
            spawnPos,
            Quaternion.identity);

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        // ③ 生成した剣に値を渡す
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        GigantSwordProjectile proj =
            sword.GetComponent<GigantSwordProjectile>();

        if (proj != null)
        {
            proj.damage        = damage;
            proj.speed         = projectileSpeed;
            proj.lifetime      = swordLifetime;
            proj.rotateSpeed   = rotateSpeed;
            proj.spinUpDuration = spinUpDuration;
        }
        else
        {
            Debug.Log("⚔️ GigantSwordProjectileスクリプトが" +
                      "Prefabに付いていません！");
        }

        Debug.Log($"⚔️ ギガントソード発動！ " +
                  $"ダメージ：{damage}  " +
                  $"持続：{swordLifetime}秒");
    }
}