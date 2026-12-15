using UnityEngine;

// ★ 祈りの灯の輪（置かれた後は、使い手が倒れても時間まで残る）
public class PrayerLightZone : MonoBehaviour
{
    ISkillCaster caster;
    float radius, duration, tick, healPerSecond, damageTaken, timer, tickTimer;
    Transform follow;
    Color color;
    ParticleSystem motes;
    MagicCircleFx circle;   // ★ 2026-12-14 残り時間で外の輪が減っていく

    public void Setup(ISkillCaster c, float r, float d, float tickInterval, float heal,
                      float damageTaken, Transform follow, Color color, MagicCircleFx drawn = null)
    {
        caster = c; radius = r; duration = d; tick = Mathf.Max(0.1f, tickInterval);
        healPerSecond = heal; this.damageTaken = damageTaken; this.follow = follow; this.color = color;

        // 地面に聖なる魔法陣が展開し、中から光の粒が立ちのぼる
        // ★ 2026-12-14 ためで魔法陣を描いてある時は描かない（drawn）。無い時も、ぱっと開かず短く描く
        circle = drawn != null ? drawn : MagicCircleFx.Spawn(transform.position, r * 2f, color, MagicCircleTextures.Style.Holy, d, transform, buildTime: 0.35f);
        SkillFx.GroundRing(transform.position, r, SkillFx.A(color, 0.9f), d, transform);   // ★ 2026-11-14 範囲がはっきり分かる縁の輪（§1-10）
        motes = SkillParticles.Rising(transform, color, r * 0.8f, 18f, 0.7f, 0.12f);
        SkillParticles.Burst(transform.position, color, 30, 4f, 0.6f, 0.16f);
    }

    void Update()
    {
        if (follow != null) transform.position = follow.position;
        timer += Time.deltaTime;
        if (circle != null) circle.SetRemain(1f - timer / duration);

        tickTimer += Time.deltaTime;
        if (tickTimer >= tick)
        {
            tickTimer -= tick;
            foreach (Component ally in SkillEffects.AlliesIn(caster, transform.position, radius))
            {
                if (ally is EnemyController ec && ec.healImmune) continue;   // ★ 2026-11-13 聖職者自身は回復も軽減も受けない
                SkillEffects.Heal(caster, ally, healPerSecond * tick);
                if (damageTaken < 1f) SkillStatus.Of(ally).Add(tick + 0.1f, damageTaken: damageTaken);
                // 回復した相手から、緑がかった光が立ちのぼる
                SkillParticles.Burst(SkillEffects.PosOf(ally) + Vector3.up * 0.3f, new Color(0.6f, 1f, 0.6f, 0.9f), 6, 1.2f, 0.7f, 0.12f, -0.3f);
            }
        }

        if (timer >= duration - 0.3f && motes != null)
        {
            var em = motes.emission; em.enabled = false;
        }
        if (timer >= duration + 1f) Destroy(gameObject);
    }
}
