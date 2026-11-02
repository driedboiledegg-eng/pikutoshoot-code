using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （SpiritSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class NoonSunlightSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) { foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, 20f)) into.Add(c); }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 1.5f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override Color SkillColor => new Color(1f, 0.85f, 0.3f, 0.95f);
    public float seconds = 8f, power = 1.3f;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        Component self = caster != null ? caster.Transform : null;
        if (self != null) SkillStatus.Of(self).Add(dur, power: power);
        StartCoroutine(Burn(dur, CalculateDamage(LevelData)));
    }

    IEnumerator Burn(float dur, float damage)
    {
        float t = 0f;
        Vector3 c = CasterPosition;
        SkillFx.Burst(c + Vector3.up * 3f, 1f, 6f, SkillColor, 0.8f, SkillFx.Glow);
        while (t < dur)
        {
            t += 0.5f;
            foreach (Component o in SkillEffects.OpponentsIn(caster, c, 20f))
            {
                SkillEffects.Damage(o, damage * 0.12f);
                SkillParticles.Burst(o.transform.position + Vector3.up * 0.3f, SkillColor, 2, 1.2f, 0.35f, 0.08f, -1f);
            }
            yield return new WaitForSeconds(0.5f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("全部の敵が燃える", Sec(seconds * Dur(lv)))); o.Add(("自分の攻撃", Mul(power))); }
}
