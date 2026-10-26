using UnityEngine;

// ペット共通の基底クラス
// 全てのペットはこのクラスを継承して作る
//
// 味方ペット（isEnemyPet = false）：
//   ・敵を追いかけて攻撃する
//   ・タグ = AllyUnit（プレイヤーの武器に攻撃されない）
//   ・敵の体当たりでダメージを受ける
//
// 敵ペット（isEnemyPet = true）：
//   ・プレイヤーを追いかけて攻撃する
//   ・タグ = EnemyUnit（プレイヤーの武器の標的になる）
public abstract class PetBase : MonoBehaviour
{
    // ★ 2026-10-26：いる数（0なら、武器が毎フレームタグで探さなくて済む）
    public static int Count { get; private set; }
    void OnEnable() => Count++;
    void OnDisable() => Count--;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 外から設定される値
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    [HideInInspector] public float attackDamage = 20f;
    [HideInInspector] public float maxHP        = 100f;

    // ★ 敵が使う場合にtrueにする
    [HideInInspector] public bool isEnemyPet = false;

    [Tooltip("秒間HP自然減少率\n" +
             "例：0.05 = 秒間5%減（20秒で消える）\n" +
             "例：0.10 = 秒間10%減（10秒で消える）")]
    public float hpDecayRate = 0.05f;

    [Tooltip("この距離より遠い敵は無視する（プレイヤー中心）\n" +
             "0にすると制限なし\nデフォルト：8")]
    public float actionRadius = 8f;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 内部変数
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    protected float currentHP;
    protected GameObject currentTarget;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 起動時の処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    protected virtual void Start()
    {
        currentHP = maxHP;

        // ★ タグを自動設定する
        // 敵版 → EnemyUnit（プレイヤーの武器の標的になる）
        // 味方版 → AllyUnit（プレイヤーの武器の標的にならない）
        gameObject.tag = isEnemyPet ? "EnemyUnit" : "AllyUnit";

        string type = isEnemyPet ? "敵の" : "味方の";
        Debug.Log($"🐾 {type}ペット召喚！ " +
                  $"HP:{maxHP} 秒間減少率:{hpDecayRate * 100}% " +
                  $"タグ:{gameObject.tag}");
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 毎フレームの処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    protected virtual void Update()
    {
        // HP自然減少
        float decayAmount = maxHP * hpDecayRate * Time.deltaTime;
        TakeDamage(decayAmount);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ダメージを受ける
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public void TakeDamage(float dmg)
    {
        currentHP -= dmg;
        if (currentHP <= 0f)
        {
            currentHP = 0f;
            Die();
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 消滅処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    protected virtual void Die()
    {
        Debug.Log("🐾 ペット消滅！");
        HitEffectManager.PlayKillEffect(transform.position);
        Destroy(gameObject);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 弾が当たったとき（子クラスでオーバーライド可能）
    // 味方版：敵の弾が当たったらダメージ
    // 敵版：プレイヤーの弾が当たったらダメージ
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    protected virtual void OnTriggerEnter2D(Collider2D other)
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
            Debug.Log($"🐾 ペットが被弾！ " +
                      $"ダメージ:{dmg}  残りHP:{currentHP:F0}");
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 一番近い敵を探す（子クラスから使える共通メソッド）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    protected GameObject FindNearestEnemy()
    {
        GameObject playerObj =
            GameObject.FindGameObjectWithTag("Player");
        Vector3 center = playerObj != null
            ? playerObj.transform.position
            : transform.position;

        GameObject[] enemies =
            GameObject.FindGameObjectsWithTag("Enemy");

        GameObject nearest = null;
        float minDist = float.MaxValue;

        foreach (GameObject enemy in enemies)
        {
            if (enemy == null) continue;

            float distFromPlayer = Vector2.Distance(
                center, enemy.transform.position);
            if (actionRadius > 0 &&
                distFromPlayer > actionRadius) continue;

            float dist = Vector2.Distance(
                transform.position, enemy.transform.position);
            if (dist < minDist)
            {
                minDist = dist;
                nearest = enemy;
            }
        }
        return nearest;
    }
}