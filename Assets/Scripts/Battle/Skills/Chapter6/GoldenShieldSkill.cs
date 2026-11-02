using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （GoldSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class GoldenShieldSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Hex;
    protected override Color SkillColor => new Color(1f, 0.85f, 0.3f, 0.9f);
    public float seconds = 8f;
    public float goldPerDamage = 1f;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        Component t = caster != null ? caster.Transform : null;
        if (t == null) return;
        if (IsEnemyCast)
        {
            SkillStatus.Of(t).AddShield(caster.MaxHP * 0.4f, dur);
        }
        else
        {
            float rate = goldPerDamage * (currentLevel >= 5 ? 0.5f : 1f);
            SkillStatus.Of(t).SetRedirect(damage =>
            {
                int cost = Mathf.CeilToInt(damage * rate);
                if (!Chapter6Field.TrySpend(cost)) return false;
                SkillParticles.Burst(t.transform.position + Vector3.up * 0.4f, SkillColor, 5, 2f, 0.3f, 0.08f, 1f);
                return true;
            }, dur);
        }
        SkillFx.Burst(t.transform.position, 0.5f, 2.2f, SkillColor, 0.5f, SkillFx.Glow);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("1ダメージ", $"{goldPerDamage * (level >= 5 ? 0.5f : 1f):0.#}ゴールド"));
        o.Add(("続く", Sec(seconds * Dur(lv))));
    }
}
