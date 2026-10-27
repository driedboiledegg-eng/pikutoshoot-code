using UnityEngine;

public class DropItem : MonoBehaviour
{
    [Header("=== 設定 ===")]
    public float scatterForce  = 5f;   // 散らばる初速
    public float friction      = 3f;   // 減速の強さ
    public float attractDelay  = 0.8f; // 引き寄せ開始までの秒数
    public float attractSpeed  = 5f;   // 引き寄せ速度
    public float collectRadius = 0.3f; // 収集判定の距離

    // ドロップの種類
    public enum DropType { Gold, Treasure }
    public DropType dropType = DropType.Gold;

    // 内部変数
    private Transform player;
    private Vector2 velocity;          // 自前で速度管理
    private float timer = 0f;
    private bool isAttracting = false;
    private bool isCollected  = false;

    void Start()
    {
        // Rigidbody2Dは使わず自前で動かす
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null) Destroy(rb); // あれば削除

        // プレイヤーを探す
        GameObject playerObj =
            GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            player = playerObj.transform;

        // ランダムな方向に初速を与える
        Vector2 randomDir = new Vector2(
            Random.Range(-1f, 1f),
            Random.Range(-1f, 1f)).normalized;
        velocity = randomDir * scatterForce;
    }

    void Update()
    {
        if (isCollected) return;
        if (player == null) return;

        timer += Time.deltaTime;

        if (!isAttracting)
        {
            // ===== 散らばり〜減速フェーズ =====

            // 摩擦で徐々に減速
            velocity = Vector2.MoveTowards(
                velocity, Vector2.zero,
                friction * Time.deltaTime);

            // 速度に従って移動
            transform.position +=
                (Vector3)velocity * Time.deltaTime;

            // 引き寄せ開始タイミング
            if (timer >= attractDelay)
            {
                isAttracting = true;
                velocity = Vector2.zero;
            }
        }
        else
        {
            // ===== 引き寄せフェーズ =====

            // だんだん加速しながらプレイヤーへ
            attractSpeed += 8f * Time.deltaTime;

            transform.position = Vector2.MoveTowards(
                transform.position,
                player.position,
                attractSpeed * Time.deltaTime);

            // プレイヤーに近づいたら収集
            float dist = Vector2.Distance(
                transform.position, player.position);
            if (dist <= collectRadius)
                Collect();
        }
    }

    // 宝箱としてセットする
    public void SetTreasure()
    {
        dropType = DropType.Treasure;
    }

    // 収集された時の処理
    // ★ ゴールドは敵を倒した瞬間（EnemyController.Die）に加算済みなので、
    //   コインは回収の見た目だけを担当する
    void Collect()
    {
        if (isCollected) return;
        isCollected = true;

        Destroy(gameObject);
    }
}