using UnityEngine;

// ★ 祈りの灯の輪（置かれた後は、使い手が倒れても時間まで残る）
public class PrayerLightZone : MonoBehaviour
{
    ISkillCaster caster;
    float radius, duration, tick, healPerSecond, damageTaken, timer, tickTimer;
    Transform follow;
    SpriteRenderer ringSr, glowSr;
    Color color;

    public void Setup(ISkillCaster c, float r, float d, float tickInterval, float heal,
                      float damageTaken, Transform follow, Color color)
    {
        caster = c; radius = r; duration = d; tick = Mathf.Max(0.1f, tickInterval);
        healPerSecond = heal; this.damageTaken = damageTaken; this.follow = follow; this.color = color;

        // 地面の輪（キャラクターより下）と、中の柔らかい光
        glowSr = SkillFx.Make("Glow", SkillFx.Glow, transform.position, r * 2f, SkillFx.A(color, color.a * 0.35f), "Shadow", 1, transform);
        ringSr = SkillFx.Make("Ring", SkillFx.Ring, transform.position, r * 2f, color, "Shadow", 2, transform);
        SkillFx.Burst(transform.position, r * 0.5f, r * 2.2f, color, 0.5f);
    }

    void Update()
    {
        if (follow != null) transform.position = follow.position;

        timer += Time.deltaTime;
        // 脈打つ光
        float pulse = 0.8f + 0.2f * Mathf.Sin(timer * 4f);
        float fade = Mathf.Clamp01((duration - timer) / 0.4f);
        if (ringSr != null) ringSr.color = SkillFx.A(color, color.a * pulse * fade);
        if (glowSr != null) glowSr.color = SkillFx.A(color, color.a * 0.35f * pulse * fade);

        tickTimer += Time.deltaTime;
        if (tickTimer >= tick)
        {
            tickTimer -= tick;
            foreach (Component ally in SkillEffects.AlliesIn(caster, transform.position, radius))
            {
                SkillEffects.Heal(ally, healPerSecond * tick);
                if (damageTaken < 1f) SkillStatus.Of(ally).Add(tick + 0.1f, damageTaken: damageTaken);
                // 立ちのぼる小さな光
                Vector3 p = SkillEffects.PosOf(ally) + (Vector3)(Random.insideUnitCircle * 0.3f);
                SkillFx.Burst(p, 0.15f, 0.45f, SkillFx.A(color, 0.9f), 0.5f, SkillFx.Glow);
            }
        }

        if (timer >= duration) Destroy(gameObject);
    }
}
