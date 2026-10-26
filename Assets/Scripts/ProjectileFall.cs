using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 防がれた弾が、軌道をそらされて回りながら床に落ちる（2026-10-26）
//   盾・防御武器で防がれた時、弾どうしが打ち消し合った時（両方）に使う。
//   弾の当たり判定と動きを止め、はじかれた向きへ跳ねて回り、床で止まって薄れて消える。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ProjectileFall : MonoBehaviour
{
    Vector3 velocity;
    float spin, age, groundY, hop;
    SpriteRenderer[] renderers;
    const float FlyTime = 0.45f, LieTime = 0.35f, FadeTime = 0.3f;

    // from：はじいた物の位置（そこから離れる向きへ飛ぶ）
    public static void Drop(WeaponProjectile proj, Vector3 from)
    {
        if (proj == null || proj.GetComponent<ProjectileFall>() != null) return;
        GameObject g = proj.gameObject;
        foreach (Collider2D c in g.GetComponentsInChildren<Collider2D>()) c.enabled = false;
        foreach (TrailRenderer t in g.GetComponentsInChildren<TrailRenderer>()) t.emitting = false;
        foreach (ParticleSystem p in g.GetComponentsInChildren<ParticleSystem>())
            p.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        proj.enabled = false;   // 自分では動かない・当たらない

        Sound.Play(Sound.BulletFall, 0.6f, null, 0.06f);   // はじかれた音
        ProjectileFall f = g.AddComponent<ProjectileFall>();
        Vector2 away = (Vector2)(g.transform.position - from);
        if (away.sqrMagnitude < 0.0001f) away = Random.insideUnitCircle;
        away = Quaternion.Euler(0f, 0f, Random.Range(-40f, 40f)) * away.normalized;
        f.velocity = (Vector3)(away * Random.Range(2.2f, 3.4f));
        f.spin = Random.Range(600f, 1000f) * (Random.value < 0.5f ? -1f : 1f);
        f.groundY = g.transform.position.y;
        f.renderers = g.GetComponentsInChildren<SpriteRenderer>();
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age < FlyTime)
        {
            // 跳ねて飛ぶ（上へ少し浮いて落ちる）。回りながら、だんだん遅くなる
            float k = age / FlyTime;
            velocity *= Mathf.Max(0f, 1f - 3f * Time.deltaTime);
            float h = Mathf.Sin(k * Mathf.PI) * 0.35f;
            transform.position += velocity * Time.deltaTime + Vector3.up * (h - hop);
            hop = h;
            transform.Rotate(0f, 0f, spin * (1f - k * 0.7f) * Time.deltaTime);
            return;
        }
        // 床に横たわり、薄れて消える
        float t = age - FlyTime - LieTime;
        if (t <= 0f) return;
        float a = 1f - t / FadeTime;
        if (renderers != null)
            foreach (SpriteRenderer r in renderers)
                if (r != null) { Color c = r.color; c.a = Mathf.Min(c.a, a); r.color = c; }
        if (a <= 0f) Destroy(gameObject);
    }
}
