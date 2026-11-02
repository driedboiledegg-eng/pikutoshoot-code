using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （BeastSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class MoltSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Puff;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => new Color(0.6f, 0.95f, 0.6f, 0.9f);
    public float healRatio = 0.15f;

    protected override void OnActivate()
    {
        Component t = caster != null ? caster.Transform : null;
        if (t == null) return;
        caster.Heal(caster.MaxHP * healRatio * (currentLevel >= 5 ? 1.5f : 1f));
        SkillStatus.Of(t).ClearDebuffs();
        Chapter5Hits.Cure(t); Chapter7Hits.Cure(t);
        if (t is EnemyController e) e.ApplySlow(1f, 0.1f);
        SkillFx.Burst(t.transform.position, 0.4f, 2f, SkillColor, 0.5f, SkillFx.Glow);
        SkillParticles.Burst(t.transform.position + Vector3.up * 0.3f, new Color(0.8f, 0.75f, 0.6f, 0.8f), 16, 2f, 0.6f, 0.12f, -1f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("回復", Pct(healRatio * (level >= 5 ? 1.5f : 1f)))); o.Add(("弱体", "全部消す"));
    }
}
