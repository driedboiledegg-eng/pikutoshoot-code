using System.Collections.Generic;
using UnityEngine;

// ★ 狼：遠吠え（2026-10-22）
//   周りの相手をすくませる（敵：足が止まる。ボスは半分の時間／プレイヤー：武器の攻撃がとても遅くなる）
//   Lv3：範囲+30%　Lv5：すくんだ相手は受けるダメージ+20%（3秒）
public class HowlSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Status;   // ★ 2026-11-13 紋の経路
    protected override bool StunCancelsWindup => true;   // ★ 2026-11-14 §1-6 予告の間にすくんだら取りやめ
    protected override bool EnemyUsesCircle => false;    // ★ 2026-11-14 §1-4 動物は魔法陣を出さない

    // ★ 2026-10-31 選んでいる間に白く点滅させる相手（SkillTargetHighlight）
    public override void CollectHighlights(System.Collections.Generic.List<Component> into)
    {
        into.AddRange(SkillEffects.OpponentsIn(caster, CasterPosition, PreviewRadius));
    }

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Roar;   // ★ 2026-10-28 ための演出
    public override bool PlayerUsesRange => true;      // 強化の画面に「範囲」を出す
    public override bool PlayerUsesDuration => true;   // 強化の画面に「持続」を出す

    // ★ 敵が使う時の「ため」とモーション
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Howl;
    protected override float DefaultEnemyWindup => 0.7f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => color;
    [Header("=== 遠吠え ===")]
    [Tooltip("届く半径（レベルの rangeMultiplier を掛ける）")]
    public float radius = 4f;
    [Tooltip("すくむ時間（秒。レベルの durationMultiplier を掛ける）")]
    public float stunDuration = 2f;
    [Tooltip("押し返す強さ（敵だけ）")]
    public float push = 2.5f;
    public Color color = new Color(0.65f, 0.75f, 1f, 0.8f);

    // ★ 2026-10-28：自動のスキル（プレイヤーが使う時も、相手が声の届く所に来たら自分で使う）
    public override bool IsAuto => true;
    protected override bool CheckCondition() => IsEnemyCast || AIWantsToCast();

    // 敵が使う時：プレイヤーが声の届く所にいる時だけ
    protected override bool AIWantsToCast() =>
        NearestOpponent(radius * (LevelData != null ? LevelData.rangeMultiplier : 1f)) != null;

    public override float PreviewRadius => LeveledRadius(radius) * (currentLevel >= 3 ? 1.3f : 1f);   // ★ 範囲の円

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float r = radius * (lv != null ? lv.rangeMultiplier : 1f) * (currentLevel >= 3 ? 1.3f : 1f);
        float d = stunDuration * (lv != null ? lv.durationMultiplier : 1f);
        Vector3 pos = CasterPosition;

        // 声の波紋：輪が時間差で何重にも広がり、土ぼこりが外へ吹き飛ぶ。画面も揺れる
        StartCoroutine(Waves(pos, r));
        SkillParticles.Burst(pos, new Color(0.8f, 0.75f, 0.65f, 0.7f), 36, 7f, 0.6f, 0.2f);
        CameraShake.Shake(IsEnemyCast ? 0.12f : 0.18f, 0.3f);

        foreach (Component t in SkillEffects.OpponentsIn(caster, pos, r))
        {
            Vector3 tp = SkillEffects.PosOf(t);
            SkillEffects.Stun(caster, t, d);
            SkillEffects.Push(t, tp - pos, push);  // ★ 吹き飛ばされて、すくむ（効いたと分かるように）
            if (currentLevel >= 5) SkillStatus.Of(t).Add(3f, damageTaken: 1.2f);
            SkillParticles.Burst(tp + Vector3.up * 0.5f, color, 10, 2f, 0.5f, 0.12f);
        }
    }

    System.Collections.IEnumerator Waves(Vector3 pos, float r)
    {
        for (int i = 0; i < 4; i++)
        {
            SkillFx.Burst(pos, 0.4f, r * 2f * (1f - i * 0.12f), SkillFx.A(color, 0.9f - i * 0.15f), 0.55f);
            yield return new WaitForSeconds(0.1f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("範囲", $"半径{radius * Rng(lv) * (level >= 3 ? 1.3f : 1f):0.#}"));
        o.Add(("すくむ", Sec(stunDuration * Dur(lv))));
        if (level >= 5) o.Add(("すくんだ相手", "受けるダメージ+20%"));
    }
}
