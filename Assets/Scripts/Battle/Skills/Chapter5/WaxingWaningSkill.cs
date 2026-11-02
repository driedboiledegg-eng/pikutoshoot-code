using System.Collections.Generic;
using UnityEngine;

// ★ 5章：満ち欠け（人工精霊の少女。2026-11-02）
//   使うたびに「満月」（seconds 秒、攻撃 ×power）と「新月」（seconds 秒、受けるダメージ ×taken）が入れ替わる
//   Lv3：時間+30%　Lv5：満月は会心+15%、新月は少しずつ回復
public class WaxingWaningSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) { if (!full) AddPlayerWeapons(into); else base.CollectHighlights(into); }
    protected override SkillCastFx.Motif CastMotif => full ? SkillCastFx.Motif.Holy : SkillCastFx.Motif.Rage;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override Color SkillColor => full ? new Color(0.3f, 0.35f, 0.6f, 0.9f) : new Color(1f, 0.95f, 0.75f, 0.9f);

    public float seconds = 8f;
    public float power = 1.4f;
    public float taken = 0.6f;
    public Sprite moonSprite;
    bool full;   // いま満月か（次は新月）

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData) * (currentLevel >= 3 ? 1.3f : 1f);
        full = !full;
        Component target = caster != null ? caster.Transform : null;
        if (target == null) return;
        SkillStatus st = SkillStatus.Of(target);
        if (full)
        {
            st.Add(dur, power: power);
            if (currentLevel >= 5) st.AddSpecial(dur, crit: 0.15f);
        }
        else
        {
            st.Add(dur, damageTaken: taken, regen: currentLevel >= 5 ? 0.01f : 0f);
        }
        Color c = full ? new Color(1f, 0.95f, 0.75f, 0.9f) : new Color(0.4f, 0.45f, 0.75f, 0.9f);
        SkillFx.Burst(target.transform.position, 0.5f, 2.6f, c, 0.6f, moonSprite != null ? moonSprite : SkillFx.Glow);
        SkillParticles.Burst(target.transform.position + Vector3.up * 0.4f, c, 20, 2.5f, 0.6f, 0.12f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("満月", $"攻撃{Mul(power)}"));
        o.Add(("新月", $"受けるダメージ{Mul(taken)}"));
        o.Add(("続く", Sec(seconds * Dur(lv) * (level >= 3 ? 1.3f : 1f))));
    }
}
