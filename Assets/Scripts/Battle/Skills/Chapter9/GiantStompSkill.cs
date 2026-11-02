using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （BeastSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class GiantStompSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) { foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, 20f)) into.Add(c); }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Attack;
    protected override float DefaultEnemyWindup => 1.0f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => new Color(0.75f, 0.6f, 0.45f, 0.9f);
    public float seconds = 3f;
    public float slow = 0.5f;
    public Sprite rippleSprite;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        float damage = CalculateDamage(LevelData);
        Vector3 p = CasterPosition;
        SkillFx.Burst(p, 0.5f, 10f, SkillColor, 0.6f, rippleSprite != null ? rippleSprite : SkillFx.Glow);
        CameraShake.Shake(0.15f, 0.3f);
        foreach (Component c in SkillEffects.OpponentsIn(caster, p, 20f))
        {
            SkillEffects.Damage(c, damage);
            SkillEffects.Slow(c, slow, dur);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("遅く", $"{Mul(slow)}・{Sec(seconds * Dur(lv))}"));
    }
}
