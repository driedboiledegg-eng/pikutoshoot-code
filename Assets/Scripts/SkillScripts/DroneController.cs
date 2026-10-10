using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ドローン1体の動き・攻撃・HP管理をするスクリプト
// ドローンのPrefabに付ける
//
// 味方ドローン（isEnemyDrone = false）：
//   ・敵と敵の弾を攻撃する
//   ・タグ = AllyUnit（プレイヤーの武器に攻撃されない）
//
// 敵ドローン（isEnemyDrone = true）：
//   ・プレイヤーとプレイヤーの弾を攻撃する
//   ・タグ = EnemyUnit（プレイヤーの武器に攻撃される）
public class DroneController : MonoBehaviour
{
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 外から設定される値
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    [HideInInspector] public float attackDamage   = 30f;
    [HideInInspector] public float attackRange    = 2.5f;
    [HideInInspector] public float attackCooldown = 0.8f;
    [HideInInspector] public float deploySpeed    = 10f;
    [HideInInspector] public float floatSpeed     = 0.5f;
    [HideInInspector] public float deployDistance = 2.0f;
    [HideInInspector] public float hpDecayRate    = 0.2f;
    [HideInInspector] public float maxHP          = 100f;

    // ★ 敵が使う場合にtrueにする
    [HideInInspector] public bool isEnemyDrone = false;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 内部変数
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    private enum DronePhase { Deploying, Active }
    private DronePhase phase = DronePhase.Deploying;

    private float currentHP;
    private Vector3 targetDeployPos;
    private float attackTimer = 0f;

    [Header("=== 攻撃ライン設定 ===")]
    public float lineDuration = 0.12f;
    public Color lineColor    = Color.red;
    public float lineWidth    = 0.05f;

    [Header("=== 見た目設定 ===")]
    [Tooltip("攻撃範囲を示す円のオブジェクト（省略可）")]
    public GameObject rangeCircleObject;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 起動時の処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Start()
    {
        currentHP = maxHP;

        // ★ タグを自動設定する
        // 敵版 → EnemyUnit（プレイヤーの武器の標的になる）
        // 味方版 → AllyUnit（プレイヤーの武器の標的にならない）
        gameObject.tag = isEnemyDrone ? "EnemyUnit" : "AllyUnit";

        if (rangeCircleObject != null)
        {
            float diameter = attackRange * 2f;
            rangeCircleObject.transform.localScale =
                new Vector3(diameter, diameter, 1f);
            rangeCircleObject.SetActive(true);
        }

        string type = isEnemyDrone ? "敵の" : "味方の";
        Debug.Log($"🤖 {type}ドローン召喚！ " +
                  $"HP:{maxHP} 攻撃範囲:{attackRange} " +
                  $"タグ:{gameObject.tag}");
    }

    // 展開先の目標位置を外から設定してもらう
    public void SetDeployTarget(Vector3 target)
    {
        targetDeployPos = target;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 毎フレームの処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Update()
    {
        switch (phase)
        {
            case DronePhase.Deploying:
                UpdateDeploying();
                break;
            case DronePhase.Active:
                UpdateActive();
                break;
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // フェーズ1：展開中
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void UpdateDeploying()
    {
        transform.position = Vector3.MoveTowards(
            transform.position,
            targetDeployPos,
            deploySpeed * Time.deltaTime);

        float dist = Vector3.Distance(
            transform.position, targetDeployPos);

        if (dist < 0.1f)
        {
            transform.position = targetDeployPos;
            phase = DronePhase.Active;
            Debug.Log("🤖 ドローン展開完了！ 戦闘モードに移行");
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // フェーズ2：戦闘中
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void UpdateActive()
    {
        // 敵版は下（プレイヤーに近づく方向）に移動
        // 味方版は上（敵に近づく方向）に移動
        Vector3 floatDir = isEnemyDrone
            ? Vector3.down
            : Vector3.up;
        transform.position +=
            floatDir * floatSpeed * Time.deltaTime;

        // HP自然減少
        float decayAmount = maxHP * hpDecayRate * Time.deltaTime;
        TakeDamage(decayAmount);

        // 攻撃タイマー
        attackTimer += Time.deltaTime;
        if (attackTimer >= attackCooldown)
        {
            attackTimer = 0f;
            AttackNearbyTargets();
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 範囲内のターゲットを攻撃する
    // 敵版：プレイヤーとプレイヤーの弾を攻撃
    // 味方版：敵と敵の弾を攻撃
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void AttackNearbyTargets()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position, attackRange);

        int hitCount = 0;

        foreach (Collider2D hit in hits)
        {
            if (hit == null) continue;

            if (isEnemyDrone)
            {
                // ★ 敵版：プレイヤーを攻撃する
                if (hit.CompareTag("Player"))
                {
                    PlayerController player =
                        hit.GetComponent<PlayerController>();
                    if (player != null)
                    {
                        player.TakeDamage(attackDamage);
                        ShowAttackLine(hit.transform.position);
                        hitCount++;
                        Debug.Log($"🤖 敵ドローン → " +
                                  $"プレイヤーヒット！ " +
                                  $"ダメージ:{attackDamage}");
                    }
                }
                // ★ 敵版：プレイヤーの弾を迎撃する
                else
                {
                    WeaponProjectile proj =
                        hit.GetComponent<WeaponProjectile>();
                    if (proj != null && !proj.isEnemyProjectile)
                    {
                        Destroy(hit.gameObject);
                        ShowAttackLine(hit.transform.position);
                        hitCount++;
                        Debug.Log("🤖 敵ドローン → " +
                                  "プレイヤー弾を迎撃！");
                    }
                }
            }
            else
            {
                // 味方版：敵を攻撃する
                if (hit.CompareTag("Enemy"))
                {
                    EnemyController enemy =
                        hit.GetComponent<EnemyController>();
                    if (enemy != null)
                    {
                        enemy.TakeDamage(attackDamage);
                        ShowAttackLine(hit.transform.position);
                        hitCount++;
                        Debug.Log($"🤖 ドローン → " +
                                  $"敵ヒット！ ダメージ:{attackDamage}");
                    }
                }
                // 味方版：敵の弾を迎撃する
                else
                {
                    WeaponProjectile proj =
                        hit.GetComponent<WeaponProjectile>();
                    if (proj != null && proj.isEnemyProjectile)
                    {
                        Destroy(hit.gameObject);
                        ShowAttackLine(hit.transform.position);
                        hitCount++;
                        Debug.Log("🤖 ドローン → 敵弾を迎撃！");
                    }
                }
            }
        }

        if (hitCount > 0)
            Debug.Log($"🤖 ドローン攻撃：{hitCount}体/弾にヒット");
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 攻撃ラインを表示する
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void ShowAttackLine(Vector3 targetPos)
    {
        GameObject lineObj = new GameObject("AttackLine");
        LineRenderer lr = lineObj.AddComponent<LineRenderer>();
        lr.material = new Material(
            Shader.Find("Hidden/Internal-Colored"));
        lr.useWorldSpace    = true;
        lr.startColor       = lineColor;
        lr.endColor         = lineColor;
        lr.startWidth       = lineWidth;
        lr.endWidth         = lineWidth;
        lr.positionCount    = 2;
        lr.SetPosition(0, transform.position);
        lr.SetPosition(1, targetPos);
        lr.sortingLayerName = "Effect";
        lr.sortingOrder     = 10;
        Destroy(lineObj, lineDuration);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ダメージを受ける処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public void TakeDamage(float dmg)
    {
        currentHP -= dmg;
        if (currentHP <= 0f)
        {
            currentHP = 0f;
            DestroySelf();
        }
    }

    void DestroySelf()
    {
        Debug.Log("🤖 ドローン破壊！");
        HitEffectManager.PlayKillEffect(transform.position);
        Destroy(gameObject);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 弾が当たったとき
    // 敵版：プレイヤーの弾が当たったときにダメージ
    // 味方版：敵の弾が当たったときにダメージ
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void OnTriggerEnter2D(Collider2D other)
    {
        WeaponProjectile proj =
            other.GetComponent<WeaponProjectile>();
        if (proj == null) return;

        bool isHitByEnemy  = !isEnemyDrone &&  proj.isEnemyProjectile;
        bool isHitByPlayer =  isEnemyDrone && !proj.isEnemyProjectile;

        if (isHitByEnemy || isHitByPlayer)
        {
            float dmg = proj.projectileHP > 0
                ? proj.projectileHP : 10f;
            TakeDamage(dmg);
            Destroy(other.gameObject);
            Debug.Log($"🤖 ドローンが被弾！ " +
                      $"ダメージ:{dmg}  残りHP:{currentHP:F0}");
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 1f, 1f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}