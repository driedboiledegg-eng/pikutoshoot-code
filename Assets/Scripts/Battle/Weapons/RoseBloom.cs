using UnityEngine;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 咲いた薔薇（2026-10-29。咲き種の魔導書。WeaponData.bloomFrames）
//   種の弾が敵か敵の弾に当たった所で止まり、薔薇が咲く。咲いている間（bloomDuration 秒）：
//   ・障壁：半径に入った相手の弾を打ち消す（属性の決まりどおり。魔法の守りなので、物理の弾は通す）
//   ・とげ：半径の中の相手に、0.5秒ごとに少しダメージ（弾のダメージ × bloomDamageRate）
//   プレイヤーが咲かせた花は敵に、敵が咲かせた花はプレイヤーに効く。
//   見た目：種 → 芽 → つぼみ → 半分 → 満開（0.35秒）、足元に茨の輪。終わると花びらが散って消える
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class RoseBloom : MonoBehaviour
{
    const float GrowTime = 0.35f, FadeTime = 0.3f, Tick = 0.5f;
    static readonly Color RingTint = new Color(1f, 0.55f, 0.8f, 0.75f);

    WeaponData data;
    bool enemySide;
    float tickDamage;
    float blockHP;             // ★ 2026-11-08 防ぐ力（一撃×守りの倍率）。弾を消すたび弾HP分減り、尽きると枯れる
    WeaponElement element;
    float age, tickTimer;
    SpriteRenderer flower, ring;
    float flowerScale = 1f;

    public static void Spawn(Vector3 pos, WeaponData data, float damage, WeaponElement element, bool enemySide)
    {
        if (data == null || !data.HasBloom) return;
        GameObject g = new GameObject("RoseBloom");
        g.transform.position = new Vector3(pos.x, pos.y, 0f);
        RoseBloom b = g.AddComponent<RoseBloom>();
        b.data = data;
        b.enemySide = enemySide;
        b.element = element;
        b.tickDamage = Mathf.Max(1f, damage * data.bloomDamageRate);
        b.blockHP = damage * Mathf.Max(1f, data.blockMultiplier);
        b.Build();
    }

    float Radius => data.bloomRadius;

    void Build()
    {
        // 茨の輪（足元。半径に合わせて広げる）
        if (data.bloomRing != null)
        {
            ring = Child("Ring", data.bloomRing, "Shadow", 3);
            float w = Mathf.Max(0.01f, data.bloomRing.bounds.size.x);
            float s = Radius * 2f / w;
            ring.transform.localScale = new Vector3(s, s, 1f);
            Center(ring);
            ring.color = new Color(RingTint.r, RingTint.g, RingTint.b, 0f);
        }
        // 花（満開の絵が半径の1.2倍くらいの幅になる大きさ）
        Sprite full = data.bloomFrames[data.bloomFrames.Length - 1];
        flowerScale = full != null ? Radius * 1.2f / Mathf.Max(0.01f, full.bounds.size.x) : 1f;
        flower = Child("Flower", data.bloomFrames[0], "Effect", 4);
        flower.transform.localScale = new Vector3(flowerScale, flowerScale, 1f);
        Center(flower);
        SkillParticles.Burst(transform.position + Vector3.up * 0.1f, new Color(1f, 0.6f, 0.75f, 0.9f), 14, 2.5f, 0.5f, 0.1f);
    }

    SpriteRenderer Child(string name, Sprite sprite, string layer, int order)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(transform, false);
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        RenderLayers.Set(sr, layer);
        sr.sortingOrder = order;
        return sr;
    }

    // 絵のピボット（足元）に関係なく、絵の真ん中を花の位置に合わせる
    static void Center(SpriteRenderer sr)
    {
        if (sr.sprite == null) return;
        Vector3 c = sr.sprite.bounds.center;
        Vector3 s = sr.transform.localScale;
        sr.transform.localPosition = new Vector3(-c.x * s.x, -c.y * s.y, 0f);
    }

    void Update()
    {
        age += Time.deltaTime;
        float life = data.bloomDuration;

        // 咲く（コマ送り）
        int n = data.bloomFrames.Length;
        int frame = Mathf.Min(n - 1, Mathf.FloorToInt(age / GrowTime * n));
        if (flower.sprite != data.bloomFrames[frame]) { flower.sprite = data.bloomFrames[frame]; Center(flower); }

        // 輪：咲くと濃くなり、ゆっくり脈打つ。終わり際に薄れる
        float fade = age > life ? Mathf.Clamp01(1f - (age - life) / FadeTime) : 1f;
        if (ring != null)
        {
            float a = Mathf.Clamp01(age / GrowTime) * (0.55f + 0.2f * Mathf.Sin(age * 5f)) * fade;
            ring.color = new Color(RingTint.r, RingTint.g, RingTint.b, a);
        }
        flower.color = new Color(1f, 1f, 1f, fade);

        if (age <= life)
        {
            BlockProjectiles();
            if ((tickTimer -= Time.deltaTime) <= 0f) { tickTimer = Tick; Hurt(); }
        }
        else if (age > life + FadeTime)
        {
            Scatter();
            Destroy(gameObject);
        }
    }

    // 障壁：相手の弾を打ち消す（魔法の守りの決まり。物理の弾は通す）
    void BlockProjectiles()
    {
        Vector3 c = transform.position;
        float r2 = Radius * Radius;
        for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
        {
            WeaponProjectile p = WeaponProjectile.Active[i];
            if (p == null || !p.enabled || p.isEnemyProjectile != !enemySide) continue;
            if (((Vector2)(p.transform.position - c)).sqrMagnitude > r2) continue;
            if (WeaponAttributeSystem.GetResult(p.element, element, WeaponType.Defense) != CollisionResult.Cancel) continue;
            // ★ 2026-11-08 守りの計算：防ぐ力が足りなければ弾を削るだけで、花は枯れる
            if (blockHP < p.projectileHP)
            {
                p.projectileHP -= blockHP;
                blockHP = 0f;
                HitEffectManager.PlayClashEffect(p.transform.position);
                age = Mathf.Max(age, data.bloomDuration);   // 枯れる
                return;
            }
            blockHP -= p.projectileHP;
            HitEffectManager.PlayClashEffect(p.transform.position);
            if (!enemySide) BattleEvents.RaisePlayerBlocked(p.transform.position);
            ProjectileFall.Drop(p, c);
            if (blockHP <= 0f) { age = Mathf.Max(age, data.bloomDuration); return; }
        }
    }

    // とげ：中の相手に少しダメージ
    void Hurt()
    {
        Vector3 c = transform.position;
        if (enemySide)
        {
            PlayerController pl = PlayerController.Current;
            if (pl != null && Vector2.Distance(pl.transform.position, c) <= Radius) pl.TakeDamage(tickDamage, element);
            return;
        }
        List<EnemyController> hit = new List<EnemyController>();
        foreach (EnemyController e in EnemyController.Active)
            if (e != null && !e.IsDeadNow && !e.IsCharmed && Vector2.Distance(e.transform.position, c) <= Radius) hit.Add(e);
        foreach (EnemyController e in hit)
            if (e != null) e.TakeDamage(tickDamage, 0f, false, element);
    }

    // 終わる時：花びらが散る
    void Scatter()
    {
        if (data.bloomPetals == null || data.bloomPetals.Length == 0) return;
        for (int i = 0; i < 4; i++)
        {
            Sprite s = data.bloomPetals[i % data.bloomPetals.Length];
            if (s == null) continue;
            GameObject g = new GameObject("RosePetal");
            g.transform.position = transform.position + (Vector3)(Random.insideUnitCircle * Radius * 0.4f);
            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            RenderLayers.Set(sr, "Effect");
            sr.sortingOrder = 5;
            g.transform.localScale = Vector3.one * flowerScale;
            g.AddComponent<RosePetal>().velocity = Random.insideUnitCircle.normalized * Random.Range(0.6f, 1.2f) + Vector2.up * 0.3f;
        }
    }
}

// 散る花びら：ゆっくり回りながら流れて薄れる
public class RosePetal : MonoBehaviour
{
    public Vector2 velocity;
    float age;
    float spin;   // ★ 2026-10-29 乱数は Start で決める（初期値で Random を呼ぶと Unity のエラーになる）
    SpriteRenderer sr;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        spin = Random.Range(-180f, 180f);
    }

    void Update()
    {
        age += Time.deltaTime;
        transform.position += (Vector3)(velocity * Time.deltaTime);
        velocity *= 1f - Time.deltaTime * 1.5f;
        transform.Rotate(0f, 0f, spin * Time.deltaTime);
        if (sr != null) sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - age / 0.8f));
        if (age > 0.8f) Destroy(gameObject);
    }
}
