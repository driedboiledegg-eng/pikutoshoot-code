using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章：矢の一斉射（2026-10-28）2つの撃ち方
//   HomingLight（光矢の雨）：すぐに、近い相手から順に光の矢が1本ずつ追いかけて当たる（遅れて降る星読みの火とちがう）
//                           Lv3：+2本　Lv5：+2本
//   Fan（矢雨）　　　　　：いちばん近い相手の方向へ、扇の形にすぐ矢が降る。当たった相手は遅くなる
//                           Lv3：扇+20°　Lv5：遅くなる時間+1秒
//   敵が使う時は、矢が降る前に光る予告（warn 秒）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class VolleySkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Volley;   // ★ 2026-10-28 ための演出
    public override bool PlayerUsesRange => true;      // 強化の画面に「範囲」を出す
    public enum Mode { HomingLight, Fan }

    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Point;
    protected override float DefaultEnemyWindup => 0.7f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => color;

    [Header("=== 一斉射 ===")]
    public Mode mode = Mode.HomingLight;
    [Tooltip("光矢の雨：矢の数")]
    public int arrows = 5;
    [Tooltip("届く距離（レベルの rangeMultiplier を掛ける）")]
    public float range = 7f;
    [Tooltip("矢雨：扇の角度（度）")]
    public float fanAngle = 70f;
    [Tooltip("矢雨：遅くする倍率と時間")]
    public float slowMultiplier = 0.6f;
    public float slowDuration = 2f;
    [Tooltip("敵が使う時の予告（秒）")]
    public float warn = 0.5f;
    public Color color = new Color(1f, 0.95f, 0.65f, 0.9f);

    protected override bool AIWantsToCast() => NearestOpponent(LeveledRadius(range)) != null;

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float damage = lv != null ? CalculateDamage(lv) : 15f;
        if (mode == Mode.HomingLight) StartCoroutine(Homing(damage));
        else StartCoroutine(Fan(damage));
    }

    int ArrowCount(int level) => arrows + (level >= 3 ? 2 : 0) + (level >= 5 ? 2 : 0);
    float FanAngle(int level) => fanAngle + (level >= 3 ? 20f : 0f);
    float SlowTime(int level) => slowDuration + (level >= 5 ? 1f : 0f);

    IEnumerator Homing(float damage)
    {
        float r = LeveledRadius(range);
        List<Component> targets = SkillEffects.OpponentsIn(caster, CasterPosition, r);
        Vector3 from = CasterPosition;
        targets.Sort((a, b) => Vector2.Distance(from, a.transform.position).CompareTo(Vector2.Distance(from, b.transform.position)));
        int n = ArrowCount(currentLevel);
        if (targets.Count == 0) yield break;
        for (int i = 0; i < n; i++)
        {
            Component t = targets[i % targets.Count];   // 相手が少なければ、近い相手にもう一度
            if (t == null) continue;
            Vector3 tp = t.transform.position;
            if (IsEnemyCast) { SkillFx.Burst(tp, warn, 1.2f, SkillFx.A(color, 0.4f), warn); yield return new WaitForSeconds(warn * 0.5f); }
            if (t == null) continue;
            tp = t.transform.position;
            SkillFx.Beam(tp + new Vector3(Random.Range(-0.6f, 0.6f), 3.2f), tp + Vector3.up * 0.2f, color, 0.18f, 0.18f);
            SkillParticles.Burst(tp + Vector3.up * 0.2f, color, 8, 2f, 0.3f, 0.1f);
            SkillEffects.Damage(t, damage);
            yield return new WaitForSeconds(0.08f);
        }
    }

    IEnumerator Fan(float damage)
    {
        float r = LeveledRadius(range);
        Transform first = NearestOpponent(r);
        if (first == null) yield break;
        Vector3 from = CasterPosition;
        Vector2 dir = (first.position - from).normalized;
        float half = FanAngle(currentLevel) * 0.5f;

        // 扇の予告（敵が使う時）・矢が降る見た目
        for (int i = -2; i <= 2; i++)
        {
            Vector2 d = Quaternion.Euler(0f, 0f, half * i / 2f) * dir;
            SkillFx.Beam(from, from + (Vector3)(d * r), SkillFx.A(color, IsEnemyCast ? 0.3f : 0.6f), IsEnemyCast ? warn : 0.25f, 0.08f);
        }
        if (IsEnemyCast) yield return new WaitForSeconds(warn);
        foreach (Component t in SkillEffects.OpponentsIn(caster, from, r))
        {
            Vector2 to = t.transform.position - from;
            if (Vector2.Angle(dir, to) > half) continue;
            Vector3 tp = t.transform.position;
            SkillFx.Beam(tp + new Vector3(0.3f, 2.6f), tp, color, 0.15f, 0.12f);
            SkillEffects.Damage(t, damage);
            SkillEffects.Slow(t, slowMultiplier, SlowTime(currentLevel));
            SkillParticles.Burst(tp, color, 6, 1.5f, 0.3f, 0.1f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("届く", $"{range * Rng(lv):0.#}以内"));
        if (mode == Mode.HomingLight)
        {
            o.Add(("矢", $"{ArrowCount(level)}本（近い相手から順に追いかける）"));
            o.Add(("降るまで", "すぐ"));
        }
        else
        {
            o.Add(("扇", $"{FanAngle(level):0}°（いちばん近い相手の方向）"));
            o.Add(("遅くする", $"{Mul(slowMultiplier)}・{Sec(SlowTime(level))}"));
        }
    }
}
