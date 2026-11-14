using UnityEngine;
using System.Collections.Generic;

// ★ 幻の猪：まっすぐ走り、通った相手にダメージ＋はじき飛ばす（1体につき1回）
public class PhantomBoar : MonoBehaviour
{
    ISkillCaster owner;
    Vector2 dir;
    float speed, length, hitRadius, damage, knockback, moved, stun;
    bool shockwave;
    Color color;
    SpriteRenderer sr;
    readonly HashSet<Component> hits = new HashSet<Component>();

    public void Setup(ISkillCaster owner, Vector2 dir, float speed, float length, float hitRadius,
                      float damage, float knockback, bool shockwave, Sprite sprite, float size, Color color, float stun = 0f)
    {
        this.owner = owner; this.dir = dir; this.speed = speed; this.length = length;
        this.hitRadius = hitRadius; this.damage = damage; this.knockback = knockback; this.stun = stun;
        this.shockwave = shockwave; this.color = color;
        sr = SkillFx.Make("Body", sprite != null ? sprite : SkillFx.Glow, transform.position, size, color, "Effect", 4, transform);
        if (sr != null && dir.x < 0f) sr.flipX = true; // 走る向きを向く（絵は右向き前提）
    }

    void Update()
    {
        float step = speed * Time.deltaTime;
        transform.position += (Vector3)(dir * step);
        moved += step;

        // 残像
        if (Random.value < 0.5f && sr != null)
            SkillFx.Burst(transform.position, 0.6f, 1f, SkillFx.A(color, 0.35f), 0.25f, SkillFx.Glow, "Effect", 3);

        foreach (Component c in SkillEffects.OpponentsIn(owner, transform.position, hitRadius))
        {
            if (hits.Contains(c)) continue;
            hits.Add(c);
            SkillEffects.Damage(owner, c, damage);
            SkillEffects.Push(c, dir, knockback);
            if (stun > 0f) SkillEffects.Stun(owner, c, stun);   // ★ 2026-11-13 通った敵をすくませる（ボスは半分）
            HitEffectManager.PlayNormalHit(SkillEffects.PosOf(c));
            SkillParticles.Burst(SkillEffects.PosOf(c), color, 10, 3f, 0.4f, 0.14f);
            CameraShake.Shake(0.06f, 0.1f);
        }

        if (moved >= length)
        {
            if (shockwave) Shockwave(owner, transform.position, damage * 0.5f, color);
            Destroy(gameObject);
        }
    }

    // Lv5：止まった所で衝撃波
    public static void Shockwave(ISkillCaster owner, Vector3 pos, float damage, Color color)
    {
        SkillFx.Burst(pos, 0.4f, 3f, color, 0.4f);
        foreach (Component c in SkillEffects.OpponentsIn(owner, pos, 1.5f))
        {
            SkillEffects.Damage(owner, c, damage);
            SkillEffects.Push(c, (SkillEffects.PosOf(c) - pos), 2f);
        }
    }
}
