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
        // ★ 地面に星の魔法陣が展開する（コードで描いた魔法陣）。降る直前に光が強まる
        MagicCircleFx.Spawn(transform.position, r * 2.2f, markColor, MagicCircleTextures.Style.Star, d + 0.15f, unfold: Mathf.Min(0.5f, d * 0.5f));
        markSr = SkillFx.Make("Mark", SkillFx.Glow, transform.position, r * 2f, SkillFx.A(markColor, 0f), "Shadow", 1, transform);
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (!fell)
        {
            // 下の光がだんだん強くなり、降る直前に点滅
            float t = Mathf.Clamp01(timer / delay);
            float blink = t > 0.75f ? (Mathf.Sin(timer * 40f) > 0 ? 1f : 0.5f) : 1f;
            if (markSr != null) markSr.color = SkillFx.A(fireColor, 0.45f * t * blink);
            // 降ってくる火（最後の0.25秒で、上から落ちてくる）
            if (timer >= delay - 0.25f && meteor == null)
                meteor = SkillFx.Make("Meteor", SkillFx.Glow, transform.position + Vector3.up * 5f, radius * 1.2f, fireColor, "Effect", 10);
            if (meteor != null)
            {
                float k = Mathf.Clamp01((timer - (delay - 0.25f)) / 0.25f);
                meteor.transform.position = transform.position + Vector3.up * (5f * (1f - k * k));
                meteor.transform.localScale = new Vector3(meteor.transform.localScale.x, meteor.transform.localScale.x * 2.2f, 1f);
                if (Random.value < 0.7f)
                    SkillFx.Burst(meteor.transform.position + Vector3.up * 0.3f, radius * 0.8f, radius * 0.3f, SkillFx.A(fireColor, 0.5f), 0.2f, SkillFx.Glow, "Effect", 9);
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
                SkillEffects.Damage(caster, t, damage * 0.15f);
            SkillFx.Burst(transform.position + (Vector3)(Random.insideUnitCircle * radius * 0.6f),
                0.2f, 0.6f, fireColor, 0.4f, SkillFx.Glow);
        }
        if (markSr != null) markSr.color = SkillFx.A(fireColor, 0.4f * (1f - burnTimer / BurnTime));
        if (burnTimer >= BurnTime) Destroy(gameObject);
    }

    SpriteRenderer meteor;

    void Fall()
    {
        fell = true;
        if (meteor != null) Destroy(meteor.gameObject);
        SkillParticles.Burst(transform.position, fireColor, 30, 5f, 0.6f, 0.18f, -0.3f);
        bool hitPlayer = false;
        foreach (Component t in SkillEffects.OpponentsIn(caster, transform.position, radius))
        {
            SkillEffects.Damage(caster, t, damage);
            if (t is PlayerController) hitPlayer = true;
        }
        CameraShake.Shake(hitPlayer ? 0.15f : 0.05f, 0.15f);

        // 火が降る：上から光の筋 → 地面で弾ける
        SkillFx.Burst(transform.position + Vector3.up * 0.4f, radius * 0.6f, radius * 1.2f, fireColor, 0.25f, SkillFx.Glow);
        SkillFx.Burst(transform.position, radius * 0.5f, radius * 2.4f, fireColor, 0.45f);
        SkillFx.Burst(transform.position, radius * 0.8f, radius * 2f, SkillFx.A(Color.white, 0.8f), 0.2f, SkillFx.Glow);

        if (!burn) Destroy(gameObject);
    }
}
