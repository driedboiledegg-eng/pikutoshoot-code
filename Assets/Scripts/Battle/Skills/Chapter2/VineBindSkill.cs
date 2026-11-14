using System.Collections.Generic;
using System.Collections;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章：蔓縛り（エルフの魔術師。2026-10-28）
//   いちばん近い相手の足元に印が出て、少し後に蔓が伸びて、印の中の相手を縛る（ダメージ＋動けない）
//   敵が使う：プレイヤーの足元（プレイヤーは動けないので、武器の攻撃がとても遅くなる）
//   Lv3：縛る時間+50%　Lv5：印が2つ（2番目に近い相手にも）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class VineBindSkill : SkillBase
{
    protected override bool StunCancelsWindup => true;   // ★ 2026-11-14 2章 §0：予告の間にすくんだら取りやめ
    // ★ 2026-10-31 選んでいる間に白く点滅させる相手（SkillTargetHighlight）
    public override void CollectHighlights(System.Collections.Generic.List<Component> into)
    {
        // いちばん近い相手の所に蔓が生え、その範囲の相手を縛る
        Transform first = NearestOpponent(range);
        if (first == null) return;
        into.AddRange(SkillEffects.OpponentsIn(caster, first.position, LeveledRadius(radius)));
    }

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Nature;   // ★ 2026-10-28 ための演出
    public override bool PlayerUsesRange => true;      // 強化の画面に「範囲」を出す
    public override bool PlayerUsesDuration => true;   // 強化の画面に「持続」を出す
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Point;
    protected override float DefaultEnemyWindup => 0.7f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => color;

    [Header("=== 蔓縛り ===")]
    [Tooltip("印の半径（レベルの rangeMultiplier を掛ける）")]
    public float radius = 1.1f;
    [Tooltip("印が出てから蔓が伸びるまで（秒）")]
    public float delay = 0.9f;
    [Tooltip("縛る時間（秒。レベルの durationMultiplier を掛ける）")]
    public float bindDuration = 1.6f;
    [Tooltip("届く距離")]
    public float range = 7f;
    public Color color = new Color(0.45f, 0.85f, 0.3f, 0.9f);

    protected override bool AIWantsToCast() => NearestOpponent(range) != null;

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float r = LeveledRadius(radius);
        float d = bindDuration * (lv != null ? lv.durationMultiplier : 1f) * (currentLevel >= 3 ? 1.5f : 1f);
        float damage = lv != null ? CalculateDamage(lv) : 10f;

        Transform first = NearestOpponent(range);
        if (first == null) return;
        StartCoroutine(Bind(first.position, r, d, damage));
        if (currentLevel >= 5)
        {
            Component second = null;
            float best = range;
            foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, range))
            {
                if (c.transform == first) continue;
                float dist = Vector2.Distance(CasterPosition, c.transform.position);
                if (dist < best) { best = dist; second = c; }
            }
            if (second != null) StartCoroutine(Bind(second.transform.position, r, d, damage));
        }
    }

    IEnumerator Bind(Vector3 pos, float r, float d, float damage)
    {
        MagicCircleFx.Spawn(pos, r * 2f, SkillFx.A(color, 0.6f), MagicCircleTextures.Style.Rune, delay + 0.2f, unfold: 0.2f);
        SkillFx.Burst(pos, delay, r * 2f, SkillFx.A(color, 0.35f), delay);
        yield return new WaitForSeconds(delay);

        SkillParticles.Burst(pos, color, 34, 4f, 0.6f, 0.16f, -0.1f);
        SkillParticles.Burst(pos, new Color(0.35f, 0.25f, 0.12f, 0.8f), 14, 2.5f, 0.5f, 0.2f);
        SkillFx.Burst(pos, 0.35f, r * 2.4f, color, 0.5f);
        foreach (Component t in SkillEffects.OpponentsIn(caster, pos, r))
        {
            SkillEffects.Damage(t, damage);
            SkillEffects.Stun(t, d);
            SkillParticles.Burst(SkillEffects.PosOf(t) + Vector3.up * 0.3f, color, 10, 1.5f, d, 0.12f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("印", level >= 5 ? "2か所" : "1か所"));
        o.Add(("範囲", $"半径{radius * Rng(lv):0.#}"));
        o.Add(("縛る", Sec(bindDuration * Dur(lv) * (level >= 3 ? 1.5f : 1f))));
        o.Add(("届く", $"{range:0.#}以内"));
    }
}
