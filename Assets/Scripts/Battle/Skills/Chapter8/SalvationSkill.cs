using System.Collections.Generic;
using UnityEngine;

// （BloodSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class SalvationSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override Color SkillColor => new Color(1f, 0.95f, 0.7f, 0.9f);
    public float lowHeal = 0.4f, highHeal = 0.1f;
    public float allyRadius = 5f;

    float Ratio(float hp) => Mathf.Lerp(lowHeal, highHeal, Mathf.InverseLerp(0.3f, 0.7f, hp)) * (currentLevel >= 5 ? 1.25f : 1f);

    protected override void OnActivate()
    {
        Component target = caster != null ? caster.Transform : null;
        float hp = caster != null ? caster.HPRatio : 1f;
        if (IsEnemyCast)
        {
            // いちばん傷ついた仲間
            EnemyController best = null; float bh = 1f;
            foreach (EnemyController e in EnemyController.Active)
            {
                if (e == null || e.IsDeadNow || Vector2.Distance(e.transform.position, CasterPosition) > allyRadius) continue;
                if (e.HPRatio < bh) { bh = e.HPRatio; best = e; }
            }
            if (best != null) { target = best; hp = best.HPRatio; }
        }
        if (target == null) return;
        float amount = (target is EnemyController ec ? ec.maxHP : caster.MaxHP) * Ratio(hp);
        SkillEffects.Heal(target, amount);
        SkillFx.Burst(target.transform.position, 0.4f, 2.2f, SkillColor, 0.5f, SkillFx.Glow);
        SkillParticles.Burst(target.transform.position + Vector3.up * 0.3f, SkillColor, 16, 2f, 0.6f, 0.1f, -1f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("HP30%以下で", Pct(lowHeal * (level >= 5 ? 1.25f : 1f))));
        o.Add(("HP70%以上で", Pct(highHeal * (level >= 5 ? 1.25f : 1f))));
    }
}
