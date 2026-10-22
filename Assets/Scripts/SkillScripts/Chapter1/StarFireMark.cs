using UnityEngine;

// ★ 星読みの火：地面の印 → 少し後に火が降る（Lv5は燃え残る）
public class StarFireMark : MonoBehaviour
{
    ISkillCaster caster;
    float radius, delay, damage, timer;
    bool burn, fell;
    SpriteRenderer markSr;
    Color markColor, fireColor;
    const float BurnTime = 2f, BurnTick = 0.5f;
    float burnTimer, burnTick;

    public void Setup(ISkillCaster c, float r, float d, float dmg, bool burn, Sprite markSprite, Color markColor, Color fireColor)
    {
        caster = c; radius = r; delay = d; damage = dmg; this.burn = burn;
        this.markColor = markColor; this.fireColor = fireColor;
        markSr = SkillFx.Make("Mark", markSprite, transform.position, r * 2f, SkillFx.A(markColor, 0f), "Shadow", 2, transform);
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (!fell)
        {
            // 印がはっきりしていき、回る。降る直前に点滅
            float t = Mathf.Clamp01(timer / delay);
            float blink = t > 0.75f ? (Mathf.Sin(timer * 40f) > 0 ? 1f : 0.5f) : 1f;
            if (markSr != null)
            {
                markSr.color = SkillFx.A(markColor, markColor.a * Mathf.Min(1f, t * 2f) * blink);
                markSr.transform.Rotate(0f, 0f, 120f * Time.deltaTime);
            }
            if (timer >= delay) Fall();
            return;
        }

        if (!burn) return;
        burnTimer += Time.deltaTime;
        burnTick += Time.deltaTime;
        if (burnTick >= BurnTick)
        {
            burnTick -= BurnTick;
            foreach (Component t in SkillEffects.OpponentsIn(caster, transform.position, radius))
                SkillEffects.Damage(t, damage * 0.15f);
            SkillFx.Burst(transform.position + (Vector3)(Random.insideUnitCircle * radius * 0.6f),
                0.2f, 0.6f, fireColor, 0.4f, SkillFx.Glow);
        }
        if (markSr != null) markSr.color = SkillFx.A(fireColor, 0.4f * (1f - burnTimer / BurnTime));
        if (burnTimer >= BurnTime) Destroy(gameObject);
    }

    void Fall()
    {
        fell = true;
        foreach (Component t in SkillEffects.OpponentsIn(caster, transform.position, radius))
            SkillEffects.Damage(t, damage);

        // 火が降る：上から光の筋 → 地面で弾ける
        SkillFx.Burst(transform.position + Vector3.up * 0.4f, radius * 0.6f, radius * 1.2f, fireColor, 0.25f, SkillFx.Glow);
        SkillFx.Burst(transform.position, radius * 0.5f, radius * 2.4f, fireColor, 0.45f);
        SkillFx.Burst(transform.position, radius * 0.8f, radius * 2f, SkillFx.A(Color.white, 0.8f), 0.2f, SkillFx.Glow);

        if (!burn) Destroy(gameObject);
    }
}
