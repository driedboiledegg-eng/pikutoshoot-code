using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （GoldSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class JackpotSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => new Color(1f, 0.8f, 0.2f, 0.9f);
    public float seconds = 10f;
    public float goldMultiplier = 2f;
    public float taken = 1.2f;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        Component t = caster != null ? caster.Transform : null;
        if (t == null) return;
        if (!IsEnemyCast) Chapter6Field.GoldBoost(goldMultiplier * (currentLevel >= 5 ? 1.25f : 1f), dur);
        SkillStatus.Of(t).Add(dur, damageTaken: taken);
        SkillFx.Burst(t.transform.position, 0.4f, 2.4f, SkillColor, 0.5f, SkillFx.Glow);
        SkillParticles.Burst(t.transform.position + Vector3.up * 0.5f, SkillColor, 24, 3f, 0.7f, 0.1f, -2f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("ゴールド", Mul(goldMultiplier * (level >= 5 ? 1.25f : 1f))));
        o.Add(("受けるダメージ", Mul(taken)));
        o.Add(("続く", Sec(seconds * Dur(lv))));
    }
}
