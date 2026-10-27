using UnityEngine;
using System.Collections;

// ★ 呼び寄せた味方の動物（獣の呼び声をプレイヤーが使った時。2026-10-23）
//   以前はペット召喚の狼の動きのままだったので、敵の動物の見た目・動き（足・羽の部品の動き）と速さで作り直した。
//   ・敵を見つけたら、敵の動物と同じ速さで近づき、身をかがめて（ため）→飛びかかって噛む→少し下がる、をくり返す
//   ・敵がいない時は、プレイヤーの周りをうろうろついて回る
//   ・時間がたつと煙になって消える（ステージの敵には数えない）
//   ・2026-10-26：HPを持ち、近くの敵はプレイヤーより先に動物を狙う（向かう・撃つ・斬る・ひっかく）。倒されたら煙になって消える
//     HP ＝ もとの敵の動物の最大HP × 1.5（最低30）。敵の弾は動物にも当たる
public class AllyBeast : MonoBehaviour
{
    // 敵がこの距離の中に動物を見つけたら、プレイヤーより先に動物を狙う
    public const float AggroRadius = 4.5f;
    static readonly System.Collections.Generic.List<AllyBeast> all = new System.Collections.Generic.List<AllyBeast>();

    float hp, maxHp;
    float hurtFlash;
    bool dead;
    public bool Alive => !dead && this != null;

    // 敵から見て、狙う動物（radius の中でいちばん近い。いなければ null）
    public static AllyBeast Nearest(Vector3 pos, float radius = AggroRadius)
    {
        AllyBeast best = null;
        float bd = radius;
        foreach (AllyBeast b in all)
        {
            if (b == null || b.dead) continue;
            float d = Vector2.Distance(pos, b.transform.position);
            if (d <= bd) { bd = d; best = b; }
        }
        return best;
    }

    // 敵の狙う先：近くに動物がいれば動物、いなければ fallback（プレイヤー）
    public static Transform TargetFor(Vector3 pos, Transform fallback, float radius = AggroRadius)
    {
        AllyBeast b = Nearest(pos, radius);
        return b != null ? b.transform : fallback;
    }

    // 敵の攻撃を受ける
    public void TakeDamage(float damage)
    {
        if (dead || damage <= 0f) return;
        hp -= damage;
        hurtFlash = 0.15f;
        HitEffectManager.PlayNormalHit(transform.position + Vector3.up * 0.2f);
        if (hp <= 0f) { dead = true; Vanish(); }
    }

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);
    ISkillCaster owner;
    GameObject visual;
    EnemyPartsVisual parts;
    float speed, damage, life, age;
    Vector3 wander;
    float wanderTimer;
    Color glow;

    public static AllyBeast Spawn(ISkillCaster owner, GameObject animalPrefab, Vector3 pos, float damage, float life, Color glow)
    {
        if (animalPrefab == null) return null;
        GameObject root = new GameObject("AllyBeast_" + animalPrefab.name);
        root.transform.position = pos;
        root.tag = "AllyUnit";
        AllyBeast b = root.AddComponent<AllyBeast>();
        b.owner = owner;
        b.visual = EnemyVisualClone.Create(animalPrefab, pos, root.transform);   // 1フレーム後に表示される
        EnemyController ec = animalPrefab.GetComponent<EnemyController>();
        b.speed = (ec != null ? ec.moveSpeed : 2f) * 1.15f;   // 敵の動物の速さを基に、少しだけ速く
        b.damage = damage;
        b.life = life;
        b.glow = glow;
        b.maxHp = b.hp = Mathf.Max(30f, (ec != null ? ec.maxHP : 30f) * 1.5f);
        // 敵の弾が当たるように（当たり判定だけ。押し合いはしない）
        CircleCollider2D col = root.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        CircleCollider2D src = animalPrefab.GetComponent<CircleCollider2D>();
        col.radius = src != null ? src.radius : 0.3f;
        Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        RallyGlow.Attach(root.transform, 9999f, glow, 1.1f);
        return b;
    }

    IEnumerator Start()
    {
        parts = visual != null ? visual.GetComponent<EnemyPartsVisual>() : null;
        yield return null;
        yield return null;   // 見た目が表示されるのを待つ
        StartCoroutine(Brain());
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= life) { Vanish(); return; }
        // 攻撃を受けた時は赤く光る
        if (hurtFlash > 0f)
        {
            hurtFlash -= Time.deltaTime;
            if (visual != null) EnemyVisualClone.Tint(visual, hurtFlash > 0f ? new Color(1f, 0.45f, 0.45f, 1f) : Color.white);
            if (hurtFlash > 0f) return;
        }
        // 消える前の数秒は点滅
        if (life - age < 2f && visual != null)
            EnemyVisualClone.Tint(visual, Mathf.Repeat(age * 6f, 1f) < 0.5f ? new Color(1f, 1f, 1f, 0.5f) : Color.white);
    }

    IEnumerator Brain()
    {
        yield return null;
        while (true)
        {
            Transform target = owner != null ? SkillTargeting.NearestOpponent(owner, transform.position, 7f) : null;
            if (target == null) { Follow(); yield return null; continue; }

            Vector3 to = target.position - transform.position;
            if (to.magnitude > 0.9f)
            {
                Move(to.normalized * speed);
                yield return null;
                continue;
            }

            // ため（身をかがめる）→ 飛びかかる → 噛む → 下がる
            if (parts != null) parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Crouch, 0.3f, target.position);
            yield return new WaitForSeconds(0.25f);
            if (target == null) continue;
            Vector3 from = transform.position;
            Vector3 dir = (target.position - from).normalized;
            for (float t = 0f; t < 0.16f; t += Time.deltaTime)
            {
                Move(dir * speed * 4f);
                yield return null;
            }
            foreach (Component c in SkillEffects.OpponentsIn(owner, transform.position, 0.9f))
            {
                SkillEffects.Damage(c, damage);
                SkillEffects.Push(c, dir, 0.6f);
            }
            SkillParticles.Burst(transform.position + Vector3.up * 0.2f, glow, 10, 2.5f, 0.3f, 0.1f);
            for (float t = 0f; t < 0.2f; t += Time.deltaTime)
            {
                Move(-dir * speed * 1.5f);
                yield return null;
            }
            yield return new WaitForSeconds(0.45f);
        }
    }

    // プレイヤーの周りを、ときどき行き先を変えながらうろうろ
    void Follow()
    {
        Vector3 center = owner != null && owner.IsAlive ? owner.Position : transform.position;
        wanderTimer -= Time.deltaTime;
        if (wanderTimer <= 0f)
        {
            wanderTimer = Random.Range(0.8f, 1.6f);
            wander = (Vector3)(Random.insideUnitCircle * 1.6f) + Vector3.up * 0.6f;
        }
        Vector3 to = center + wander - transform.position;
        if (to.magnitude > 0.2f) Move(to.normalized * speed * Mathf.Clamp01(to.magnitude / 1.5f));
    }

    void Move(Vector3 v)
    {
        transform.position += v * Time.deltaTime;
        EnemyVisualClone.Face(visual, v.x);
    }

    void Vanish()
    {
        dead = true;
        SkillParticles.Burst(transform.position + Vector3.up * 0.3f, new Color(0.9f, 0.9f, 0.95f, 0.6f), 18, 2f, 0.6f, 0.2f, -0.2f);
        Destroy(gameObject);
    }
}
