using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章：急降下（鷹。2026-10-28）
//   向きを決めずに、いちばん近い相手へ鷹が自動で急降下し、単体に大きなダメージ（幻猪の突進は、向きを決める直線）
//   敵が使う：急降下の前に、狙った所が光る（warn 秒）
//   Lv3：届く距離 +30%　Lv5：2番目に近い相手にも半分のダメージ
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class DiveStrikeSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Wind;   // ★ 2026-10-28 ための演出
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Spread;
    protected override float DefaultEnemyWindup => 0.5f;
    protected override Color SkillColor => color;

    [Header("=== 急降下 ===")]
    public float range = 6f;
    public float warn = 0.5f;
    public Sprite hawkSprite;
    public Color color = new Color(1f, 0.9f, 0.6f, 0.85f);

    float Range(int level) => range * (level >= 3 ? 1.3f : 1f);

    protected override bool AIWantsToCast() => NearestOpponent(Range(currentLevel)) != null;

    // ★ 2026-10-28：自動のスキル（相手が届く所に来たら自分で使う）
    public override bool IsAuto => true;
    protected override bool CheckCondition() => IsEnemyCast || AIWantsToCast();

    // ★ 2026-10-28：ためている間、鷹が魔法陣から現れる（放つ時に本物の動きへ入れ替わる）
    SkillCastFx.Emerging emerging;
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);
        if (!IsEnemyCast && hawkSprite != null)
            emerging = SkillCastFx.Emerge(hawkSprite, CasterPosition + new Vector3(0.7f, -0.2f, 0f), 0.85f, Color.white, duration * 0.9f, false,
                MagicCircleTextures.Style.Rune);
        return c;
    }
    protected override void OnChargeCancelled() { if (emerging != null) emerging.Vanish(); }

    protected override void OnActivate()
    {
        if (emerging != null) { emerging.Vanish(); emerging = null; }
        SkillLevelData lv = LevelData;
        float damage = lv != null ? CalculateDamage(lv) : 20f;
        Transform t = NearestOpponent(Range(currentLevel));
        if (t == null) return;
        StartCoroutine(Dive(t, damage));
        if (currentLevel >= 5)
        {
            Component second = null; float best = Range(currentLevel);
            foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, best))
            {
                if (c.transform == t) continue;
                float dd = Vector2.Distance(CasterPosition, c.transform.position);
                if (dd < best) { best = dd; second = c; }
            }
            if (second != null) StartCoroutine(Dive(second.transform, damage * 0.5f));
        }
    }

    IEnumerator Dive(Transform target, float damage)
    {
        if (IsEnemyCast)
        {
            SkillFx.Burst(target.position, warn, 1.4f, SkillFx.A(color, 0.45f), warn);
            yield return new WaitForSeconds(warn);
        }
        if (target == null) yield break;
        Vector3 start = target.position + new Vector3(-1.5f, 4f);
        SpriteRenderer sr = null;
        if (hawkSprite != null)
        {
            sr = new GameObject("DiveHawk").AddComponent<SpriteRenderer>();
            sr.sprite = hawkSprite; sr.sortingOrder = 60; sr.color = new Color(1f, 1f, 1f, 0.9f);
            sr.transform.localScale = Vector3.one * 1.2f;
        }
        float t = 0f;
        while (t < 0.22f && target != null)
        {
            t += Time.deltaTime;
            Vector3 p = Vector3.Lerp(start, target.position, t / 0.22f);
            if (sr != null) sr.transform.position = p;
            yield return null;
        }
        if (sr != null) Destroy(sr.gameObject);
        if (target == null) yield break;
        Component c = target.GetComponent<EnemyController>() as Component ?? target.GetComponent<PlayerController>();
        if (c != null) SkillEffects.Damage(c, damage);
        SkillFx.Burst(target.position, 0.3f, 1.6f, color, 0.4f);
        SkillParticles.Burst(target.position + Vector3.up * 0.2f, color, 16, 3f, 0.4f, 0.12f);
        CameraShake.Shake(0.05f, 0.1f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("狙う", "いちばん近い相手1体（自動）"));
        o.Add(("届く", $"{Range(level):0.#}以内"));
        if (level >= 5) o.Add(("Lv5", "2番目に近い相手にも半分のダメージ"));
    }
}
