using UnityEngine;

// ★ 狼：遠吠え（2026-10-22）
//   周りの相手をすくませる（敵：足が止まる。ボスは半分の時間／プレイヤー：武器の攻撃がとても遅くなる）
//   Lv3：範囲+30%　Lv5：すくんだ相手は受けるダメージ+20%（3秒）
public class HowlSkill : SkillBase
{

    // ★ 敵が使う時の「ため」とモーション
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Howl;
    protected override float DefaultEnemyWindup => 0.7f;
    [Header("=== 遠吠え ===")]
    [Tooltip("届く半径（レベルの rangeMultiplier を掛ける）")]
    public float radius = 3f;
    [Tooltip("すくむ時間（秒。レベルの durationMultiplier を掛ける）")]
    public float stunDuration = 1.5f;
    public Color color = new Color(0.65f, 0.75f, 1f, 0.8f);

    // 敵が使う時：プレイヤーが声の届く所にいる時だけ
    protected override bool AIWantsToCast() =>
        NearestOpponent(radius * (LevelData != null ? LevelData.rangeMultiplier : 1f)) != null;

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float r = radius * (lv != null ? lv.rangeMultiplier : 1f) * (currentLevel >= 3 ? 1.3f : 1f);
        float d = stunDuration * (lv != null ? lv.durationMultiplier : 1f);
        Vector3 pos = CasterPosition;

        // 声の波紋（3重）
        SkillFx.Burst(pos, 0.4f, r * 2f, color, 0.5f);
        SkillFx.Burst(pos, 0.2f, r * 1.5f, SkillFx.A(color, 0.6f), 0.4f);
        SkillFx.Burst(pos, 0.1f, r * 1.0f, SkillFx.A(color, 0.4f), 0.3f);

        foreach (Component t in SkillEffects.OpponentsIn(caster, pos, r))
        {
            SkillEffects.Stun(t, d);
            if (currentLevel >= 5) SkillStatus.Of(t).Add(3f, damageTaken: 1.2f);
            SkillFx.Burst(SkillEffects.PosOf(t) + Vector3.up * 0.5f, 0.2f, 0.7f, color, 0.4f, SkillFx.Glow);
        }
    }
}
