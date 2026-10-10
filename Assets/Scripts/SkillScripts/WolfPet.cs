using UnityEngine;
using System.Collections;

// 狼ペットのスクリプト
// PetBase（ペット共通処理）を継承している
//
// 味方狼（isEnemyPet = false）：
//   ・一番近い敵を追いかけて突進→通常攻撃を繰り返す
//   ・タグ = AllyUnit（PetBaseのStartで自動設定）
//
// 敵狼（isEnemyPet = true）：
//   ・プレイヤーを追いかけて突進→通常攻撃を繰り返す
//   ・タグ = EnemyUnit（PetBaseのStartで自動設定）
public class WolfPet : PetBase
{
    [Header("=== 狼 設定 ===")]

    [Tooltip("突進する速さ\nデフォルト：12")]
    public float chargeSpeed = 12f;

    [Tooltip("突進ダメージ倍率（通常攻撃の何倍か）\nデフォルト：2")]
    public float chargeDamageMultiplier = 2f;

    [Tooltip("通常攻撃の範囲（半径）\nデフォルト：0.8")]
    public float attackRange = 0.8f;

    [Tooltip("通常攻撃の間隔（秒）\nデフォルト：1.0")]
    public float attackInterval = 1.0f;

    [Tooltip("この距離まで近づいたら突進ヒットと判定する\nデフォルト：0.5")]
    public float hitDistance = 0.5f;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 内部変数
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    private enum WolfPhase
    {
        FindingTarget,  // ターゲットを探している
        Charging,       // 突進中
        Attacking       // 通常攻撃中
    }
    private WolfPhase wolfPhase = WolfPhase.FindingTarget;

    private float attackTimer = 0f;

    // プレイヤーへの参照（敵版で使用）
    private Transform playerTransform;

    // 狼の見た目（SpriteRenderer）への参照
    // 左右反転のために使う
    private SpriteRenderer spriteRenderer;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 起動時の処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    protected override void Start()
    {
        base.Start(); // PetBaseのStart（HP初期化・タグ設定）を実行

        // プレイヤーを探しておく（敵版で使用）
        GameObject playerObj =
            GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            playerTransform = playerObj.transform;

        // SpriteRendererを取得する
        // このオブジェクト自身か、子オブジェクトから探す
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            spriteRenderer =
                GetComponentInChildren<SpriteRenderer>();

        string type = isEnemyPet ? "敵の" : "味方の";
        Debug.Log($"🐺 {type}狼 召喚！ ターゲットを探しています…");
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 毎フレームの処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    protected override void Update()
    {
        base.Update(); // PetBaseのUpdate（HP自然減少）を実行

        switch (wolfPhase)
        {
            case WolfPhase.FindingTarget:
                UpdateFindingTarget();
                break;
            case WolfPhase.Charging:
                UpdateCharging();
                break;
            case WolfPhase.Attacking:
                UpdateAttacking();
                break;
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 進行方向に合わせて左右反転する
    // 画像は「左向き（頭が左）」で作られている前提
    //
    // 左に進む  → そのまま（反転なし）
    // 右に進む  → 左右反転する
    // 真上・真下 → 直前の向きを維持（何もしない）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void UpdateFacing(Vector3 direction)
    {
        if (spriteRenderer == null) return;

        if (direction.x > 0.1f)
        {
            // 右に向かっている → 左右反転する
            spriteRenderer.flipX = true;
        }
        else if (direction.x < -0.1f)
        {
            // 左に向かっている → 反転しない（元の向き）
            spriteRenderer.flipX = false;
        }
        // -0.1f〜0.1f のとき（真上・真下）は何もしない
        // → 直前の向きを維持する
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // フェーズ1：ターゲットを探す
    // 敵版：プレイヤーを狙う
    // 味方版：一番近い敵を狙う
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void UpdateFindingTarget()
    {
        if (isEnemyPet)
        {
            // 敵版：プレイヤーをターゲットにする
            if (playerTransform != null)
            {
                currentTarget = playerTransform.gameObject;
                wolfPhase = WolfPhase.Charging;
                Debug.Log("🐺 敵狼 → プレイヤーに突進！");
            }
        }
        else
        {
            // 味方版：一番近い敵を探す
            currentTarget = FindNearestEnemy();
            if (currentTarget != null)
            {
                wolfPhase = WolfPhase.Charging;
                Debug.Log($"🐺 ターゲット発見！ → " +
                          $"{currentTarget.name} に突進！");
            }
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // フェーズ2：ターゲットに突進する
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void UpdateCharging()
    {
        // ターゲットが消えた → 次を探す
        if (currentTarget == null)
        {
            wolfPhase = WolfPhase.FindingTarget;
            return;
        }

        // ターゲットに向かって高速移動する
        Vector3 direction = (
            currentTarget.transform.position - transform.position
        ).normalized;

        transform.position +=
            direction * chargeSpeed * Time.deltaTime;

        // ★ 回転なし、左右反転だけで向きを表現する
        UpdateFacing(direction);

        // 十分近づいたら突進ヒット！
        float dist = Vector2.Distance(
            transform.position,
            currentTarget.transform.position);

        if (dist <= hitDistance)
        {
            float chargeDamage =
                attackDamage * chargeDamageMultiplier;

            if (isEnemyPet)
            {
                // 敵版：プレイヤーにダメージ
                PlayerController player =
                    currentTarget.GetComponent<PlayerController>();
                if (player != null)
                {
                    player.TakeDamage(chargeDamage);
                    HitEffectManager.PlayNormalHit(
                        currentTarget.transform.position);
                    Debug.Log($"🐺 敵狼 突進ヒット！ " +
                              $"プレイヤーダメージ:{chargeDamage}");
                }
            }
            else
            {
                // 味方版：敵にダメージ
                EnemyController enemy =
                    currentTarget.GetComponent<EnemyController>();
                if (enemy != null)
                {
                    enemy.TakeDamage(chargeDamage);
                    HitEffectManager.PlayNormalHit(
                        currentTarget.transform.position);
                    Debug.Log($"🐺 突進ヒット！ ダメージ:{chargeDamage}");
                }
            }

            // 通常攻撃フェーズへ
            wolfPhase = WolfPhase.Attacking;
            attackTimer = 0f;
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // フェーズ3：通常攻撃を繰り返す
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void UpdateAttacking()
    {
        // ターゲットが消えた → 次を探す
        if (currentTarget == null)
        {
            wolfPhase = WolfPhase.FindingTarget;
            Debug.Log("🐺 ターゲット消滅 → 次を探す");
            return;
        }

        // ★ 回転なし、左右反転だけで向きを表現する
        Vector3 direction = (
            currentTarget.transform.position - transform.position
        ).normalized;
        UpdateFacing(direction);

        // 攻撃タイマー
        attackTimer += Time.deltaTime;
        if (attackTimer < attackInterval) return;
        attackTimer = 0f;

        // 攻撃範囲内のターゲットを攻撃する
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position, attackRange);

        bool hitAnything = false;

        foreach (Collider2D hit in hits)
        {
            if (hit == null) continue;

            if (isEnemyPet)
            {
                // 敵版：プレイヤーを攻撃
                if (!hit.CompareTag("Player")) continue;

                PlayerController player =
                    hit.GetComponent<PlayerController>();
                if (player != null)
                {
                    player.TakeDamage(attackDamage);
                    HitEffectManager.PlayNormalHit(
                        hit.transform.position);
                    hitAnything = true;
                    Debug.Log($"🐺 敵狼 通常攻撃！ " +
                              $"プレイヤーダメージ:{attackDamage}");
                }
            }
            else
            {
                // 味方版：敵を攻撃
                if (!hit.CompareTag("Enemy")) continue;

                EnemyController enemy =
                    hit.GetComponent<EnemyController>();
                if (enemy != null)
                {
                    enemy.TakeDamage(attackDamage);
                    HitEffectManager.PlayNormalHit(
                        hit.transform.position);
                    hitAnything = true;
                    Debug.Log($"🐺 通常攻撃ヒット！ " +
                              $"ダメージ:{attackDamage}");
                }
            }
        }

        // 攻撃が当たらなかった → 再ターゲット
        if (!hitAnything)
        {
            wolfPhase = WolfPhase.FindingTarget;
            Debug.Log("🐺 攻撃が当たらない → 再ターゲット");
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 弾が当たったとき
    // 味方版：敵の弾が当たったらダメージ
    // 敵版：プレイヤーの弾が当たったらダメージ
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    protected override void OnTriggerEnter2D(Collider2D other)
    {
        WeaponProjectile proj =
            other.GetComponent<WeaponProjectile>();
        if (proj == null) return;

        bool isHitByEnemy  = !isEnemyPet &&  proj.isEnemyProjectile;
        bool isHitByPlayer =  isEnemyPet && !proj.isEnemyProjectile;

        if (isHitByEnemy || isHitByPlayer)
        {
            float dmg = proj.projectileHP > 0
                ? proj.projectileHP : 10f;
            TakeDamage(dmg);
            Destroy(other.gameObject);
            Debug.Log($"🐺 狼が被弾！ " +
                      $"ダメージ:{dmg}  残りHP:{currentHP:F0}");
        }
    }
}