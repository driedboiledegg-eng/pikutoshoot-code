using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// 螺旋槍の槍1本に付けるスクリプト
// フェーズ1：プレイヤーの周りを公転しながら敵・敵弾を攻撃
// フェーズ2：一番遠い敵に向かって直線で飛ぶ（巻き込み弾も一緒に）
public class SpiralLanceProjectile : MonoBehaviour
{
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // SpiralLanceSkill から外から設定される値
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    [HideInInspector] public float damage         = 30f;  // 1回あたりのダメージ
    [HideInInspector] public float orbitRadius    = 2.0f; // 公転半径
    [HideInInspector] public float orbitSpeed     = 180f; // 公転速度（1秒に何度回るか）
    [HideInInspector] public float orbitDuration  = 4.0f; // 公転する時間（秒）
    [HideInInspector] public float launchSpeed    = 12f;  // 発射時の飛ぶ速さ
    [HideInInspector] public float hitInterval    = 0.5f; // 多段ヒットの間隔（秒）
    [HideInInspector] public float startAngle     = 0f;   // 公転開始角度（複数本のときにズラす）
    [HideInInspector] public bool isEnemyLance    = false;

    [Header("=== 軌跡（トレイル）設定 ===")]
    [Tooltip("軌跡の残る時間（秒）。長いほど尾が長く残る")]
    public float trailTime = 0.25f;

    [Tooltip("軌跡の根元の太さ")]
    public float trailStartWidth = 0.25f;

    [Tooltip("軌跡の先端の太さ")]
    public float trailEndWidth = 0.04f;

    [Tooltip("軌跡の根元の色")]
    public Color trailStartColor = new Color(0.6f, 0.8f, 1f, 0.8f);

    [Tooltip("軌跡の先端の色（自動的に透明へフェードする）")]
    public Color trailEndColor = new Color(0.4f, 0.5f, 1f, 0f);

    // ★ 発射時（公転→直進へ切り替わる瞬間）の魔法陣演出設定
    //   SpiralLanceSkill.csのSpawnLance()から渡される
    [HideInInspector] public Sprite magicCircleSprite;
    [HideInInspector] public Color magicCircleColor = new Color(0.6f, 0.8f, 1f, 0.85f);
    [HideInInspector] public float magicCircleSize = 1.3f;
    [HideInInspector] public float magicCircleSquish = 0.5f;
    [HideInInspector] public float magicCircleRotateSpeed = 130f;

    [Header("=== 回転エフェクト（公転中、自転する槍に重ねて一緒に回す）===")]
    [Tooltip("回転専用テクスチャ（Common/RotationEffect流用可）")]
    public Sprite rotationEffectSprite;

    [Tooltip("回転エフェクトの色味")]
    public Color rotationEffectColor = new Color(0.75f, 0.88f, 1f, 0.55f);

    [Tooltip("回転エフェクトの直径（槍の大きさに合わせる）")]
    public float rotationEffectSize = 0.7f;

    [Header("=== 突撃時の風切り演出 ===")]
    [Tooltip("敵へ突撃するときに後ろへ流れる風の色")]
    public Color dashWindColor = new Color(0.75f, 0.88f, 1f, 0.6f);

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 内部変数
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    // フェーズ管理
    private enum LancePhase { Orbiting, Launching }
    private LancePhase phase = LancePhase.Orbiting;

    // 公転の現在角度（度数）
    private float currentAngle = 0f;

    // 公転してからの経過時間
    private float orbitTimer = 0f;

    // 多段ヒットのタイマー（敵ごとに管理）
    // Key=敵のGameObject、Value=次にヒットできるまでの残り時間
    private Dictionary<GameObject, float> hitCooldowns =
        new Dictionary<GameObject, float>();

    // 公転の中心（通常はプレイヤー、敵が使う場合は敵自身）
    private Transform playerTransform;
    private Transform orbitTarget; // ★ 追加

    // 発射方向（フェーズ2で使う）
    private Vector2 launchDirection;

    // 公転中に重ねている回転エフェクト（発射時に外す）
    private SpriteRenderer rotationOverlaySR;

    // 巻き込んでいる敵弾のリスト
    // 敵弾オブジェクトと、槍からのオフセット角度を一緒に保存する
    private List<CapturedBullet> capturedBullets =
        new List<CapturedBullet>();

    // 巻き込んだ弾の情報（弾本体 + 槍との相対角度）
    private class CapturedBullet
    {
        public GameObject bulletObj;    // 弾のGameObject
        public float angleOffset;       // 槍に対する角度のズレ
        public float captureRadius;     // 捕まえた時の公転半径
    }

    // 公転の中心を外から設定するメソッド
    // 敵が使うときはここに敵自身のTransformを渡す
    public void SetOrbitTarget(Transform target)
    {
        orbitTarget = target;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 起動時の処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Start()
    {
        // ★ 公転中も発射後も続けて見える軌跡を付ける
        ProjectileTrailHelper.AddTrail(
            gameObject, trailStartColor, trailEndColor,
            trailTime, trailStartWidth, trailEndWidth);

        // ★ 公転中、自転する槍に回転エフェクトを重ねて一緒に回す
        //   （発射フェーズに入ったらStartLaunchPhase()で外す）
        rotationOverlaySR = WeaponWindEffectHelper.AddRotationOverlay(
            gameObject, rotationEffectSprite, rotationEffectSize, rotationEffectColor);

        // プレイヤーを探す
        GameObject playerObj =
            GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            playerTransform = playerObj.transform;

        // 開始角度を設定する（複数本のときにズレを作る）
        currentAngle = startAngle;

        Debug.Log($"🌀 螺旋槍 召喚！ " +
                  $"開始角度:{startAngle}度 " +
                  $"公転時間:{orbitDuration}秒");
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 毎フレームの処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Update()
    {
        // ヒットクールダウンを毎フレーム減らす
        UpdateHitCooldowns();

        switch (phase)
        {
            case LancePhase.Orbiting:
                UpdateOrbiting();
                break;

            case LancePhase.Launching:
                UpdateLaunching();
                break;
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // フェーズ1：公転中の処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void UpdateOrbiting()
    {
        if (playerTransform == null) return;

        // ① 角度を進める（orbitSpeedは1秒あたり何度回るか）
        currentAngle += orbitSpeed * Time.deltaTime;

        // ② 角度をラジアンに変換して位置を計算する
        // ラジアン＝角度の別の表し方（プログラムの計算で使う形式）
        float rad = currentAngle * Mathf.Deg2Rad;

        // ③ プレイヤーの周りの円周上の位置を計算する
        Vector3 offset = new Vector3(
            Mathf.Cos(rad) * orbitRadius,   // 横方向の位置
            Mathf.Sin(rad) * orbitRadius,   // 縦方向の位置
            0f);

        // orbitTargetが設定されていればそちらを中心に回る
        // （敵が使う場合は敵自身が中心になる）
        Transform center = orbitTarget != null
            ? orbitTarget : playerTransform;
        transform.position = center.position + offset;

        // ★ 槍自身をくるくる回転させる
        transform.Rotate(0f, 0f, 1800 * Time.deltaTime);

        // ④ 巻き込んだ敵弾も一緒に回す
        UpdateCapturedBullets();

        // ⑤ 時間を計る
        orbitTimer += Time.deltaTime;

        // ⑥ 公転時間が終わったら → 発射フェーズへ
        if (orbitTimer >= orbitDuration)
        {
            StartLaunchPhase();
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 巻き込んでいる敵弾を槍と一緒に公転させる
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void UpdateCapturedBullets()
    {
        if (playerTransform == null) return;

        // nullになった弾（すでに消えた弾）をリストから取り除く
        capturedBullets.RemoveAll(cb => cb.bulletObj == null);

        foreach (CapturedBullet cb in capturedBullets)
        {
            // 槍の角度 + 弾固有のオフセット角度で位置を計算する
            float bulletAngleRad =
                (currentAngle + cb.angleOffset) * Mathf.Deg2Rad;

            Vector3 bulletOffset = new Vector3(
                Mathf.Cos(bulletAngleRad) * cb.captureRadius,
                Mathf.Sin(bulletAngleRad) * cb.captureRadius,
                0f);

            Transform center = orbitTarget != null
                ? orbitTarget : playerTransform;
            cb.bulletObj.transform.position =
                center.position + bulletOffset;

            // ★ 巻き込んだ弾も回転させる
            cb.bulletObj.transform.Rotate(0f, 0f, orbitSpeed * Time.deltaTime);
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 発射フェーズへの移行処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void StartLaunchPhase()
    {
        phase = LancePhase.Launching;

        // ★ 敵の槍ならプレイヤーに向かって飛ぶ
        //    プレイヤーの槍なら一番遠い敵に飛ぶ
        if (isEnemyLance)
        {
            // 敵の槍 → プレイヤーの方向に飛ぶ
            if (playerTransform != null)
            {
                launchDirection = (
                    playerTransform.position - transform.position
                ).normalized;

                float angle =
                    Mathf.Atan2(launchDirection.y, launchDirection.x)
                    * Mathf.Rad2Deg;
                transform.rotation =
                    Quaternion.Euler(0f, 0f, angle - 90f);

                Debug.Log("🌀 敵の螺旋槍 発射！→ プレイヤーに向かう");
            }
            else
            {
                launchDirection = Vector2.down;
                Debug.Log("🌀 敵の螺旋槍 発射！（プレイヤーなし → 下方向）");
            }
        }
        else
        {
            // プレイヤーの槍 → 一番遠い敵に飛ぶ
            GameObject farthestEnemy = FindFarthestEnemy();

            if (farthestEnemy != null)
            {
                launchDirection = (
                    farthestEnemy.transform.position - transform.position
                ).normalized;

                float angle =
                    Mathf.Atan2(launchDirection.y, launchDirection.x)
                    * Mathf.Rad2Deg;
                transform.rotation =
                    Quaternion.Euler(0f, 0f, angle - 90f);

                Debug.Log($"🌀 螺旋槍 発射！ " +
                          $"ターゲット：{farthestEnemy.name}");
            }
            else
            {
                launchDirection = Vector2.up;
                transform.rotation = Quaternion.Euler(0f, 0f, 0f);
                Debug.Log("🌀 螺旋槍 発射！（敵なし → 上方向）");
            }
        }

        // ★ 敵へ飛んでいく瞬間、レーザーと同じ方式で魔法陣を召喚する
        PlayLaunchMagicCircle(launchDirection);

        // ★ 公転中の回転エフェクトは外して、
        //   代わりに進行方向へ突撃する風の流線を出す
        if (rotationOverlaySR != null)
            Destroy(rotationOverlaySR.gameObject);

        WeaponWindEffectHelper.AddDashWind(
            gameObject, launchDirection, dashWindColor);

        // 巻き込んでいた敵弾を同じ方向に飛ばす
        LaunchCapturedBullets(launchDirection);
    }

    // 発射方向に合わせて少しつぶした魔法陣を、発射位置に一瞬出す
    void PlayLaunchMagicCircle(Vector2 direction)
    {
        if (magicCircleSprite == null) return;

        float rotateAngle =
            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;

        MagicCircleEffectManager.Spawn(
            magicCircleSprite,
            transform.position,
            new Vector2(magicCircleSize, magicCircleSize * magicCircleSquish),
            rotateAngle: rotateAngle,
            rotateSpeed: magicCircleRotateSpeed,
            color: magicCircleColor,
            growDuration: 0.12f,
            holdDuration: 0.1f,
            fadeOutDuration: 0.3f,
            sortingOrder: 8);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // フェーズ2：直線発射中の処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void UpdateLaunching()
    {
        // 発射方向にまっすぐ飛ぶ
        transform.position +=
            (Vector3)launchDirection * launchSpeed * Time.deltaTime;

        // 画面外に出たら消す
        // カメラの範囲より大幅に外れたら消える
        Vector3 viewportPos =
            Camera.main.WorldToViewportPoint(transform.position);

        bool outOfScreen =
            viewportPos.x < -0.2f || viewportPos.x > 1.2f ||
            viewportPos.y < -0.2f || viewportPos.y > 1.2f;

        if (outOfScreen)
        {
            Debug.Log("🌀 螺旋槍 画面外に消えた");
            Destroy(gameObject);
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 巻き込んでいた敵弾を同じ方向に飛ばす
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void LaunchCapturedBullets(Vector2 direction)
    {
        // nullになった弾を取り除く
        capturedBullets.RemoveAll(cb => cb.bulletObj == null);

        foreach (CapturedBullet cb in capturedBullets)
        {
            if (cb.bulletObj == null) continue;

            // 敵弾のWeaponProjectileを取得して発射方向を上書きする
            WeaponProjectile proj =
                cb.bulletObj.GetComponent<WeaponProjectile>();

            if (proj != null)
            {
                // 弾を「プレイヤーの弾」として再発射する
                // （これで敵に当たったときにダメージを与えられる）
                proj.isEnemyProjectile = false;
                proj.Launch(
                    direction,
                    damage,
                    0f,
                    launchSpeed);

                Debug.Log("🌀 巻き込み弾を発射！");
            }
            else
            {
                // WeaponProjectileがない弾は単純に方向だけ変えて飛ばす
                // Rigidbody2Dがあれば速度を設定する
                Rigidbody2D rb =
                    cb.bulletObj.GetComponent<Rigidbody2D>();
                if (rb != null)
                    rb.velocity = direction * launchSpeed;
            }
        }

        // 発射し終えたのでリストを空にする
        capturedBullets.Clear();
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 何かに触れたとき（OnTriggerEnter2D）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void OnTriggerEnter2D(Collider2D other)
    {
        // 発射フェーズ中は通常の衝突処理をする
        if (phase == LancePhase.Launching)
        {
            HandleLaunchingCollision(other);
            return;
        }

        // 公転中の処理
        HandleOrbitingCollision(other);
    }

    // 公転中の衝突処理
    void HandleOrbitingCollision(Collider2D other)
    {
        // ① 敵キャラに当たった場合 → 多段ダメージ
        if (other.CompareTag("Enemy"))
        {
            // まだヒットクールダウン中ならスキップ
            if (IsOnHitCooldown(other.gameObject)) return;

            EnemyController enemy =
                other.GetComponent<EnemyController>();
            if (enemy != null)
            {
                enemy.TakeDamage(damage);
                HitEffectManager.PlayNormalHit(other.transform.position);
                SetHitCooldown(other.gameObject);

                Debug.Log($"🌀 螺旋槍（公転中）→ 敵ヒット！ " +
                          $"ダメージ:{damage}");
            }
        }
        // ② 敵弾に当たった場合 → 巻き込む！
        else
        {
            WeaponProjectile proj =
                other.GetComponent<WeaponProjectile>();

            // ★ 敵の槍ならプレイヤーの弾を巻き込む
            //    プレイヤーの槍なら敵の弾を巻き込む
            bool shouldCapture = isEnemyLance
                ? (proj != null && !proj.isEnemyProjectile)  // 敵の槍→プレイヤーの弾
                : (proj != null && proj.isEnemyProjectile);  // プレイヤーの槍→敵の弾

            if (shouldCapture)
            {
                CaptureBullet(other.gameObject);
            }
        }
    }

    // 発射中の衝突処理
    void HandleLaunchingCollision(Collider2D other)
    {
        if (other.CompareTag("Enemy"))
        {
            EnemyController enemy =
                other.GetComponent<EnemyController>();
            if (enemy != null)
            {
                enemy.TakeDamage(damage * 2f); // 発射時は2倍ダメージ
                HitEffectManager.PlayNormalHit(other.transform.position);
                Debug.Log($"🌀 螺旋槍（発射）→ 敵ヒット！ " +
                          $"ダメージ:{damage * 2f}");
            }
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 敵弾を巻き込む処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void CaptureBullet(GameObject bulletObj)
    {
        if (playerTransform == null) return;

        // 弾のWeaponProjectileの速度をゼロにして、
        // 自分で動かないようにする
        WeaponProjectile proj =
            bulletObj.GetComponent<WeaponProjectile>();
        if (proj != null)
        {
            // Rigidbody2Dの速度をゼロにする
            Rigidbody2D rb = bulletObj.GetComponent<Rigidbody2D>();
            if (rb != null) rb.velocity = Vector2.zero;
        }

        // 弾の現在位置から、プレイヤーとの角度を計算する
        Vector2 toPlayer = (Vector2)(
            bulletObj.transform.position -
            playerTransform.position);

        float bulletAngleDeg =
            Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;

        // 槍の現在角度との差分をオフセットとして保存する
        float angleOffset = bulletAngleDeg - currentAngle;

        float captureRadius = toPlayer.magnitude;

        CapturedBullet cb = new CapturedBullet
        {
            bulletObj     = bulletObj,
            angleOffset   = angleOffset,
            captureRadius = captureRadius
        };

        capturedBullets.Add(cb);

        // 巻き込んだ弾がプレイヤーに当たらないようにタグを変える
        bulletObj.tag = "Untagged";

        Debug.Log($"🌀 敵弾を巻き込んだ！ " +
                  $"巻き込み数:{capturedBullets.Count}");
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 多段ヒットのクールダウン管理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    // クールダウン中かどうか確認する
    bool IsOnHitCooldown(GameObject target)
    {
        if (!hitCooldowns.ContainsKey(target)) return false;
        return hitCooldowns[target] > 0f;
    }

    // クールダウンをセットする（次にhitIntervalが経つまで当たらない）
    void SetHitCooldown(GameObject target)
    {
        hitCooldowns[target] = hitInterval;
    }

    // 毎フレームクールダウンを減らす
    void UpdateHitCooldowns()
    {
        List<GameObject> keys =
            new List<GameObject>(hitCooldowns.Keys);

        foreach (GameObject key in keys)
        {
            if (key == null)
            {
                hitCooldowns.Remove(key);
                continue;
            }
            hitCooldowns[key] -= Time.deltaTime;
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 一番遠い敵を探す
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    GameObject FindFarthestEnemy()
    {
        GameObject[] enemies =
            GameObject.FindGameObjectsWithTag("Enemy");

        GameObject farthest = null;
        float maxDist = 0f;

        foreach (GameObject enemy in enemies)
        {
            float dist = Vector2.Distance(
                transform.position,
                enemy.transform.position);

            if (dist > maxDist)
            {
                maxDist  = dist;
                farthest = enemy;
            }
        }

        return farthest;
    }
}