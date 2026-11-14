using UnityEngine;

// ★ 小さな鴉：弧を描いて相手へ飛び、つついて、飛び去る
public class CrowPeck : MonoBehaviour
{
    ISkillCaster owner;
    Component target;
    float damage, slow, slowTime, delay, t;
    float takenMul; bool pecked;
    Vector3 start, lastTargetPos, away;
    float side;
    SpriteRenderer sr;
    const float FlyTime = 0.9f, LeaveTime = 0.8f;  // ★ 2026-10-22 見えるようにゆっくり

    //   takenMul：つつかれた相手が3秒間受けるダメージの倍率（1 なら無し）
    public void Setup(ISkillCaster owner, Component target, float damage, float slow, float slowTime,
                      float takenMul, Sprite sprite, float size, float delay)
    {
        this.owner = owner; this.target = target; this.damage = damage;
        this.slow = slow; this.slowTime = slowTime; this.takenMul = takenMul; this.delay = delay;
        start = transform.position;
        lastTargetPos = SkillEffects.PosOf(target);
        side = Random.value < 0.5f ? -1f : 1f;
        sr = SkillFx.Make("Body", sprite != null ? sprite : SkillFx.Glow, start, size,
            sprite != null ? Color.white : new Color(0.15f, 0.12f, 0.2f, 1f), "Effect", 7, transform);
        if (sr != null) sr.enabled = delay <= 0f;
    }

    void Update()
    {
        if (delay > 0f) { delay -= Time.deltaTime; if (delay <= 0f && sr != null) sr.enabled = true; return; }
        t += Time.deltaTime;
        if (target != null) lastTargetPos = SkillEffects.PosOf(target);

        if (!pecked)
        {
            // 弧を描いて近づく（はじめはゆっくり飛び立ち、最後に急降下）
            float k = Mathf.Clamp01(t / FlyTime);
            k = k * k * (3f - 2f * k);
            Vector3 mid = (start + lastTargetPos) * 0.5f + Vector3.Cross((lastTargetPos - start).normalized, Vector3.forward) * side * 1.2f;
            transform.position = Vector3.Lerp(Vector3.Lerp(start, mid, k), Vector3.Lerp(mid, lastTargetPos, k), k);
            Flap();
            if (k >= 1f) Peck();
            return;
        }

        // 飛び去りながら消える
        float l = Mathf.Clamp01((t - FlyTime) / LeaveTime);
        transform.position += away * 3f * Time.deltaTime;
        if (sr != null) { Color c = sr.color; c.a = 1f - l; sr.color = c; }
        Flap();
        if (l >= 1f) Destroy(gameObject);
    }

    void Flap()
    {
        if (sr == null) return;
        float f = 1f + 0.25f * Mathf.Sin(Time.time * 14f);
        sr.transform.localScale = new Vector3(Mathf.Abs(sr.transform.localScale.y) * f, sr.transform.localScale.y, 1f);
    }

    void Peck()
    {
        pecked = true;
        away = (Vector3)(Random.insideUnitCircle.normalized + Vector2.up);
        if (target == null) return;
        SkillEffects.Damage(owner, target, damage);
        SkillEffects.Slow(owner, target, slow, slowTime);
        if (takenMul > 1f) SkillStatus.Of(target).Add(3f, damageTaken: takenMul);
        HitEffectManager.PlayNormalHit(lastTargetPos);
        // 黒い羽が散る
        SkillParticles.Burst(lastTargetPos + Vector3.up * 0.2f, new Color(0.3f, 0.2f, 0.45f, 0.9f), 10, 2.5f, 0.7f, 0.14f, 0.3f);
    }
}
