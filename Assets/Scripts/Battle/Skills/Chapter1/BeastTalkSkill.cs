using System.Collections.Generic;
using UnityEngine;

// ★ 魔物使い：獣語り（2026-10-22）動物の言葉で話しかける
//   敵が使う：周りの動物が一斉に強くなる（速さ・攻撃）
//   プレイヤーが使う：周りの敵の動物を、しばらく味方にする（ほかの敵を襲う）
//   Lv3：範囲+30%　Lv5：時間+2秒
public class BeastTalkSkill : SkillBase
{
    // ★ 2026-10-31 選んでいる間に白く点滅させる相手（SkillTargetHighlight）
    public override void CollectHighlights(System.Collections.Generic.List<Component> into)
    {
        // 範囲の中の、寝返らせられる獣
        foreach (EnemyController e in Beasts.EnemyBeastsIn(CasterPosition, PreviewRadius)) into.Add(e);
    }

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Arcane;   // ★ 2026-10-28 ための演出
    public override bool PlayerUsesRange => true;      // 強化の画面に「範囲」を出す
    public override bool PlayerUsesDuration => true;   // 強化の画面に「持続」を出す
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Point;
    protected override float DefaultEnemyWindup => 0.7f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => color;

    [Header("=== 獣語り ===")]
    public float radius = 5f;
    [Tooltip("敵が使った時の強化の時間（秒）")]
    public float buffDuration = 6f;
    [Tooltip("プレイヤーが使った時、味方になっている時間（秒）")]
    public float charmDuration = 4f;
    public Color color = new Color(0.45f, 1f, 0.6f, 0.9f);

    protected override bool AIWantsToCast() =>
        IsEnemyCast && caster is EnemySkillCaster ec &&
        Beasts.EnemyBeastsIn(CasterPosition, radius, ec.Enemy).Count > 0;

    public override float PreviewRadius => LeveledRadius(radius) * (currentLevel >= 3 ? 1.3f : 1f);   // ★ 範囲の円

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float r = radius * (lv != null ? lv.rangeMultiplier : 1f) * (currentLevel >= 3 ? 1.3f : 1f);
        float dur = lv != null ? lv.durationMultiplier : 1f;
        Vector3 pos = CasterPosition;

        // 言葉の波：柔らかい輪が広がる
        for (int i = 0; i < 3; i++)
            SkillFx.Burst(pos, 0.3f + i * 0.4f, r * 2f, SkillFx.A(color, 0.7f - i * 0.15f), 0.6f + i * 0.15f);
        SkillParticles.Burst(pos + Vector3.up * 0.3f, color, 30, 4f, 0.7f, 0.14f);

        EnemyController self = caster is EnemySkillCaster ec ? ec.Enemy : null;
        foreach (EnemyController beast in Beasts.EnemyBeastsIn(pos, r, self))
        {
            Vector3 bp = beast.transform.position;
            SkillFx.Beam(pos + Vector3.up * 0.4f, bp + Vector3.up * 0.3f, color, 0.35f, 0.2f);
            if (IsEnemyCast)
            {
                SkillStatus.Of(beast).Add(buffDuration * dur, speed: 1.4f, power: 1.3f);
                SkillFx.Burst(bp + Vector3.up * 0.3f, 0.3f, 1.2f, color, 0.3f);   // 2026-11-14 文字「！」をやめた
            }
            else
            {
                SkillStatus.Of(beast).Charm((charmDuration + (currentLevel >= 5 ? 2f : 0f)) * dur);
                SkillFx.Burst(bp + Vector3.up * 0.3f, 0.3f, 1.2f, color, 0.3f);   // 2026-11-14 文字「♪」をやめた
            }
            SkillParticles.Burst(bp + Vector3.up * 0.3f, color, 12, 2f, 0.5f, 0.12f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("範囲", $"半径{radius * Rng(lv) * (level >= 3 ? 1.3f : 1f):0.#}"));
        o.Add(("味方にする", Sec((charmDuration + (level >= 5 ? 2f : 0f)) * Dur(lv))));
    }
}
