using UnityEngine;

// ★ 2026-11-13 作り直し：敵が落とすコイン。敵のパーツ（EnemyDeathEffect）と同じ動きで弾ける
//   1) 弾ける：上へ跳ね上がって落ち、地面で1〜2回小さく弾み、回りながら転がって止まる
//   2) 止まってから少し待つ（attractDelay）
//   3) 吸い込み：初速は遅く、だんだん加速してプレイヤーへ（attractSpeed が最高速）
//   ゴールドは敵を倒した瞬間（EnemyController.Die）に加算済みなので、コインは見た目だけ
public class DropItem : MonoBehaviour
{
    [Header("=== 設定 ===")]
    public float scatterForce  = 3.5f;  // 弾ける勢い（横の速さと跳ね上がる高さ）
    public float friction      = 7f;    // 転がる時の減速
    public float attractDelay  = 0.5f;  // 止まってから吸い込みが始まるまでの秒数
    public float attractSpeed  = 14f;   // 吸い込みの最高速
    public float collectRadius = 0.3f;  // 収集判定の距離
    public float gravity       = 9f;
    public float accelSeconds  = 0.9f;  // 吸い込みが最高速になるまでの秒数

    // ドロップの種類
    public enum DropType { Gold, Treasure }
    public DropType dropType = DropType.Gold;

    Transform player;
    Vector3 velocity;      // x,y は地面の上の速さ。空中は y に上向きの速さを足して見せる
    float groundY;         // 落ち着く高さ（この y に来たら地面）
    float spin;
    int bounces;
    bool landed, stopped, attracting, collected;
    float stoppedAt, attractStart;

    void Start()
    {
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null) Destroy(rb);
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        // 体の中心から外へ、少し上向きに弾く（パーツと同じ）
        Vector2 dir = Random.insideUnitCircle.normalized;
        float power = scatterForce * Random.Range(0.7f, 1.2f);
        // ★ 2026-11-13 控えめに：倒れた所の周り（半径 0.5 ほど）に止まる。横は弱く、跳ねは低く
        velocity = new Vector3(dir.x * power * 0.45f, Mathf.Abs(dir.y) * power * 0.15f + Random.Range(1.3f, 2.0f), 0f);   // 跳ねは少し高め
        groundY = transform.position.y + Random.Range(-0.25f, 0.1f);
        spin = Random.Range(-540f, 540f);
    }

    void Update()
    {
        if (collected) return;
        float dt = Time.deltaTime;
        Transform t = transform;

        if (!landed)
        {
            // 空中：放物線で落ち、地面で弾む
            velocity.y -= gravity * dt;
            t.position += velocity * dt;
            t.Rotate(0f, 0f, spin * dt);
            if (t.position.y <= groundY && velocity.y < 0f)
            {
                t.position = new Vector3(t.position.x, groundY, t.position.z);
                if (bounces < 2 && -velocity.y > 0.8f)
                {
                    velocity = new Vector3(velocity.x * 0.6f, -velocity.y * 0.45f, 0f);
                    spin *= 0.5f;
                    bounces++;
                }
                else
                {
                    landed = true;
                    velocity.y = 0f;
                }
            }
            return;
        }

        if (!stopped)
        {
            // 地面：転がって減速
            velocity.x = Mathf.MoveTowards(velocity.x, 0f, friction * dt);
            t.position += new Vector3(velocity.x * dt, 0f, 0f);
            t.Rotate(0f, 0f, velocity.x * 160f * dt);   // 転がる向きに回る
            if (Mathf.Abs(velocity.x) < 0.05f) { stopped = true; stoppedAt = Time.time; }
            return;
        }

        if (player == null) return;
        if (!attracting)
        {
            if (Time.time - stoppedAt < attractDelay) return;
            attracting = true; attractStart = Time.time;
        }

        // 吸い込み：初速は遅く、だんだん加速（2乗で立ち上がる）
        float k = Mathf.Clamp01((Time.time - attractStart) / Mathf.Max(0.05f, accelSeconds));
        float speed = Mathf.Lerp(0.6f, attractSpeed, k * k);
        t.position = Vector2.MoveTowards(t.position, player.position, speed * dt);
        t.Rotate(0f, 0f, 360f * dt);
        if (Vector2.Distance(t.position, player.position) <= collectRadius) Collect();
    }

    // 宝箱としてセットする
    public void SetTreasure() => dropType = DropType.Treasure;

    void Collect()
    {
        if (collected) return;
        collected = true;
        Destroy(gameObject);
    }
}
