using System.Collections.Generic;
using UnityEngine;

// ★ 村長：号令（2026-10-22）
//   周りの味方の攻撃と速さを上げる（8秒）
//   敵が使う：周りの敵が強くなる（村長を先に倒す理由）
//   プレイヤーが使う：自分の武器が速く・強くなる
//   Lv3：時間+3秒　Lv5：かかった味方の受けるダメージ−20%
public class RallySkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Buff;   // ★ 2026-11-13 紋の経路
    protected override bool StunCancelsWindup => true;   // ★ 2026-11-14 §1-6 予告の間にすくんだら取りやめ

    // ★ 2026-10-31 選んでいる間に白く点滅させる相手（SkillTargetHighlight）
    public override void CollectHighlights(System.Collections.Generic.List<Component> into)
    {
        AddPlayerWeapons(into);   // 攻撃と速さが上がる＝武器が強くなる
    }

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rally;   // ★ 2026-10-28 ための演出
    public override bool PlayerUsesDuration => true;   // 強化の画面に「持続」を出す

    // ★ 敵が使う時の「ため」とモーション
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 0.7f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Hex;
    protected override Color SkillColor => color;
    [Header("=== 号令 ===")]
    [Tooltip("届く半径（敵が使う時。レベルの rangeMultiplier を掛ける）")]
    public float radius = 4f;
    [Tooltip("続く時間（秒）")]
    public float duration = 8f;
    [Tooltip("攻撃力の倍率")]
    public float powerMultiplier = 1.3f;
    [Tooltip("速さの倍率（敵：移動、プレイヤー：武器の攻撃）")]
    public float speedMultiplier = 1.3f;
    public Color color = new Color(1f, 0.55f, 0.2f, 0.8f);

    public override float PreviewRadius => LeveledRadius(radius);   // ★ 範囲の円

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float r = radius * (lv != null ? lv.rangeMultiplier : 1f);
        float d = (duration + (currentLevel >= 3 ? 3f : 0f)) * (lv != null ? lv.durationMultiplier : 1f);
        float taken = currentLevel >= 5 ? 0.8f : 1f;

        Vector3 pos = CasterPosition;
        // 号令の波：大きな六芒星が一瞬広がり、輪が何重にも走る
        MagicCircleFx.Spawn(pos, r * 2f, SkillFx.A(color, 0.7f), MagicCircleTextures.Style.Hex, 0.9f, unfold: 0.25f);
        SkillFx.Burst(pos, 0.5f, r * 2f, color, 0.6f);
        SkillFx.Burst(pos, 0.3f, r * 1.4f, SkillFx.A(color, 0.6f), 0.45f);
        SkillParticles.Burst(pos, color, 40, 6f, 0.7f, 0.16f);
        if (!IsEnemyCast) CameraShake.Shake(0.08f, 0.15f);

        // かかった味方へ、使い手から光が飛ぶ（強化中のオーラは SkillStatusVisual が出す）
        foreach (Component ally in SkillEffects.AlliesIn(caster, pos, r))
        {
            SkillStatus.Of(ally).Add(d, speed: speedMultiplier, power: powerMultiplier, damageTaken: taken);
            Vector3 ap = SkillEffects.PosOf(ally);
            if (Vector2.Distance(ap, pos) > 0.3f) SkillFx.Beam(pos + Vector3.up * 0.4f, ap + Vector3.up * 0.3f, color, 0.3f, 0.25f);
            SkillParticles.Burst(ap + Vector3.up * 0.3f, color, 12, 2f, 0.5f, 0.12f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("攻撃", Mul(powerMultiplier)));
        o.Add(("速さ", Mul(speedMultiplier)));
        o.Add(("時間", Sec((duration + (level >= 3 ? 3f : 0f)) * Dur(lv))));
        if (level >= 5) o.Add(("受けるダメージ", "-20%"));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral;
        o.power = powerMultiplier; o.speed = speedMultiplier; o.taken = level >= 5 ? 0.8f : 1f;
        o.duration = (duration + (level >= 3 ? 3f : 0f)) * Dur(lv);
        return true;
    }
}
