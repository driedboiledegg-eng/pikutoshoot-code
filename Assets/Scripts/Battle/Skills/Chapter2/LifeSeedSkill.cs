using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 生命の種（2026-10-28）自動で発動・MPを使わない
//   HPが少なくなると（triggerHPRatio 以下）、胸の種が芽吹いて、すぐ大きく回復し、次の攻撃を1回防ぐ
//   1度使うと、長いクールタイム。倒れそうな時の保険（ほかの回復と違い、押さなくても効く）
//   Lv3：芽吹く境目 +10%（早めに効く）　Lv5：さらに少しずつ回復（最大HPの10%まで）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class LifeSeedSkill : AutoSkillBase
{
    protected override bool StunCancelsWindup => true;   // ★ 2026-11-14 2章 §0：予告の間にすくんだら取りやめ
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Nature;   // ★ 2026-10-28 ための演出
    protected override float PlayerChargeTime => 0.15f;   // 危ない時の助けなので、ためは短く
    protected override float DefaultEnemyWindup => 0f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override Color SkillColor => color;

    [Header("=== 生命の種 ===")]
    [Tooltip("HPがこの割合以下で芽吹く")]
    public float triggerHPRatio = 0.3f;
    [Tooltip("すぐ回復する量（最大HPの割合）。レベルの回復量も足す")]
    public float healRatio = 0.25f;
    public Color color = new Color(0.6f, 1f, 0.5f, 0.9f);

    float Trigger(int level) => triggerHPRatio + (level >= 3 ? 0.1f : 0f);

    protected override bool CheckCondition() => CasterAlive && caster.HPRatio <= Trigger(currentLevel);
    protected override bool AIWantsToCast() => CasterAlive && caster.HPRatio <= Trigger(currentLevel);

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float heal = healRatio * caster.MaxHP + (lv != null ? CalculateHeal(lv) : 0f);
        caster.Heal(heal);
        Component self = caster is EnemySkillCaster ec ? (Component)ec.Enemy : caster is PlayerSkillCaster pc ? pc.Player : null;
        if (self != null)
        {
            SkillStatus s = SkillStatus.Of(self);
            s.AddDodge(1);
            if (currentLevel >= 5) s.Add(8f, regen: 0.0125f, regenCap: 0.1f);
        }
        Vector3 p = CasterPosition;
        MagicCircleFx.Spawn(p, 2f, SkillFx.A(color, 0.7f), MagicCircleTextures.Style.Holy, 0.9f, unfold: 0.3f);
        SkillFx.Burst(p, 0.5f, 2.6f, color, 0.6f);
        SkillParticles.Burst(p + Vector3.up * 0.3f, color, 36, 4f, 0.8f, 0.14f, -0.2f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("芽吹く", "HPが" + Pct(Trigger(level)) + "以下になった時（自動）"));
        o.Add(("すぐ回復", "最大HPの" + Pct(healRatio)));
        o.Add(("守り", "攻撃を1回防ぐ"));
        if (level >= 5) o.Add(("持続回復", "最大HPの10%まで（8秒）"));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral;
        o.guard = 1;
        o.heal = healRatio * maxHP + (lv != null ? lv.baseHeal + maxHP * lv.hpReferenceRate : 0f) + (level >= 5 ? 0.1f * maxHP : 0f);
        return true;
    }
}
