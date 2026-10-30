using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 3章：発破筒（2026-10-30）
//   筒が山なりに飛んで、狙った所に落ちる → 導火線が火花を散らして fuse 秒 → 大爆発
//   爆風は相手に当たり、相手の弾も消す。落ちた所に赤い輪が出る（よけられる）
//   プレイヤーの筒は敵に、敵の筒はプレイヤーに当たる
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class FuseBomb : MonoBehaviour
{
    Vector3 from, to;
    float flight, fuse, radius, damage, breakRate, t;
    bool critical, byPlayer, landed;
    WeaponElement element;
    List<UniqueEffect> effects;
    SpriteRenderer sr;
    float spin;

    static readonly Color Fire = new Color(1f, 0.55f, 0.2f, 0.9f);

    public static void Throw(Vector3 from, Vector3 to, float speed, float fuse, float radius, float damage, float breakRate,
        bool critical, WeaponElement element, Sprite sprite, Vector3 scale, bool byPlayer, List<UniqueEffect> effects = null)
    {
        from.z = 0f; to.z = 0f;
        GameObject go = new GameObject(byPlayer ? "FuseBomb" : "FuseBomb_Enemy");
        go.transform.position = from;
        FuseBomb b = go.AddComponent<FuseBomb>();
        b.from = from; b.to = to;
        b.flight = Mathf.Clamp(Vector2.Distance(from, to) / Mathf.Max(1f, speed), 0.25f, 1.1f);
        b.fuse = fuse; b.radius = radius; b.damage = damage; b.breakRate = breakRate;
        b.critical = critical; b.byPlayer = byPlayer; b.element = element; b.effects = effects;
        b.sr = go.AddComponent<SpriteRenderer>();
        b.sr.sprite = sprite;
        RenderLayers.Set(b.sr, "Effect");
        b.sr.sortingOrder = 30;
        go.transform.localScale = scale;
        b.spin = Random.Range(500f, 720f) * (Random.value < 0.5f ? -1f : 1f);
    }

    void Update()
    {
        t += Time.deltaTime;
        if (!landed)
        {
            float k = Mathf.Clamp01(t / flight);
            Vector3 p = Vector3.Lerp(from, to, k);
            p.y += Mathf.Sin(k * Mathf.PI) * Mathf.Min(1.6f, Vector2.Distance(from, to) * 0.35f);   // 山なり
            transform.position = p;
            transform.Rotate(0f, 0f, spin * Time.deltaTime);
            if (k >= 1f) Land();
            return;
        }
        // 導火線：火花が散り、筒が赤く明滅して、だんだん速くなる
        float left = fuse - t;
        float beat = Mathf.Sin(t * Mathf.Lerp(8f, 30f, 1f - Mathf.Clamp01(left / fuse)));
        if (sr != null) sr.color = Color.Lerp(Color.white, new Color(1f, 0.45f, 0.3f), 0.5f + 0.5f * beat);
        if (Random.value < 0.5f)
            SkillParticles.Burst(transform.position + new Vector3(0.1f, 0.2f, 0f), new Color(1f, 0.85f, 0.4f, 1f), 1, 1.2f, 0.25f, 0.06f);
        if (left <= 0f) Explode();
    }

    void Land()
    {
        landed = true;
        t = 0f;
        transform.position = to;
        transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-30f, 30f));
        SkillParticles.Burst(to, new Color(0.7f, 0.6f, 0.5f, 0.8f), 6, 1.5f, 0.3f, 0.08f, 3f);
        // 爆発する範囲を、赤い輪で知らせる
        SkillFx.Burst(to, radius * 2f, radius * 2f, new Color(1f, 0.3f, 0.2f, byPlayer ? 0.25f : 0.45f), fuse);
    }

    void Explode()
    {
        Vector3 p = transform.position;
        SkillFx.Burst(p, 0.4f, radius * 2.2f, Fire, 0.4f, SkillFx.Glow);
        SkillFx.Burst(p, 0.3f, radius * 2.4f, new Color(1f, 0.85f, 0.5f, 0.85f), 0.35f);
        SkillParticles.Burst(p, Fire, 30, 5f, 0.55f, 0.16f);
        SkillParticles.Burst(p, new Color(0.35f, 0.3f, 0.28f, 0.8f), 14, 2.5f, 0.8f, 0.2f, -1f);
        CameraShake.Shake(0.14f, 0.22f);
        Sound.PlayFirst("explosion", Sound.EnemyHit, 1f);

        // 爆風は相手の弾を消す
        for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
        {
            WeaponProjectile w = WeaponProjectile.Active[i];
            if (w == null || w.isEnemyProjectile != byPlayer) continue;
            if (Vector2.Distance(w.transform.position, p) > radius) continue;
            SkillParticles.Burst(w.transform.position, Fire, 4, 1.5f, 0.2f, 0.07f);
            Destroy(w.gameObject);
        }

        if (byPlayer)
        {
            foreach (EnemyController e in new List<EnemyController>(EnemyController.Active))
            {
                if (e == null || e.IsDeadNow || e.IsCharmed) continue;
                if (Vector2.Distance(e.transform.position, p) > radius) continue;
                e.TakeDamage(damage, breakRate, critical, element);
                e.OnMeleeHit(e.transform.position - p, critical, 2f);
                if (effects == null) continue;
                foreach (UniqueEffect u in effects)
                {
                    if (u.effectType == UniqueEffectType.SlowEnemy) e.ApplySlow(u.effectValue, u.duration);
                    else if (u.effectType == UniqueEffectType.DefenseDown) e.ApplyDefenseDown(u.effectValue, u.duration);
                }
            }
        }
        else
        {
            GameObject pl = GameObject.FindGameObjectWithTag("Player");
            PlayerController pc = pl != null ? pl.GetComponent<PlayerController>() : null;
            if (pc != null && Vector2.Distance(pc.transform.position, p) <= radius) pc.TakeDamage(damage, element);
        }
        Destroy(gameObject);
    }
}
