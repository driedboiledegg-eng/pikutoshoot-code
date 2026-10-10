using UnityEngine;
using System.Collections.Generic;

// ギガントソードの剣オブジェクトに付けるスクリプト
// 飛ぶ・回転する・敵や敵の弾に当たる・一定時間で消える
//
// ★ 敵が使う場合：
//   isEnemyGigantSword = true にすると
//   ・プレイヤーの方向に向かって飛ぶ
//   ・プレイヤーの弾を斬る
//   ・プレイヤーにダメージを与える
public class GigantSwordProjectile : MonoBehaviour
{
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 外から設定される値
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    [HideInInspector] public float damage      = 100f;
    [HideInInspector] public float speed       = 6f;
    [HideInInspector] public float lifetime    = 3f;
    [HideInInspector] public float rotateSpeed = 360f;

    // ★ 召喚直後、回転がゆっくり始まってrotateSpeedに達するまでの時間
    //   （GigantSwordSkill.csから渡される）
    [HideInInspector] public float spinUpDuration = 0.5f;

    // ★ 敵が使う場合にtrueにする
    [HideInInspector] public bool isEnemyGigantSword = false;

    [Header("=== 軌跡（トレイル）設定 ===")]
    [Tooltip("軌跡の残る時間（秒）。長いほど尾が長く残る")]
    public float trailTime = 0.2f;

    [Tooltip("軌跡の根元の太さ")]
    public float trailStartWidth = 0.35f;

    [Tooltip("軌跡の先端の太さ")]
    public float trailEndWidth = 0.05f;

    [Tooltip("軌跡の根元の色")]
    public Color trailStartColor = new Color(1f, 0.9f, 0.5f, 0.8f);

    [Tooltip("軌跡の先端の色（自動的に透明へフェードする）")]
    public Color trailEndColor = new Color(1f, 0.55f, 0.1f, 0f);

    [Header("=== 回転エフェクト（回転中ずっと重ねて一緒に回す）===")]
    [Tooltip("回転専用テクスチャ（Common/RotationEffect流用可）")]
    public Sprite rotationEffectSprite;

    [Tooltip("回転エフェクトの色味")]
    public Color rotationEffectColor = new Color(0.85f, 0.92f, 1f, 0.55f);

    [Tooltip("回転エフェクトの直径（剣の大きさに合わせる）")]
    public float rotationEffectSize = 1f;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 内部変数
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    // 飛んでいく方向
    // プレイヤー版：画面の上方向
    // 敵版：プレイヤーの方向（Start時に計算）
    private Vector2 moveDirection = Vector2.up;

    // 生まれてから何秒たったか
    private float aliveTime = 0f;

    // 一度当たった相手を記録するリスト（二重ヒット防止）
    private List<GameObject> hitObjects = new List<GameObject>();

    // プレイヤーへの参照（敵版で使用）
    private Transform playerTransform;

    // ★ 召喚直後の「回転が十分になるまで待つ」状態かどうか
    private bool isSpinningUp = true;
    private float spinUpTimer = 0f;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 起動時の処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Start()
    {
        // ★ 飛んでいく軌跡を付ける
        ProjectileTrailHelper.AddTrail(
            gameObject, trailStartColor, trailEndColor,
            trailTime, trailStartWidth, trailEndWidth);

        // ★ 回転エフェクトを重ねて、剣と一緒に回るようにする
        //   （子オブジェクトなので親の回転にそのまま追従する）
        WeaponWindEffectHelper.AddRotationOverlay(
            gameObject, rotationEffectSprite, rotationEffectSize, rotationEffectColor);

        // プレイヤーを探す
        GameObject playerObj =
            GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            playerTransform = playerObj.transform;

        // ★ 敵版の場合：プレイヤーの方向に向かって飛ぶ
        if (isEnemyGigantSword && playerTransform != null)
        {
            moveDirection = (
                playerTransform.position - transform.position
            ).normalized;

            // 飛ぶ方向に剣を向ける
            float angle =
                Mathf.Atan2(moveDirection.y, moveDirection.x)
                * Mathf.Rad2Deg;
            transform.rotation =
                Quaternion.Euler(0f, 0f, angle - 90f);

            Debug.Log("⚔️ 敵のギガントソード召喚！ → プレイヤーに向かう");
        }
        else
        {
            // プレイヤー版：画面の上に飛ぶ
            moveDirection = Vector2.up;
            Debug.Log("⚔️ ギガントソード召喚！ → 上方向に飛ぶ");
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 毎フレームの処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Update()
    {
        // ★ 召喚直後：回転がゆっくり始まってrotateSpeedまで加速する。
        //   この間は移動も攻撃判定も行わない（＝まだ「発動」していない）
        if (isSpinningUp)
        {
            spinUpTimer += Time.deltaTime;
            float t = Mathf.Clamp01(spinUpTimer / Mathf.Max(0.01f, spinUpDuration));
            float currentRotateSpeed = Mathf.Lerp(0f, rotateSpeed, t);
            transform.Rotate(0f, 0f, currentRotateSpeed * Time.deltaTime);

            if (t >= 1f)
            {
                isSpinningUp = false;
                Debug.Log("⚔️ ギガントソード 回転が十分になった！ 発動！");
            }
            return;
        }

        // ① 移動する
        transform.position +=
            (Vector3)moveDirection * speed * Time.deltaTime;

        // ② くるくる回転する
        transform.Rotate(0f, 0f, rotateSpeed * Time.deltaTime);

        // ③ 時間を計る
        aliveTime += Time.deltaTime;

        // ④ 一定時間たったら消える
        if (aliveTime >= lifetime)
        {
            Debug.Log("⚔️ ギガントソード 時間切れで消滅！");
            Destroy(gameObject);
        }

        // ⑤ 毎フレーム、ヒット済みリストをリセット
        hitObjects.Clear();
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 何かに触れた瞬間に呼ばれる処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void OnTriggerEnter2D(Collider2D other)
    {
        // ★ 回転をためている最中はまだ攻撃判定を行わない
        if (isSpinningUp) return;

        if (hitObjects.Contains(other.gameObject)) return;
        hitObjects.Add(other.gameObject);

        if (isEnemyGigantSword)
        {
            // ★ 敵版：プレイヤーとプレイヤーの弾を攻撃する
            HandleEnemyCollision(other);
        }
        else
        {
            // プレイヤー版：敵と敵の弾を攻撃する
            HandlePlayerCollision(other);
        }
    }

    // プレイヤー版の衝突処理（敵・敵弾を攻撃）
    void HandlePlayerCollision(Collider2D other)
    {
        // 敵キャラに当たった場合
        if (other.CompareTag("Enemy"))
        {
            EnemyController enemy =
                other.GetComponent<EnemyController>();
            if (enemy != null)
            {
                enemy.TakeDamage(damage);
                HitEffectManager.PlayNormalHit(
                    other.transform.position);
                Debug.Log($"⚔️ ギガントソード → 敵ヒット！ ダメージ：{damage}");
            }
        }
        // 敵の弾に当たった場合
        else
        {
            WeaponProjectile proj =
                other.GetComponent<WeaponProjectile>();
            if (proj != null && proj.isEnemyProjectile)
            {
                Destroy(other.gameObject);
                HitEffectManager.PlayNormalHit(
                    other.transform.position);
                Debug.Log("⚔️ ギガントソード → 敵弾を斬った！");
            }
        }
    }

    // ★ 敵版の衝突処理（プレイヤー・プレイヤーの弾を攻撃）
    void HandleEnemyCollision(Collider2D other)
    {
        // プレイヤーに当たった場合
        if (other.CompareTag("Player"))
        {
            PlayerController player =
                other.GetComponent<PlayerController>();
            if (player != null)
            {
                player.TakeDamage(damage);
                HitEffectManager.PlayNormalHit(
                    other.transform.position);
                Debug.Log($"⚔️ 敵のギガントソード → プレイヤーヒット！ " +
                          $"ダメージ：{damage}");
            }
        }
        // プレイヤーの弾に当たった場合
        else
        {
            WeaponProjectile proj =
                other.GetComponent<WeaponProjectile>();
            if (proj != null && !proj.isEnemyProjectile)
            {
                Destroy(other.gameObject);
                HitEffectManager.PlayNormalHit(
                    other.transform.position);
                Debug.Log("⚔️ 敵のギガントソード → プレイヤー弾を斬った！");
            }
        }
    }
}