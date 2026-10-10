using UnityEngine;

// 範囲攻撃をするタイプの敵が使うスクリプト
// EnemyControllerと併用してアタッチする
public class EnemyAreaAttack : MonoBehaviour
{
    [Header("=== 範囲攻撃設定 ===")]
    [Tooltip("攻撃間隔（秒）")]
    public float attackCooldown = 4f;

    [Tooltip("攻撃範囲の半径")]
    public float attackRadius = 2f;

    [Tooltip("攻撃力")]
    public float attackPower = 15f;

    [Tooltip("予告を表示してから実際に発動するまでの時間（秒）")]
    public float warningDuration = 1f;

    [Header("=== 射程設定 ===")]
    [Tooltip("この距離以内にプレイヤーが来たら攻撃する\n" +
             "0以下にすると無制限になる（非推奨）")]
    public float attackTriggerRange = 5f;

    [Header("=== 予告エフェクト ===")]
    [Tooltip("地面に表示する予告円のPrefab")]
    public GameObject warningIndicatorPrefab;

    [Header("=== 攻撃エフェクト ===")]
    [Tooltip("実際に発動した時に表示するエフェクトのPrefab")]
    public GameObject attackEffectPrefab;

    private float attackTimer = 0f;
    private Transform player;

    void Start()
    {
        GameObject playerObj =
            GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            player = playerObj.transform;

        // ★ 親オブジェクトの EnemyController から basePower を加算
        EnemyController enemyCtrl =
            GetComponentInParent<EnemyController>();
        if (enemyCtrl != null)
            attackPower += enemyCtrl.BasePower;

        attackTimer = Random.Range(0f, attackCooldown);
    }

    void Update()
    {
        if (player == null) return;

        // ★ 射程チェック：範囲外なら攻撃しない
        if (attackTriggerRange > 0)
        {
            float dist = Vector2.Distance(
                transform.position, player.position);
            if (dist > attackTriggerRange) return;
        }

        attackTimer += Time.deltaTime;

        if (attackTimer >= attackCooldown)
        {
            attackTimer = 0f;
            FireAreaAttack();
        }
    }

    void FireAreaAttack()
    {
        Vector3 targetPos = player.position;

        AreaAttackExecutor.Execute(
            this,
            targetPos,
            attackRadius,
            warningDuration,
            attackPower,
            0f,
            AreaAttackCaster.Enemy,
            warningIndicatorPrefab,
            attackEffectPrefab);
    }
}