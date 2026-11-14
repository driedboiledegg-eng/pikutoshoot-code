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
    protected override bool StunCancelsWindup => true;   // ★ 2026-11-14 2章 §0：予告の間にすくんだら取りやめ
    public override SkillChannel Channels => SkillChannel.Damage;   // ★ 2026-11-13 紋の経路

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Wind;   // ★ 2026-10-28 ための演出
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Spread;
    protected override float DefaultEnemyWindup => 0.5f;
    protected override Color SkillColor => color;

    [Header("=== 急降下 ===")]
    public float range = 6f;
    public float warn = 0.5f;
    public Sprite hawkSprite;
    public Color color = new Color(1f, 0.9f, 0.6f, 0.85f);

    float Range(int level) => range * (level >= 3 ? 1.3f : 1f) * (IsEnemyCast ? 1f : Engrave.AutoNearMul);   // ★ 2026-11-13 紋「気配」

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

    // ★ 2026-10-29：
    //   ・敵が使う時は、鷹の敵そのものが少し舞い上がってから、相手へ急降下し、元の所へ戻る（前は別の鷹の絵が降りるだけで、敵は動かなかった）
    //   ・プレイヤーが使う時は、鷹の絵が上から降りてくる。地面に鷹の影が落ち、近づくほど大きく濃くなる
    //   ・鷹の絵と影は、描く層を決めて出す（前は層を決めておらず、地面などの下に隠れて見えにくかった）
    IEnumerator Dive(Transform target, float damage)
    {
        if (IsEnemyCast)
        {
            SkillFx.Burst(target.position, warn, 1.4f, SkillFx.A(color, 0.45f), warn);
            EnemyController self = caster is EnemySkillCaster ec ? ec.Enemy : null;
            if (self != null) { yield return BodyDive(self, target, damage); yield break; }
            yield return new WaitForSeconds(warn);
        }
        if (target == null) yield break;
        Vector3 start = target.position + new Vector3(-1.5f, 4f);
        SpriteRenderer sr = null, shadow = null;
        if (hawkSprite != null)
        {
            sr = new GameObject("DiveHawk").AddComponent<SpriteRenderer>();
            sr.sprite = hawkSprite;
            RenderLayers.Set(sr, "Effect");
            sr.sortingOrder = 60; sr.color = new Color(1f, 1f, 1f, 0.95f);
            sr.transform.localScale = Vector3.one * 1.2f;
            sr.transform.position = start;

            shadow = new GameObject("DiveHawkShadow").AddComponent<SpriteRenderer>();
            shadow.sprite = hawkSprite;
            RenderLayers.Set(shadow, "Shadow");
            shadow.sortingOrder = 4;
            shadow.color = new Color(0f, 0f, 0f, 0f);
        }
        // 影が先に地面へ落ちて、だんだん大きく濃くなる
        float pre = 0.25f, t = 0f;
        while (t < pre && target != null)
        {
            t += Time.deltaTime;
            float k = t / pre;
            if (shadow != null)
            {
                shadow.transform.position = target.position + new Vector3(-0.6f * (1f - k), -0.15f, 0f);
                shadow.transform.localScale = new Vector3(0.7f + 0.4f * k, (0.7f + 0.4f * k) * 0.55f, 1f);
                shadow.color = new Color(0f, 0f, 0f, 0.15f + 0.25f * k);
            }
            yield return null;
        }
        t = 0f;
        while (t < 0.22f && target != null)
        {
            t += Time.deltaTime;
            float k = t / 0.22f;
            Vector3 p = Vector3.Lerp(start, target.position, k);
            if (sr != null) sr.transform.position = p;
            if (shadow != null)
            {
                shadow.transform.position = target.position + new Vector3(0f, -0.15f, 0f);
                shadow.transform.localScale = new Vector3(1.1f + 0.2f * k, (1.1f + 0.2f * k) * 0.55f, 1f);
                shadow.color = new Color(0f, 0f, 0f, 0.4f + 0.2f * k);
            }
            yield return null;
        }
        if (sr != null) Destroy(sr.gameObject);
        if (shadow != null) Destroy(shadow.gameObject);
        if (target == null) yield break;
        Hit(target, damage);
    }

    // 敵の鷹：自分の体で急降下する
    IEnumerator BodyDive(EnemyController self, Transform target, float damage)
    {
        Transform body = self.transform;
        Vector3 home = body.position;
        float total = warn + 0.2f + 0.45f;
        self.PauseMovement(total + 0.2f);
        // 舞い上がる（狙いの光が出ている間）
        float t = 0f;
        Vector3 up = home + new Vector3(0f, 0.7f, 0f);
        while (t < warn && self != null && !self.IsDeadNow)
        {
            t += Time.deltaTime;
            body.position = Vector3.Lerp(home, up, 1f - (1f - t / warn) * (1f - t / warn));
            yield return null;
        }
        if (self == null || self.IsDeadNow) yield break;
        // 急降下
        Vector3 from = body.position;
        Vector3 to = target != null ? target.position : from;
        Vector3 dir = (to - from).normalized;
        Vector3 stop = to - dir * 0.35f;
        t = 0f;
        while (t < 0.2f && self != null && !self.IsDeadNow)
        {
            t += Time.deltaTime;
            float k = t / 0.2f;
            body.position = Vector3.Lerp(from, stop, k * k);
            if (Random.value < 0.6f) SkillParticles.Burst(body.position, SkillFx.A(color, 0.6f), 1, 0.5f, 0.2f, 0.08f);
            yield return null;
        }
        if (self == null || self.IsDeadNow) yield break;
        if (target != null && Vector2.Distance(body.position, target.position) < 1.2f) Hit(target, damage);
        // 元の所へ戻る
        Vector3 back = body.position;
        t = 0f;
        while (t < 0.45f && self != null && !self.IsDeadNow)
        {
            t += Time.deltaTime;
            body.position = Vector3.Lerp(back, home, 1f - (1f - t / 0.45f) * (1f - t / 0.45f));
            yield return null;
        }
    }

    void Hit(Transform target, float damage)
    {
        Component c = target.GetComponent<EnemyController>() as Component ?? target.GetComponent<PlayerController>();
        if (c != null) SkillEffects.Damage(caster, c, damage);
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
