using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （BeastSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class DragonsWisdomSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) => AddPlayerWeapons(into);
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 1.2f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override Color SkillColor => new Color(1f, 0.9f, 0.5f, 0.9f);
    public float seconds = 10f;
    public float power = 1.3f;
    public float allyRadius = 8f;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        List<Component> targets = IsEnemyCast ? SkillEffects.AlliesIn(caster, CasterPosition, allyRadius) : new List<Component>();
        if (!IsEnemyCast && player != null) targets.Add(player);
        foreach (Component c in targets)
        {
            SkillStatus.Of(c).Add(dur, power: power, speed: 1.1f);
            SkillFx.Burst(c.transform.position, 0.4f, 1.8f, SkillColor, 0.5f, SkillFx.Glow);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("武器", Mul(power))); o.Add(("続く", Sec(seconds * Dur(lv)))); }
}
