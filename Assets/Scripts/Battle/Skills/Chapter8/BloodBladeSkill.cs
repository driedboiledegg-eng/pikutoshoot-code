using System.Collections.Generic;
using UnityEngine;

// （BloodSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class BloodBladeSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) => AddPlayerWeapons(into);
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => new Color(0.9f, 0.15f, 0.2f, 0.9f);
    public float seconds = 8f;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData) * (currentLevel >= 3 ? 1.3f : 1f);
        Chapter8Field.Bleed(IsEnemyCast, dur);
        SkillFx.Burst(CasterPosition, 0.4f, 2.4f, SkillColor, 0.5f, SkillFx.Glow);
        SkillParticles.Burst(CasterPosition + Vector3.up * 0.4f, SkillColor, 20, 2.5f, 0.6f, 0.1f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("HPを払う", Pct(hpCostRatio)));
        o.Add(("出血", Sec(seconds * Dur(lv) * (level >= 3 ? 1.3f : 1f))));
    }
}
